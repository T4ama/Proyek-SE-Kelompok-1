import unittest
from itertools import combinations

from hysteresis import HysteresisFilter, ORIGINAL_CONFIG


class HysteresisFilterTests(unittest.TestCase):
    def test_room_scan_needs_alternating_sweeps_even_at_high_confidence(self):
        for speed, windows in ((0, 3), (1.7, 4)):
            f = HysteresisFilter()
            for _ in range(6):
                self.assertEqual(f.update(1, .99, speed, 120, hesitation_look=False), "Tenang")
            f.interrupt()
            states = [f.update(1, .99, speed, 120, hesitation_look=i == 2) for i in range(windows)]
            self.assertEqual(states, ["Tenang"] * (windows - 1) + ["Ragu-Ragu"])

    def test_sweep_evidence_expires_and_repeated_obstacles_still_qualify(self):
        for c, r in ((2, 0), (0, 2)):
            f = HysteresisFilter()
            f.update(1, .95, 0, 120, hesitation_look=True)
            f.update(1, .79, 0, 120, hesitation_look=False)
            for _ in range(4):
                self.assertEqual(f.update(1, .95, 0, 120, hesitation_look=False), "Tenang")
            states = [f.update(1, .95, 0, 0, c, r, hesitation_look=False) for _ in range(3)]
            self.assertEqual(states, ["Tenang", "Tenang", "Ragu-Ragu"])

    def test_only_current_hesitation_recovers_in_two_calm_windows(self):
        for f, expected in (
            (HysteresisFilter(1), ["Ragu-Ragu", "Tenang", "Tenang"]),
            (HysteresisFilter(2), ["Panik", "Panik", "Tenang"]),
            (HysteresisFilter(1, ORIGINAL_CONFIG), ["Ragu-Ragu", "Ragu-Ragu", "Tenang"]),
        ):
            self.assertEqual([f.update(0, .80, 1.7, 0) for _ in range(3)], expected)

    def test_hesitation_needs_consecutive_confident_calm_predictions(self):
        for label, score in ((0, .79), (1, .99), (2, .99)):
            f = HysteresisFilter(1)
            self.assertEqual(f.update(0, .80), "Ragu-Ragu")
            self.assertEqual(f.update(label, score), "Ragu-Ragu")
            self.assertEqual(f.update(0, .80), "Ragu-Ragu")
            self.assertEqual(f.update(0, .80), "Tenang")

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

    def test_short_look_then_steady_view_stays_calm(self):
        f = HysteresisFilter()
        samples = [(1.47, 111.11, .99), (1.44, 167.99, .97),
                   (0.82, 206.57, .98), (1.65, 30.02, .97)]
        self.assertEqual([f.update(1, score, v, omega) for v, omega, score in samples],
                         ["Tenang"] * 4)

    def test_walking_look_needs_four_windows(self):
        f = HysteresisFilter()
        self.assertEqual([f.update(1, .80, .65, 45) for _ in range(4)],
                         ["Tenang"] * 3 + ["Ragu-Ragu"])

    def test_additional_evidence_counts_only_in_current_streak(self):
        f = HysteresisFilter()
        f.update(1, .9, 1.7, 60, 2)
        f.update(1, .9, 1.7, 0)
        self.assertEqual([f.update(1, .9, 1.7, 60) for _ in range(3)], ["Tenang"] * 3)
        self.assertEqual(f.update(1, .9, .4, 60), "Ragu-Ragu")

    def test_hesitation_becomes_official_after_three_windows_with_other_evidence(self):
        for features in ({"v": .64, "omega": 45.0}, {"c_count": 2}, {"r_count": 2}):
            with self.subTest(features=features):
                filter_ = HysteresisFilter()

                results = [filter_.update(1, 0.80, **features) for _ in range(3)]

                self.assertEqual(results, ["Tenang", "Tenang", "Ragu-Ragu"])

    def test_nonqualifying_window_restarts_hesitation_count(self):
        for confidence, features in (
            (0.79, {"c_count": 2}),
            (0.85, {"v": 2.2, "omega": 55.0}),
            (0.85, {"v": 1.7, "omega": 44.9}),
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

    def test_four_stable_windows_recover_from_hesitation_or_panic(self):
        for initial_label, expected in (
            (1, ["Ragu-Ragu"] * 3 + ["Tenang"]),
            (2, ["Panik", "Panik", "Panik", "Tenang"]),
        ):
            with self.subTest(initial_label=initial_label):
                filter_ = HysteresisFilter(initial_label=initial_label)

                results = [filter_.update(2, 0.95, v=0.49, omega=44.9) for _ in range(4)]

                self.assertEqual(results, expected)

    def test_idle_hesitation_recovery_requires_uninterrupted_stillness(self):
        f = HysteresisFilter(initial_label=1)
        for action in (f.interrupt, lambda: f.update(1, 0.47, 0.5, 0),
                       lambda: f.update(1, 0.47, 0, 45)):
            self.assertEqual([f.update(1, 0.47, 0, 0) for _ in range(3)], ["Ragu-Ragu"] * 3)
            action()
        self.assertEqual([f.update(1, 0.47, 0, 0) for _ in range(4)], ["Ragu-Ragu"] * 3 + ["Tenang"])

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
        filter_.interrupt()
        results = [filter_.update(0, 0.80) for _ in range(2)]

        self.assertEqual(results, ["Ragu-Ragu", "Tenang"])

    def test_interrupt_restarts_panic_recovery(self):
        filter_ = HysteresisFilter(initial_label=2)

        for _ in range(3):
            self.assertEqual(filter_.update(2, 0.95, v=0.49, omega=44.9), "Panik")
        filter_.interrupt()
        results = [filter_.update(2, 0.95, v=0.49, omega=44.9) for _ in range(4)]

        self.assertEqual(results, ["Panik", "Panik", "Panik", "Tenang"])
