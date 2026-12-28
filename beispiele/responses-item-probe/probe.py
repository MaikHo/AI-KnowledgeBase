"""Synthetic Responses item contract, not an SSE parser or provider benchmark."""
import unittest
from collections import defaultdict


class Collector:
    def __init__(self):
        self.parts = defaultdict(list)
        self.done = {}
        self.completed = False

    def accept(self, event):
        kind = event['type']
        if self.completed:
            raise ValueError('event after response completion')
        if kind == 'response.completed':
            if any(k not in self.done for k in self.parts):
                raise ValueError('unfinished item')
            if event['response']['status'] != 'completed':
                raise ValueError('not completed')
            # Synthetic final projection keyed by exactly the same item identity.
            if event['projection'] != self.done:
                raise ValueError('terminal projection mismatch')
            self.completed = True
            return
        if kind not in ('response.output_text.delta', 'response.output_text.done',
                        'response.reasoning_summary_text.delta', 'response.reasoning_summary_text.done'):
            return  # tool and other events belong to separate contracts
        reasoning = kind.startswith('response.reasoning_summary_text')
        key = (event['item_id'], event['output_index'],
               'reasoning' if reasoning else 'text',
               event['summary_index' if reasoning else 'content_index'])
        if key in self.done:
            raise ValueError('already completed item part')
        if kind.endswith('.delta'):
            self.parts[key].append(event['delta'])
        else:
            text = ''.join(self.parts[key])
            if text != event['text']:
                raise ValueError('delta/done mismatch')
            self.done[key] = text


def event(item, index, channel, phase, value):
    prefix = 'reasoning_summary_text' if channel == 'reasoning' else 'output_text'
    return {'type': f'response.{prefix}.{phase}', 'item_id': item,
            'output_index': index, 'summary_index' if channel == 'reasoning' else 'content_index': 0,
            'delta' if phase == 'delta' else 'text': value}


class TestCollector(unittest.TestCase):
    def test_interleaving_and_unicode(self):
        c = Collector()
        for data in [('r', 0, 'reasoning', 'delta', 'prüf'), ('m', 1, 'text', 'delta', 'Grü'),
                     ('r', 0, 'reasoning', 'delta', 'en'), ('r', 0, 'reasoning', 'done', 'prüfen'),
                     ('m', 1, 'text', 'delta', 'ße 🐷'), ('m', 1, 'text', 'done', 'Grüße 🐷'),
                     ('m2', 3, 'text', 'delta', 'fertig'), ('m2', 3, 'text', 'done', 'fertig')]:
            c.accept(event(*data))
        expected = {('r', 0, 'reasoning', 0): 'prüfen', ('m', 1, 'text', 0): 'Grüße 🐷',
                    ('m2', 3, 'text', 0): 'fertig'}
        self.assertEqual(expected, c.done)
        self.assertFalse(c.completed)
        c.accept({'type': 'response.completed', 'response': {'status': 'completed'}, 'projection': expected})
        self.assertTrue(c.completed)

    def test_done_mismatch(self):
        c = Collector()
        c.accept(event('m', 0, 'text', 'delta', 'A'))
        with self.assertRaisesRegex(ValueError, 'delta/done mismatch'):
            c.accept(event('m', 0, 'text', 'done', 'B'))

    def test_item_done_is_not_response_done(self):
        c = Collector()
        c.accept(event('m', 0, 'text', 'delta', 'A'))
        c.accept(event('m', 0, 'text', 'done', 'A'))
        self.assertFalse(c.completed)

    def test_duplicate_late_delta_rejected(self):
        c = Collector()
        c.accept(event('m', 0, 'text', 'delta', 'A'))
        c.accept(event('m', 0, 'text', 'done', 'A'))
        with self.assertRaisesRegex(ValueError, 'already completed'):
            c.accept(event('m', 0, 'text', 'delta', 'B'))

    def test_unfinished_item_at_terminal_rejected(self):
        c = Collector()
        c.accept(event('m', 0, 'text', 'delta', 'A'))
        with self.assertRaisesRegex(ValueError, 'unfinished item'):
            c.accept({'type': 'response.completed', 'response': {'status': 'completed'}, 'projection': {}})

    def test_terminal_mismatch(self):
        c = Collector()
        c.accept(event('m', 0, 'text', 'delta', 'A'))
        c.accept(event('m', 0, 'text', 'done', 'A'))
        with self.assertRaisesRegex(ValueError, 'terminal projection mismatch'):
            c.accept({'type': 'response.completed', 'response': {'status': 'completed'}, 'projection': {}})


if __name__ == '__main__':
    unittest.main(verbosity=2)
