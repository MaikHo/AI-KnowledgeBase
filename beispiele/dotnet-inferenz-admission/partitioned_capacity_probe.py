"""Equivalent capacity-owner probes with real Python bounded semaphores (no model)."""
from threading import BoundedSemaphore


class Partitions:
    def __init__(self, permits, key):
        self.permits = permits
        self.key = key
        self.parts = {}

    def acquire(self, resource):
        # This small deterministic test is single-threaded; a concurrent factory needs locking.
        sem = self.parts.setdefault(self.key(resource), BoundedSemaphore(self.permits))
        return sem if sem.acquire(blocking=False) else None


def acquire_both(backend, users, user):
    first = backend.acquire(user)
    if first is None:
        return None
    second = users.acquire(user)
    if second is None:
        first.release()
        return None
    return first, second


def main():
    by_model = Partitions(1, lambda model: model)
    a, b = by_model.acquire("model-a"), by_model.acquire("model-b")
    assert a is not None and b is not None and by_model.acquire("model-a") is None
    a.release()
    b.release()

    shared = Partitions(1, lambda _: "synthetic-gpu-1")
    a = shared.acquire("model-a")
    assert a is not None and shared.acquire("model-b") is None
    a.release()
    b = shared.acquire("model-b")
    assert b is not None
    b.release()

    backend = Partitions(2, lambda _: "synthetic-gpu-1")
    users = Partitions(1, lambda user: user)
    first = acquire_both(backend, users, "user-a")
    assert first is not None and acquire_both(backend, users, "user-a") is None
    second = acquire_both(backend, users, "user-b")
    assert second is not None and acquire_both(backend, users, "user-c") is None
    for lease in (second, first):
        for semaphore in reversed(lease):
            semaphore.release()

    host_a = Partitions(1, lambda _: "same-backend")
    host_b = Partitions(1, lambda _: "same-backend")
    a, b = host_a.acquire("model-a"), host_b.acquire("model-a")
    assert a is not None and b is not None
    a.release()
    b.release()
    print("4/4: model keys, shared backend, layered budgets, separate instances")


if __name__ == "__main__":
    main()
