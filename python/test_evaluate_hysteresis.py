import unittest
from dataclasses import replace

from evaluate_hysteresis import replay, transition_stats
from hysteresis import ORIGINAL_CONFIG


class ReplayTests(unittest.TestCase):
    def test_same_walk_can_be_replayed_with_original_and_trial_speed_limits(self):
        rows = [(1.7, 55, 0, 0, 1, "A")] * 3
        scores = [[0.1, 0.85, 0.05]] * 3
        trial = replace(ORIGINAL_CONFIG, hesitation_speed=2.2)
        self.assertEqual(replay(rows, scores, ORIGINAL_CONFIG)[1], [0, 0, 0])
        self.assertEqual(replay(rows, scores, trial)[1], [0, 0, 1])

    def test_resets_between_sessions_but_not_when_manual_label_changes(self):
        rows = [(2.6, 150, 0, 0, label, session)
                for session in ("A", "B") for label in (0, 2, 2, 2)]
        raw, filtered = replay(rows, [[0.05, 0.05, 0.90]] * 8)
        self.assertEqual(raw, [2] * 8)
        self.assertEqual(filtered, [0, 0, 0, 2] * 2)

    def test_low_confidence_interrupts_streak(self):
        rows = [(1.7, 70, 0, 0, 1, "A")] * 7
        high = [0.1, 0.85, 0.05]
        raw, filtered = replay(rows, [high, high, [0.21, 0.79, 0], high, high, high, high])
        self.assertEqual(raw, [1] * 7)
        self.assertEqual(filtered, [0, 0, 0, 0, 0, 0, 1])

    def test_missed_segment_and_session_boundary_do_not_inflate_delay(self):
        actual = [0, 0, 1, 1, 2, 2, 0, 0]
        predicted = [0, 1, 0, 1, 1, 1, 0, 0]
        stats = transition_stats(actual, predicted, ["A"] * 6 + ["B"] * 2)
        self.assertEqual(stats, (3, 1, {0: [], 1: [1], 2: [None]}))
