"""Synthetic local admission contract. No network, model or GitHub credentials."""
import threading
import unittest
from concurrent.futures import ThreadPoolExecutor


class RemoteError(Exception):
    pass


class FakeRemote:
    def __init__(self, limit=6):
        self.limit = limit
        self.calls = []
        self.head = "reviewed"
        self.merged = False
        self.secondary_block = False
        self.move_before_merge = False
        self.lose_merge_response = False
        self.lock = threading.Lock()

    def _call(self, operation):
        with self.lock:
            self.calls.append(operation)
            if self.secondary_block or len(self.calls) > self.limit:
                raise RemoteError("blocked")

    def read_head(self):
        self._call("read")
        return self.head

    def merge(self, expected):
        self._call("merge")
        if self.move_before_merge:
            self.head = "changed"
        if self.head != expected:
            return False
        self.merged = True
        if self.lose_merge_response:
            raise RemoteError("outcome unknown")
        return True

    def readback(self):
        self._call("readback")
        return self.merged


class Broker:
    def __init__(self, known_remaining, reserve=3):
        self.remaining = known_remaining
        self.reserve = reserve
        self.claimed = set()
        self.lock = threading.Lock()
        self.blocked = False

    def _admit(self, count, floor, task_id=None):
        with self.lock:
            if (self.blocked or self.remaining is None
                    or self.remaining - count < floor
                    or (task_id is not None and task_id in self.claimed)):
                return False
            self.remaining -= count
            if task_id is not None:
                self.claimed.add(task_id)
            return True

    def _stop(self):
        with self.lock:
            self.blocked = True

    def background(self, remote):
        if not self._admit(1, self.reserve):
            return "deferred"
        try:
            remote.read_head()
            return "read"
        except RemoteError:
            self._stop()
            return "blocked"

    def finish(self, remote, task_id, reviewed_head, ci_head):
        # The symbol ci_head represents already verified evidence, not just CI status.
        if reviewed_head != ci_head:
            return "not reviewed"
        if not self._admit(3, 0, task_id):
            return "deferred"
        # Deliberately keep unused local reservation until reconciliation.
        # This is not a real provider quota accounting implementation.
        try:
            if remote.read_head() != reviewed_head:
                return "stale"
            if not remote.merge(reviewed_head):
                return "conflict"
            return "confirmed" if remote.readback() else "unconfirmed"
        except RemoteError:
            self._stop()
            return "unconfirmed"


class Probe(unittest.TestCase):
    def test_unprotected_background_consumes_completion_capacity(self):
        remote, broker = FakeRemote(), Broker(6, reserve=0)
        self.assertEqual(["read"] * 6, [broker.background(remote) for _ in range(6)])
        self.assertEqual("deferred", broker.finish(remote, "job", "reviewed", "reviewed"))
        self.assertFalse(remote.merged)

    def test_reserved_completion_includes_readback(self):
        remote, broker = FakeRemote(), Broker(6)
        self.assertEqual(["read"] * 3 + ["deferred"] * 3,
                         [broker.background(remote) for _ in range(6)])
        self.assertEqual("confirmed", broker.finish(remote, "job", "reviewed", "reviewed"))
        self.assertEqual(["read"] * 4 + ["merge", "readback"], remote.calls)
        self.assertEqual(0, broker.remaining)

    def test_stale_head_never_authorizes_merge(self):
        remote, broker = FakeRemote(), Broker(6)
        remote.head = "changed"
        self.assertEqual("stale", broker.finish(remote, "job", "reviewed", "reviewed"))
        self.assertEqual(["read"], remote.calls)
        self.assertFalse(remote.merged)

    def test_head_changes_between_read_and_merge(self):
        remote, broker = FakeRemote(), Broker(6)
        remote.move_before_merge = True
        self.assertEqual("conflict", broker.finish(remote, "job", "reviewed", "reviewed"))
        self.assertEqual(["read", "merge"], remote.calls)
        self.assertFalse(remote.merged)

    def test_external_block_despite_local_reserve(self):
        remote, broker = FakeRemote(), Broker(6)
        remote.secondary_block = True
        self.assertEqual("unconfirmed", broker.finish(remote, "job", "reviewed", "reviewed"))
        self.assertEqual("deferred", broker.background(remote))
        self.assertEqual(["read"], remote.calls)

    def test_unknown_merge_outcome_is_not_retried(self):
        remote, broker = FakeRemote(), Broker(6)
        remote.lose_merge_response = True
        self.assertEqual("unconfirmed", broker.finish(remote, "job", "reviewed", "reviewed"))
        self.assertTrue(remote.merged)
        self.assertEqual("deferred", broker.finish(remote, "job", "reviewed", "reviewed"))
        self.assertEqual(["read", "merge"], remote.calls)

    def test_concurrent_background_does_not_spend_reserve(self):
        remote, broker = FakeRemote(), Broker(6)
        barrier = threading.Barrier(8)
        def run(_):
            barrier.wait(timeout=5)
            return broker.background(remote)
        with ThreadPoolExecutor(max_workers=8) as executor:
            outcomes = list(executor.map(run, range(8)))
        self.assertEqual(3, outcomes.count("read"))
        self.assertEqual(5, outcomes.count("deferred"))
        self.assertEqual(3, broker.remaining)
        self.assertEqual("confirmed", broker.finish(remote, "job", "reviewed", "reviewed"))

    def test_unknown_remaining_and_wrong_ci_head(self):
        remote = FakeRemote()
        self.assertEqual("deferred", Broker(None).finish(remote, "job", "reviewed", "reviewed"))
        self.assertEqual("not reviewed", Broker(6).finish(remote, "job", "reviewed", "other"))
        self.assertEqual([], remote.calls)


if __name__ == "__main__":
    unittest.main(verbosity=2)
