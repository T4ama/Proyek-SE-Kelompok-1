import unittest
from itertools import combinations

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

    def test_hesitation_becomes_official_after_three_windows_for_each_indicator(self):
        for features in ({"v": 0.64, "omega": 55.0}, {"c_count": 2}, {"r_count": 2}):
            with self.subTest(features=features):
                filter_ = HysteresisFilter()

                results = [filter_.update(1, 0.85, **features) for _ in range(3)]

                self.assertEqual(results, ["Tenang", "Tenang", "Ragu-Ragu"])

    def test_nonqualifying_window_restarts_hesitation_count(self):
        for confidence, features in (
            (0.84, {"c_count": 2}),
            (0.85, {"v": 0.65, "omega": 55.0}),
            (0.85, {"v": 0.64, "omega": 54.9}),
            (0.85, {"omega": 55.0}),
            (0.85, {"c_count": 1, "r_count": 1}),
        ):
            with self.subTest(confidence=confidence, features=features):
                filter_ = HysteresisFilter()

                self.assertEqual(filter_.update(1, 0.85, c_count=2), "Tenang")
                self.assertEqual(filter_.update(1, 0.85, c_count=2), "Tenang")
                self.assertEqual(filter_.update(1, confidence, **features), "Tenang")
                results = [filter_.update(1, 0.85, c_count=2) for _ in range(3)]

                self.assertEqual(results, ["Tenang", "Tenang", "Ragu-Ragu"])

    def test_qualifying_windows_count_only_for_the_same_prediction(self):
        filter_ = HysteresisFilter(initial_label=2)

        self.assertEqual(filter_.update(0, 0.80), "Panik")
        self.assertEqual(filter_.update(0, 0.80), "Panik")
        results = [filter_.update(1, 0.85, c_count=2) for _ in range(3)]

        self.assertEqual(results, ["Panik", "Panik", "Ragu-Ragu"])

    def test_panic_becomes_official_on_fourth_window_with_any_two_indicators(self):
        indicators = (("v", 2.2), ("omega", 120.0), ("c_count", 2), ("r_count", 3))
        for pair in combinations(indicators, 2):
            with self.subTest(indicators=pair):
                filter_ = HysteresisFilter()

                results = [filter_.update(2, 0.90, **dict(pair)) for _ in range(4)]

                self.assertEqual(results, ["Tenang", "Tenang", "Tenang", "Panik"])

    def test_nonqualifying_window_restarts_panic_count(self):
        for confidence, features in (
            (0.89, {"v": 2.2, "omega": 120.0}),
            (0.90, {"v": 2.19, "omega": 120.0}),
            (0.90, {"v": 2.2, "omega": 119.9}),
            (0.90, {"c_count": 1, "r_count": 3}),
            (0.90, {"c_count": 2, "r_count": 2}),
        ):
            with self.subTest(confidence=confidence, features=features):
                filter_ = HysteresisFilter()

                for _ in range(3):
                    self.assertEqual(filter_.update(2, 0.90, v=2.2, omega=120.0), "Tenang")
                self.assertEqual(filter_.update(2, confidence, **features), "Tenang")
                results = [filter_.update(2, 0.90, v=2.2, omega=120.0) for _ in range(4)]

                self.assertEqual(results, ["Tenang", "Tenang", "Tenang", "Panik"])

    def test_hesitation_windows_do_not_count_toward_panic(self):
        filter_ = HysteresisFilter()

        self.assertEqual(filter_.update(1, 0.85, c_count=2), "Tenang")
        self.assertEqual(filter_.update(1, 0.85, c_count=2), "Tenang")
        results = [filter_.update(2, 0.90, c_count=2, r_count=3) for _ in range(4)]

        self.assertEqual(results, ["Tenang", "Tenang", "Tenang", "Panik"])

    def test_four_stable_windows_recover_from_panic_only(self):
        for initial_label, expected in (
            (1, ["Ragu-Ragu"] * 4),
            (2, ["Panik", "Panik", "Panik", "Tenang"]),
        ):
            with self.subTest(initial_label=initial_label):
                filter_ = HysteresisFilter(initial_label=initial_label)

                results = [filter_.update(2, 0.95, v=0.49, omega=44.9) for _ in range(4)]

                self.assertEqual(results, expected)

    def test_nonqualifying_movement_restarts_panic_recovery(self):
        for features in (
            {"v": 0.5, "omega": 44.9},
            {"v": 0.49, "omega": 45.0},
            {"v": 0.49},
            {"omega": 44.9},
        ):
            with self.subTest(features=features):
                filter_ = HysteresisFilter(initial_label=2)

                for _ in range(3):
                    self.assertEqual(filter_.update(2, 0.95, v=0.49, omega=44.9), "Panik")
                self.assertEqual(filter_.update(2, 0.95, **features), "Panik")
                results = [filter_.update(2, 0.95, v=0.49, omega=44.9) for _ in range(4)]

                self.assertEqual(results, ["Panik", "Panik", "Panik", "Tenang"])

    def test_interrupt_restarts_candidate_count_without_changing_official_state(self):
        filter_ = HysteresisFilter(initial_label=1)

        self.assertEqual(filter_.update(0, 0.80), "Ragu-Ragu")
        self.assertEqual(filter_.update(0, 0.80), "Ragu-Ragu")
        filter_.interrupt()
        results = [filter_.update(0, 0.80) for _ in range(3)]

        self.assertEqual(results, ["Ragu-Ragu", "Ragu-Ragu", "Tenang"])

    def test_interrupt_restarts_panic_recovery(self):
        filter_ = HysteresisFilter(initial_label=2)

        for _ in range(3):
            self.assertEqual(filter_.update(2, 0.95, v=0.49, omega=44.9), "Panik")
        filter_.interrupt()
        results = [filter_.update(2, 0.95, v=0.49, omega=44.9) for _ in range(4)]

        self.assertEqual(results, ["Panik", "Panik", "Panik", "Tenang"])
