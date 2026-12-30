"""Small harness checks independent of the .NET builds."""

import tempfile
import unittest
from pathlib import Path
from unittest.mock import patch

import run


class ComparisonTests(unittest.TestCase):
    def test_savings_use_per_task_median_and_keep_losses(self):
        rows = [
            {"standalone": 70, "library": 10, "compact": 12},
            {"standalone": 60, "library": 20, "compact": 20},
            {"standalone": 500, "library": 400, "compact": 100},
        ]
        stats = run.summarize(rows)
        self.assertEqual(stats["median_savings_pct"]["library"], 0)
        self.assertEqual(stats["shortest_tokens"], 130)
        self.assertEqual(stats["wins"], 1)

    def test_domain_effect_is_separate_from_binding_effect(self):
        rows = {
            "control": dict.fromkeys(run.VARIANTS, 10),
            "report": {"standalone": 200, "library": 100, "compact": 101, "domain": 25, "extended": 26},
        }
        stats = run.domain_comparison(rows)
        self.assertEqual(stats["n"], 1)
        self.assertEqual(stats["domain_vs_helper_pct"], 75)
        self.assertEqual(stats["extended_vs_domain_pct"], -4)

    def test_measured_variants_are_isolated_and_the_library_always_runs(self):
        with tempfile.TemporaryDirectory() as temp:
            path = Path(temp)
            (path / "input").mkdir()
            (path / "input" / "config").write_text("fresh")
            (path / "expected.txt").write_text("ok\n")
            case = run.Case("files", dict.fromkeys(run.VARIANTS, "test"), directory=path)
            calls = []

            def execute(binary, name, variant, cwd):
                calls.append(variant)
                file = cwd / "config"
                self.assertEqual(file.read_text(), "fresh")
                file.write_text("changed")
                return "ok\n", ""

            with patch.object(run, "execute", execute):
                run.verify(None, None, "case", case, path)
            self.assertEqual(calls, list(run.VARIANTS))
            self.assertEqual((path / "input" / "config").read_text(), "fresh")

    def test_wrong_expected_output_or_stderr_fails_even_if_variants_agree(self):
        for result in [("bad\n", ""), ("ok\n", "unexpected error")]:
            with self.subTest(result=result), tempfile.TemporaryDirectory() as temp:
                path = Path(temp)
                (path / "expected.txt").write_text("ok\n")
                case = run.Case("files", dict.fromkeys(run.VARIANTS, "code"), directory=path)
                with patch.object(run, "execute", return_value=result):
                    with self.assertRaisesRegex(RuntimeError, "case/standalone"):
                        run.verify(None, None, "case", case, path)


if __name__ == "__main__":
    unittest.main()
