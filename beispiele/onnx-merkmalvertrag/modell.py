"""Erzeugt und prüft das kleine synthetische ONNX-Fixture (onnx==1.23.2)."""
import argparse
import json

import onnx
from onnx import TensorProto, helper

parser = argparse.ArgumentParser()
parser.add_argument("--metadaten-vertauschen", action="store_true")
parser.add_argument("--output", default="fixture.onnx")
args = parser.parse_args()
features = [("vibration", "mm/s"), ("temperaturdifferenz", "degC")]
graph = helper.make_graph(
    [helper.make_node("MatMul", ["features", "weights"], ["score"])],
    "fixture",
    [helper.make_tensor_value_info("features", TensorProto.FLOAT, [1, 2])],
    [helper.make_tensor_value_info("score", TensorProto.FLOAT, [1, 1])],
    [helper.make_tensor("weights", TensorProto.FLOAT, [2, 1], [2, -0.5])],
)
model = helper.make_model(graph, ir_version=9, opset_imports=[helper.make_opsetid("", 13)])
helper.set_model_props(model, {
    "fixture.schema": "1",
    "fixture.features": json.dumps(features[::-1] if args.metadaten_vertauschen else features, separators=(",", ":")),
})
onnx.checker.check_model(model)
onnx.save(model, args.output)
