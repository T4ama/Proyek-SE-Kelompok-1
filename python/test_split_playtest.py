from io import StringIO
import unittest

from split_playtest import split_by_session
from validate_playtest import read_playtest


def samples_for(groups):
    return [(1.7, 30.0, 0, 0, label, session)
            for session, labels in groups.items() for label in labels]


class SessionSplitTests(unittest.TestCase):
    def assert_valid_split(self, samples, expected_test_count):
        train, test = split_by_session(samples)
        self.assertCountEqual(train + test, samples)
        self.assertEqual(len(test), expected_test_count)
        self.assertTrue({row[5] for row in train}.isdisjoint(row[5] for row in test))
        for part in (train, test):
            self.assertEqual({row[4] for row in part}, {0, 1, 2})
        self.assertEqual(split_by_session(samples), (train, test))

    def test_targets_sample_count_even_when_sessions_differ_in_size(self):
        samples = samples_for({"A": [0, 1, 2] * 3, "B": [0, 1, 2], "C": [0, 1, 2, 0, 1]})
        self.assert_valid_split(samples, 3)

    def test_keeps_text_ids_distinct_and_preserves_duplicate_rows(self):
        csv = "v,omega,C,R,label,session_id\n" + "".join(
            f"1,0,0,0,{label},{session}\n"
            for session in ("01", "1") for label in (0, 0, 1, 2)
        )
        self.assert_valid_split(read_playtest(StringIO(csv)), 4)

    def test_can_use_multiple_single_class_sessions_for_the_test_set(self):
        samples = samples_for({"A": [0] * 12, "B": [1] * 12, "C": [2] * 12,
                               "D": [0] * 3, "E": [1] * 3, "F": [2] * 3})
        self.assert_valid_split(samples, 9)

    def test_rejects_impossible_split_even_with_two_sessions_per_class(self):
        samples = samples_for({"A": [0, 1], "B": [1, 2], "C": [2, 0]})
        with self.assertRaisesRegex(ValueError, "tiga kelas"):
            split_by_session(samples)

    def test_rejects_empty_missing_class_or_single_session_coverage(self):
        for groups in ({}, {"A": [0, 1, 2]}, {"A": [0, 1], "B": [0, 1]},
                       {"A": [0, 1, 2], "B": [0, 1]}):
            with self.subTest(groups=groups), self.assertRaises(ValueError):
                split_by_session(samples_for(groups))
