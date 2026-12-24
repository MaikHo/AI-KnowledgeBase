"""Synthetic CPU-only ONNX Runtime evidence; no real model/remote provider."""
import argparse
import hashlib
import json
from pathlib import Path
import tempfile
import numpy as np
import onnx
from onnx import helper, TensorProto
import onnxruntime as ort

CPU = 'CPUExecutionProvider'
KEY = 'session.disable_cpu_ep_fallback'


def require(ok, label):
    if not ok:
        raise AssertionError(label)


def make_fixture(path):
    x = helper.make_tensor_value_info('x', TensorProto.FLOAT, [1, 2])
    y = helper.make_tensor_value_info('y', TensorProto.FLOAT, [1, 2])
    bias = helper.make_tensor('bias', TensorProto.FLOAT, [1, 2], [1., -2.])
    scale = helper.make_tensor('scale', TensorProto.FLOAT, [1, 2], [2., 3.])
    graph = helper.make_graph([
        helper.make_node('Add', ['x', 'bias'], ['intermediate'], name='add'),
        helper.make_node('Mul', ['intermediate', 'scale'], ['y'], name='mul'),
    ], 'cpu_probe', [x], [y], [bias, scale])
    model = helper.make_model(graph, opset_imports=[helper.make_opsetid('', 17)], ir_version=9)
    onnx.checker.check_model(model)
    path.write_bytes(model.SerializeToString(deterministic=True))


def sha(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()


def providers(path):
    items = json.loads(Path(path).read_text(encoding='utf-8'))
    events = [e for e in items if e.get('cat') == 'Node' and e.get('name', '').endswith('_kernel_time')]
    require(all(e.get('args', {}).get('provider') for e in events), 'kernel event without provider')
    return [e['args']['provider'] for e in events]


def session_options(prefix, optimized=None, strict=False):
    opts = ort.SessionOptions()
    opts.intra_op_num_threads = 1
    opts.inter_op_num_threads = 1
    opts.graph_optimization_level = ort.GraphOptimizationLevel.ORT_ENABLE_BASIC
    if prefix is not None:
        opts.profile_file_prefix = str(prefix)
        opts.enable_profiling = True
    if optimized is not None:
        opts.optimized_model_filepath = str(optimized)
    if strict:
        opts.add_session_config_entry(KEY, '1')
    return opts


def run_cpu(model, prefix, optimized=None, execute=True):
    sess = ort.InferenceSession(str(model), session_options(prefix, optimized), providers=[CPU], enable_fallback=False)
    require(sess.get_providers() == [CPU], 'unexpected provider registration')
    if execute:
        out = sess.run(['y'], {'x': np.array([[2., 4.]], dtype=np.float32)})[0]
        require(np.array_equal(out, np.array([[6., 6.]], dtype=np.float32)), 'output mismatch')
    ep = providers(sess.end_profiling())
    return ep


def strict_explicit_cpu_rejected(model):
    try:
        ort.InferenceSession(str(model), session_options(None, strict=True), providers=[CPU], enable_fallback=False)
    except Exception as exc:
        # Fail only for the specific documented conflict, not a missing library/invalid graph.
        require('explicitly added the CPU EP' in str(exc) and 'disabled fallback' in str(exc), str(exc))
        return
    raise AssertionError('conflicting explicit CPU session accepted')


def strict_implicit_cpu_rejected(model):
    try:
        # Empty registration list: do not opt into an available remote/GPU provider.
        ort.InferenceSession(str(model), session_options(None, strict=True), providers=[], enable_fallback=False)
    except Exception as exc:
        require('nodes that are assigned to the default CPU EP' in str(exc) and 'disabled' in str(exc), str(exc))
        return
    raise AssertionError('strict default CPU graph accepted')


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument('fixture', type=Path, help='new synthetic ONNX file')
    args = parser.parse_args()
    require(not args.fixture.exists(), 'do not overwrite existing fixture')
    ort.disable_telemetry_events()
    require(ort.__version__ == '1.32.0', 'runtime version mismatch')
    make_fixture(args.fixture)
    with tempfile.TemporaryDirectory() as td:
        root = Path(td)
        empty = run_cpu(args.fixture, root/'no-run', execute=False)
        require(not empty, f'no-run profile unexpectedly has kernels: {empty}')
        print('1 no run: 0 kernel events (not execution evidence)')
        optimized = root/'optimized.onnx'
        ep = run_cpu(args.fixture, root/'original', optimized)
        require(ep and set(ep) == {CPU}, f'original providers: {ep}')
        print(f'2 original: {len(ep)} CPU kernel events, result [6, 6]')
        require(optimized.is_file(), 'optimized artifact missing')
        ep = run_cpu(optimized, root/'optimized')
        require(ep and set(ep) == {CPU}, f'optimized providers: {ep}')
        print(f'3 optimized: {len(ep)} CPU kernel events, result [6, 6]')
        strict_explicit_cpu_rejected(args.fixture)
        print('4 explicit CPU + disabled fallback: rejected for documented conflict')
        strict_implicit_cpu_rejected(args.fixture)
        print('5 implicit CPU graph + disabled fallback: rejected for assigned CPU nodes')
        print(f'fixture SHA256={sha(args.fixture)}; optimized SHA256={sha(optimized)}')
    print('Python: 5/5; no GPU or latency measurement')


if __name__ == '__main__':
    main()
