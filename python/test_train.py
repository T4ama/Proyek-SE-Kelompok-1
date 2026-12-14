import unittest
from pathlib import Path
from tempfile import NamedTemporaryFile

import joblib

from train import train_model


class TrainingTests(unittest.TestCase):
    def setUp(self):
        with NamedTemporaryFile(delete=False) as data, NamedTemporaryFile(delete=False) as model:
            self.data = Path(data.name)
            self.model = Path(model.name)
        self.addCleanup(self.data.unlink)
        self.addCleanup(self.model.unlink)
        self.rows = "v,omega,C,R,label,session_id\n" + (
            "1.7,0,0,0,0,A\n1.7,70,0,0,1,A\n2.6,150,1,1,2,A\n" * 4
        )

    def test_saved_forest_uses_only_training_sessions_and_four_features(self):
        self.data.write_text(self.rows + "90,90,0,0,0,B\n91,91,0,0,1,B\n92,92,0,0,2,B\n")
        train_model(self.data, self.model)
        forest = joblib.load(self.model)
        self.assertEqual(forest.n_features_in_, 4)
        self.assertEqual(forest.classes_.tolist(), [0, 1, 2])
        for tree in forest.estimators_:
            self.assertEqual(tree.tree_.weighted_n_node_samples[0], 12)
        self.assertEqual(forest.predict([[1.7, 0, 0, 0], [1.7, 70, 0, 0], [2.6, 150, 1, 1]]).tolist(),
                         [0, 1, 2])

    def test_unsplittable_data_preserves_previous_model(self):
        self.data.write_text(self.rows)
        self.model.write_bytes(b"model lama")
        with self.assertRaises(ValueError):
            train_model(self.data, self.model)
        self.assertEqual(self.model.read_bytes(), b"model lama")
