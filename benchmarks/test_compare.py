import unittest

import compare


def report(**tasks):
    return {encoding: {"cases": {key: dict(zip(compare.VARIANTS, values, strict=True))
                                 for key, values in tasks.items()}}
            for encoding in compare.ENCODINGS}


class CompareTests(unittest.TestCase):
    def test_equal_counts_can_hide_source_or_fixture_changes(self):
        before, after = (report(a=(10, 10, 8)) for _ in range(2))
        for encoding in compare.ENCODINGS:
            before[encoding]["cases"]["a"].update(source_hashes={"library": "old"}, fixture_hash="old", default_variants=[])
            after[encoding]["cases"]["a"].update(source_hashes={"library": "new"}, fixture_hash="new", default_variants=["compact"])
        text = compare.compare(before, after)
        for name in ("Source text", "Fixture files", "Default syntax support"):
            self.assertEqual(text.count(f"{name} changed for `a`"), 1)

    def test_only_shared_tasks_count_and_each_has_equal_weight(self):
        same = dict(a=(100, 50, 25), b=(20, 10, 10), c=(10, 5, 10))
        before = report(removed=(1, 1, 1000), **same)
        after = report(added=(1000, 1000, 1), **same)
        text = compare.compare(before, after)
        self.assertIn("Added (1)** `added`", text)
        self.assertIn("Removed (1)** `removed`", text)
        self.assertEqual(text.count("| 130 | 65 | 45 | +50.00% | +0.00% |"), 4)
        self.assertNotIn("Warning", text)

    def test_reference_drift_without_compact_change_and_optional_metadata(self):
        before = report(x=(12, 12, 6), y=(30, 30, 30))
        after = report(x=(10, 10, 6), y=(30, 30, 30))
        before["o200k_base"]["cases"]["y"]["common"] = 0
        after["o200k_base"]["cases"]["y"]["common"] = 2
        after["cl100k_base"]["cases"]["y"]["input_sets"] = 1
        text = compare.compare(before, after)
        self.assertEqual(text.count("| 1 | +0 | - | - |"), 2)
        self.assertIn("counts changed for `x`", text)
        self.assertIn("input count changed for `y`", text)

    def test_changes_are_ranked_by_token_delta_for_each_encoding(self):
        before = report(**{key: (20, 20, 10) for key in "abcdef"})
        after = report(**{key: (20, 20, n) for key, n in zip("abcdef", [11, 12, 15, 15, 9, 3])})
        after["cl100k_base"]["cases"]["c"]["compact"] = 10
        text = compare.compare(before, after)
        self.assertIn("| o200k_base | 0 | +5 | `c` +5, `d` +5, `b` +2 | `f` -7, `e` -1 |", text)
        self.assertIn("| cl100k_base | 0 | +0 | `d` +5, `b` +2, `a` +1 |", text)

    def test_incompatible_reports(self):
        valid = report(x=(1, 1, 1))
        with self.assertRaisesRegex(ValueError, "No task IDs in common"):
            compare.compare(valid, report(y=(1, 1, 1)))
        with self.assertRaisesRegex(ValueError, "encodings"):
            compare.compare(valid, {"o200k_base": valid["o200k_base"]})
        mismatch = report(x=(1, 1, 1))
        mismatch["cl100k_base"]["cases"].clear()
        with self.assertRaisesRegex(ValueError, "inconsistent task IDs"):
            compare.compare(mismatch, valid)

    def test_invalid_token_counts(self):
        valid = report(x=(1, 1, 1))
        for value in (0, -1, True, 2.5, None):
            with self.subTest(value=value), self.assertRaisesRegex(ValueError, "after/o200k_base/x/library"):
                compare.compare(valid, report(x=(1, value, 1)))


if __name__ == "__main__":
    unittest.main()
