import unittest

from sklearn.tree import DecisionTreeClassifier

from evaluate import evaluate_model


class EvaluationTests(unittest.TestCase):
    def test_scores_only_held_out_rows_with_actual_labels_on_matrix_rows(self):
        features = [(1.7, 0, 0, 0), (1.7, 90, 0, 0), (2.6, 150, 1, 0)]
        model = DecisionTreeClassifier(random_state=42).fit(features, [0, 1, 2])
        train = [(*row, label, "A") for label, row in enumerate(features)] * 4
        test = [(*features[0], 0, "B"), (*features[0], 1, "B"), (*features[2], 2, "B")]

        report, matrix = evaluate_model(model, train + test)

        self.assertEqual(matrix.tolist(), [[1, 0, 0], [1, 0, 0], [0, 0, 1]])
        self.assertAlmostEqual(report["accuracy"], 2 / 3)
        self.assertEqual(report["Tenang"]["precision"], 0.5)
        self.assertEqual(report["Tenang"]["recall"], 1)
        self.assertAlmostEqual(report["Tenang"]["f1-score"], 2 / 3)
        self.assertEqual(report["Ragu-Ragu"]["precision"], 0)
