import asyncio
import unittest


class LossAccountingTests(unittest.TestCase):
    def write(self, queue, item, counts):
        try:
            queue.put_nowait(item)
        except asyncio.QueueFull:
            counts["full"] += 1
        except asyncio.QueueShutDown:
            counts["closed"] += 1
        else:
            counts["enqueued"] += 1

    def test_capacity_loss_and_closed_writer_are_distinct(self):
        queue = asyncio.Queue(maxsize=1)
        counts = dict(full=0, closed=0, enqueued=0)
        self.write(queue, "A", counts)
        self.write(queue, "B", counts)
        queue.shutdown()
        self.write(queue, "C", counts)
        self.assertEqual(counts, dict(full=1, closed=1, enqueued=1))
        self.assertEqual(queue.get_nowait(), "A")
        queue.task_done()
        with self.assertRaises(asyncio.QueueShutDown):
            queue.get_nowait()

    def test_received_before_admission_is_not_complete_delivery(self):
        queue = asyncio.Queue(maxsize=1)
        counts = dict(full=0, closed=0, enqueued=0)
        received = ["A", "B", "C"]
        for item in received:
            self.write(queue, item, counts)
        self.assertEqual(len(received), 3)
        self.assertEqual(counts, dict(full=2, closed=0, enqueued=1))
        self.assertEqual(queue.get_nowait(), "A")
        queue.task_done()
        self.assertTrue(queue.empty())


if __name__ == "__main__":
    unittest.main(verbosity=2)
