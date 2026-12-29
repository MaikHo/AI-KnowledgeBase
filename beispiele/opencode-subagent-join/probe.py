"""Small host-side acceptance oracle, not the OpenCode runtime."""
from dataclasses import dataclass
import unittest


@dataclass(frozen=True)
class Job:
    name: str
    owned: bool
    acknowledged: bool
    outcome: str
    persistent_shell: bool = False


@dataclass(frozen=True)
class Snapshot:
    idle: bool = True
    jobs: tuple[Job, ...] = ()
    pending_notice: bool = False
    active_descendant: bool = False


def join_settled(snapshot: Snapshot) -> bool:
    """Abstract blocking rule for a normal successful child turn."""
    blocking = any(
        job.owned and not job.acknowledged and not job.persistent_shell
        for job in snapshot.jobs
    )
    return (snapshot.idle and not blocking
            and not snapshot.pending_notice and not snapshot.active_descendant)


def accept_task(snapshot: Snapshot, required: frozenset[str],
                verified: frozenset[str]) -> bool:
    """Our separate business gate, not an OpenCode API."""
    succeeded = frozenset(
        job.name for job in snapshot.jobs
        if job.owned and job.acknowledged and job.outcome == "succeeded"
    )
    return join_settled(snapshot) and required <= succeeded and required <= verified


class JoinContractTests(unittest.TestCase):
    def test_idle_child_with_owned_job_is_not_settled(self):
        state = Snapshot(jobs=(Job("tests", True, False, "running"),))
        self.assertTrue(state.idle)  # Negative control: idle alone would pass.
        self.assertFalse(join_settled(state))

    def test_finished_job_without_acknowledgement_is_not_settled(self):
        state = Snapshot(jobs=(Job("tests", True, False, "succeeded"),))
        self.assertFalse(join_settled(state))

    def test_acknowledged_job_with_pending_notice_is_not_settled(self):
        state = Snapshot(jobs=(Job("tests", True, True, "succeeded"),),
                         pending_notice=True)
        self.assertFalse(join_settled(state))

    def test_active_descendant_blocks(self):
        self.assertFalse(join_settled(Snapshot(active_descendant=True)))

    def test_unrelated_job_does_not_block(self):
        state = Snapshot(jobs=(Job("unrelated", False, False, "running"),))
        self.assertTrue(join_settled(state))

    def test_persistent_shell_does_not_block_but_is_not_verified(self):
        state = Snapshot(jobs=(Job("server", True, False, "running", True),))
        self.assertTrue(join_settled(state))
        self.assertFalse(accept_task(state, frozenset({"server"}), frozenset()))

    def test_cancelled_and_acknowledged_job_is_settled_not_successful(self):
        state = Snapshot(jobs=(Job("tests", True, True, "cancelled"),))
        self.assertTrue(join_settled(state))
        self.assertFalse(accept_task(state, frozenset({"tests"}), frozenset({"tests"})))

    def test_success_without_independent_verification_is_not_accepted(self):
        state = Snapshot(jobs=(Job("tests", True, True, "succeeded"),))
        self.assertTrue(join_settled(state))
        self.assertFalse(accept_task(state, frozenset({"tests"}), frozenset()))

    def test_success_with_verified_evidence_is_accepted(self):
        state = Snapshot(jobs=(Job("tests", True, True, "succeeded"),))
        self.assertTrue(accept_task(state, frozenset({"tests"}), frozenset({"tests"})))


if __name__ == "__main__":
    unittest.main(verbosity=2)
