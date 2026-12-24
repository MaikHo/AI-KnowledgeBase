"""Deterministic admission order with fake PDF pages/chat and a real bounded semaphore."""
from collections import deque
from threading import BoundedSemaphore, Event


def whole_document_lease():
    model = BoundedSemaphore(1)
    assert model.acquire(blocking=False)
    assert not model.acquire(blocking=False)  # chat during page 1
    assert not model.acquire(blocking=False)  # page 1 done, document lease still active
    model.release()
    assert model.acquire(blocking=False)
    model.release()


def page_lease():
    model = BoundedSemaphore(1)
    assert model.acquire(blocking=False)
    assert not model.acquire(blocking=False)
    model.release()  # page 1 completes
    assert model.acquire(blocking=False)  # host deliberately admits waiting chat
    assert not model.acquire(blocking=False)
    model.release()
    assert model.acquire(blocking=False)  # next page resumes
    model.release()


def bounded_priority():
    model = BoundedSemaphore(1)
    chats, pages = deque(["chat-a", "chat-b"]), deque(["page-2"])
    burst, trace = 0, []
    while chats or pages:
        choose_chat = bool(chats and (not pages or burst < 1))
        name = chats.popleft() if choose_chat else pages.popleft()
        assert model.acquire(blocking=False)
        trace.append(name)
        model.release()
        burst = burst + 1 if choose_chat else 0
    assert trace == ["chat-a", "page-2", "chat-b"]


def cancellation_not_terminal():
    model, cancelled = BoundedSemaphore(1), Event()
    assert model.acquire(blocking=False)
    cancelled.set()
    assert cancelled.is_set() and not model.acquire(blocking=False)
    model.release()  # simulated terminal acknowledgement
    assert model.acquire(blocking=False)
    model.release()


if __name__ == "__main__":
    whole_document_lease()
    page_lease()
    bounded_priority()
    cancellation_not_terminal()
    print("4/4: document lease, page lease, bounded chat priority, cancellation != terminal")
