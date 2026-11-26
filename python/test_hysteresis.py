import unittest

from hysteresis import HysteresisFilter


class HysteresisFilterTests(unittest.TestCase):
    def test_calm_becomes_official_on_third_window_at_threshold(self):
        filter_ = HysteresisFilter(initial_label=1)

        self.assertEqual(filter_.update(predicted_label=0, confidence=0.80), "Ragu-Ragu")
        self.assertEqual(filter_.update(predicted_label=0, confidence=0.80), "Ragu-Ragu")
        self.assertEqual(filter_.update(predicted_label=0, confidence=0.80), "Tenang")

    def test_nonqualifying_window_restarts_calm_count(self):
        for label, confidence in [(0, 0.79), (1, 0.95), (2, 0.95)]:
            with self.subTest(label=label, confidence=confidence):
                filter_ = HysteresisFilter(initial_label=2)

                self.assertEqual(filter_.update(0, 0.80), "Panik")
                self.assertEqual(filter_.update(0, 0.80), "Panik")
                self.assertEqual(filter_.update(label, confidence), "Panik")
                self.assertEqual(filter_.update(0, 0.80), "Panik")
                self.assertEqual(filter_.update(0, 0.80), "Panik")
                self.assertEqual(filter_.update(0, 0.80), "Tenang")

    def test_official_state_starts_as_calm_by_default(self):
        filter_ = HysteresisFilter()

        self.assertEqual(filter_.update(predicted_label=2, confidence=0.95), "Tenang")
