from contextlib import redirect_stdout
from io import StringIO
import unittest

from validate_playtest import read_playtest, report


HEADER = "v,omega,C,R,label,session_id\n"


class PlaytestTests(unittest.TestCase):
    def test_parses_features_and_keeps_session_ids_as_text(self):
        samples = read_playtest(StringIO(HEADER + "1.70,55.25,0,1,2, 001 \n"))
        self.assertEqual(samples, [(1.7, 55.25, 0, 1, 2, "001")])

    def test_rejects_missing_or_wrong_header_and_empty_template(self):
        for text in ("", "v,omega,C,R,label\n", "v,omega,R,C,label,session_id\n", HEADER):
            with self.subTest(text=text), self.assertRaises(ValueError):
                read_playtest(StringIO(text))

    def test_reports_line_and_invalid_field(self):
        for column, value in (
            ("v", ""), ("v", "-0.1"), ("v", "NaN"), ("omega", "inf"),
            ("omega", "abc"), ("C", "1.5"), ("C", "-1"), ("R", "0.1"),
            ("R", "NaN"), ("label", "3"), ("label", ""), ("session_id", "  "),
        ):
            fields = ["1.7", "30", "0", "1", "0", "S1"]
            fields[HEADER.strip().split(",").index(column)] = value
            text = HEADER + "0,0,0,0,1,S1\n" + ",".join(fields) + "\n"
            with self.subTest(column=column, value=value):
                with self.assertRaisesRegex(ValueError, f"Baris 3.*{column}"):
                    read_playtest(StringIO(text))

    def test_rejects_short_long_and_malformed_rows(self):
        for row in ("1,2,3,4,0", "1,2,3,4,0,S1,extra", '1,2,3,4,0,"S1'):
            with self.subTest(row=row), self.assertRaisesRegex(ValueError, "Baris 2"):
                read_playtest(StringIO(HEADER + row))

    def test_counts_samples_and_distinct_sessions_for_each_class(self):
        text = HEADER + "".join(
            f"0,0,0,0,{label},{session}\n"
            for session in ("01", "1") for label in (0, 0, 1, 2)
        )
        with redirect_stdout(StringIO()) as output:
            self.assertTrue(report(read_playtest(StringIO(text))))
        self.assertIn("8 sampel", output.getvalue())
        self.assertIn("Tenang 4 sampel (50.0%), 2 sesi", output.getvalue())
        self.assertIn("Ragu-Ragu 2 sampel (25.0%), 2 sesi", output.getvalue())

    def test_repeated_rows_in_one_session_and_missing_class_are_insufficient(self):
        text = HEADER + "1,0,0,0,0,S1\n1,0,0,0,0,S2\n" + "0,55,0,0,1,S1\n" * 2
        with redirect_stdout(StringIO()) as output:
            self.assertFalse(report(read_playtest(StringIO(text))))
        self.assertIn("Ragu-Ragu 2 sampel (50.0%), 1 sesi", output.getvalue())
        self.assertIn("Panik 0 sampel (0.0%), 0 sesi", output.getvalue())
