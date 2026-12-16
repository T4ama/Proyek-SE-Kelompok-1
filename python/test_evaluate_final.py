import unittest

from sklearn.tree import DecisionTreeClassifier

from evaluate_final import compare_test


class FinalEvaluationTests(unittest.TestCase):
    def test_same_held_out_sequence_for_raw_original_and_calibrated(self):
        features = [(1.7, 0, 0, 0), (1.7, 50, 0, 0), (2.6, 150, 0, 0)]
        model = DecisionTreeClassifier(random_state=42).fit(features, [0, 1, 2])
        train = [(*row, label, "A") for label, row in enumerate(features)] * 7
        test = [(*features[label], label, "B") for label in [0, 1, 1, 1, 1, 2]]

        rows, outputs = compare_test(model, train + test)

        self.assertEqual(rows, test)
        self.assertEqual(outputs["Random Forest"], [0, 1, 1, 1, 1, 2])
        self.assertEqual(outputs["Histeresis awal"], [0, 0, 0, 0, 0, 0])
        self.assertEqual(outputs["Histeresis baru"], [0, 0, 0, 0, 1, 1])

    def test_rejects_interleaved_test_sessions(self):
        train = [(1.7, 0, 0, 0, label, "A") for label in [0, 1, 2] * 4]
        test = [(1.7, 0, 0, 0, 0, "B"), (1.7, 0, 0, 0, 1, "C"), (2.6, 150, 0, 0, 2, "B")]
        with self.assertRaisesRegex(ValueError, "urutan"):
            compare_test(None, train + test)
