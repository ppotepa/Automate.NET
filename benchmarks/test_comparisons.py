"""Small harness checks independent of the .NET builds."""

import tempfile
import unittest
from pathlib import Path
from subprocess import CompletedProcess
from unittest.mock import patch

import costs
import run


class ComparisonTests(unittest.TestCase):
    def test_rotation_uses_the_default_compiler_and_independent_inputs(self):
        rotation = run.load_rotation()
        self.assertEqual(len(rotation), 3)
        self.assertFalse(rotation.keys() & run.load_cases([]).keys())
        with tempfile.TemporaryDirectory() as temp:
            for name, case in rotation.items():
                self.assertEqual(len(case.fixtures()), 4 if name == "rotation.stock" else 3)
                with patch.object(run, "run") as invoke, patch.object(run, "matches_default", return_value=True):
                    run.prepare(Path(temp), "compiler", name, case)
                    command = invoke.call_args.args
                    self.assertEqual(len(command), 4)
                    self.assertEqual(case.default_variants, {"compact"})

    def test_reference_is_fixed_and_rejects_missing_or_duplicate_ids(self):
        selection = run.HERE / "reference.txt"
        selected = run.load_cases([], selection)
        self.assertEqual(len(selected), 100)
        self.assertEqual(sum(len(case.fixtures()) for case in selected.values()), 114)
        self.assertFalse(any(case.group == "outcome" for case in selected.values()))
        with tempfile.TemporaryDirectory() as temp:
            manifest = Path(temp) / "ids"
            manifest.write_text("unrelated\n" * 100)
            with self.assertRaisesRegex(ValueError, "distinct"):
                run.load_cases([], manifest)
            manifest.write_text("\n".join([*list(selected)[1:], "removed-task"]))
            with self.assertRaisesRegex(ValueError, "Missing reference tasks"):
                run.load_cases([], manifest)

    def test_unselected_scenarios_are_never_loaded(self):
        original = run.scenario

        def guarded(path):
            if path.parent.name == "outcome":
                raise ValueError("unfinished")
            return original(path)

        with patch.object(run, "scenario", guarded):
            run.load_cases([], run.HERE / "reference.txt")
            run.load_cases(["json"])
            with self.assertRaisesRegex(ValueError, "unfinished"):
                run.load_cases([])

    def test_hashes_include_all_inputs_expected_bytes_and_shared_code(self):
        with tempfile.TemporaryDirectory() as temp:
            root = Path(temp)
            case = run.Case("files", dict.fromkeys(run.VARIANTS, "test"), directory=root)
            (root / "expected.txt").write_bytes(b"ok")
            extra = root / "more" / "extra"
            (extra / "input").mkdir(parents=True)
            (extra / "expected-files").mkdir()
            (extra / "expected.txt").write_bytes(b"ok")
            for path in (extra / "input" / "data", extra / "expected-files" / "out", extra / "expected.txt"):
                path.write_bytes(b"ab")
                initial = run.fingerprints(case)
                path.write_bytes(b"ba")
                self.assertNotEqual(run.fingerprints(case)["fixture_hash"], initial["fixture_hash"])
            case.helpers = ("another helper",)
            changed = run.fingerprints(case)["source_hashes"]
            self.assertNotEqual(changed["library"], initial["source_hashes"]["library"])
            self.assertEqual(changed["compact"], initial["source_hashes"]["compact"])

    def test_default_translation_must_match_the_compiled_source_or_report_unsupported_syntax(self):
        with tempfile.TemporaryDirectory() as temp:
            root = Path(temp)
            output = root / "expected.cs"
            output.write_text("translated")

            def invoke(command, **kwargs):
                source = Path(command[3]).read_text().strip()
                (Path(command[4]) / (Path(source).name + ".g.cs")).write_text("translated")
                return CompletedProcess(command, 0)

            with patch.object(run.subprocess, "run", invoke):
                self.assertTrue(run.matches_default("compiler", root / "ok.autocs", output))
                output.write_text("different")
                with self.assertRaisesRegex(RuntimeError, "differs"):
                    run.matches_default("compiler", root / "bad.autocs", output)
            failures = [(1, "error AUTOCS001: disabled"), (1, "error AUTOCS002: read failed"), (2, "usage")]
            for index, (code, error) in enumerate(failures):
                with patch.object(run.subprocess, "run", return_value=CompletedProcess([], code, stderr=error)):
                    source = root / f"case-{index}.autocs"
                    if "001" in error:
                        self.assertFalse(run.matches_default("compiler", source, output))
                    else:
                        with self.assertRaisesRegex(RuntimeError, "failed"):
                            run.matches_default("compiler", source, output)

    def test_profiles_count_individual_definitions_once_and_reuse_CSharp_when_unsupported(self):
        cases = {
            "a": run.Case("Process", {}, ("git", "dotnet"), default_variants={"compact"}),
            "b": run.Case("Process", {}, ("git",), default_variants={"compact"}),
            "c": run.Case("pair", {}),
        }
        rows = {
            "a": dict(standalone=90, library=10, compact=8),
            "b": dict(standalone=55, library=15, compact=16, domain=11, extended=9),
            "c": dict(standalone=7, library=10, compact=6),
        }
        data = costs.profiles(cases, rows, len)
        self.assertEqual(data["default_matches"], 2)
        self.assertEqual(data["fixed"]["C# with helpers"]["shared_setup"], 9)
        default = data["fixed"]["Default project"]
        self.assertEqual((default["wins"], default["ties"], default["losses"]), (1, 1, 1))
        self.assertEqual(default["body_tokens"], 34)
        self.assertEqual(data["shortest"]["C#"]["body_tokens"], 28)
        self.assertEqual(data["shortest"]["Default project"]["body_tokens"], 26)
        self.assertEqual(data["shortest"]["CLI experiments"]["body_tokens"], 23)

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
            (path / "expected-files").mkdir()
            (path / "expected-files" / "config").write_text("changed")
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

    def test_exact_files_are_checked_even_when_stdout_matches(self):
        for action in ("extra", "removed", "newline", "missing"):
            with self.subTest(action=action), tempfile.TemporaryDirectory() as temp:
                root = Path(temp)
                (root / "expected.txt").write_text("ok\n")
                (root / "input").mkdir()
                (root / "input" / "a").write_bytes(b"one")
                (root / "expected-files").mkdir()
                (root / "expected-files" / "b").write_bytes(b"two")
                case = run.Case("files", dict.fromkeys(run.VARIANTS, "test"), directory=root)

                def execute(binary, name, variant, cwd):
                    if action != "missing":
                        (cwd / "b").write_bytes(b"two\n" if action == "newline" else b"two")
                    if action == "extra":
                        (cwd / "temp").touch()
                    if action == "removed":
                        (cwd / "a").unlink()
                    return "ok\n", ""

                with patch.object(run, "execute", execute):
                    with self.assertRaisesRegex(RuntimeError, "unexpected file changes"):
                        run.verify(None, None, "case", case, root)

    def test_every_variant_runs_on_each_fixture_in_a_fresh_directory(self):
        with tempfile.TemporaryDirectory() as temp:
            root = Path(temp)
            case = run.Case("workflows", dict.fromkeys(run.VARIANTS, "test"), directory=root)
            with self.assertRaises(ValueError):
                case.fixtures()
            for path, text in [(root, "first"), (root / "more" / "empty", "second")]:
                (path / "input").mkdir(parents=True)
                (path / "input" / "value").write_text(text)
                (path / "expected.txt").write_text(text)
            dirs = set()

            def execute(binary, name, variant, cwd):
                dirs.add(cwd)
                return (cwd / "value").read_text(), ""

            with patch.object(run, "execute", execute):
                run.verify(None, None, "case", case, root)
            self.assertEqual(len(dirs), 6)

    def test_wrong_expected_output_or_stderr_fails_even_if_variants_agree(self):
        for result in [("bad\n", ""), ("ok\n", "unexpected error")]:
            with self.subTest(result=result), tempfile.TemporaryDirectory() as temp:
                path = Path(temp)
                (path / "expected.txt").write_text("ok\n")
                case = run.Case("files", dict.fromkeys(run.VARIANTS, "code"), directory=path)
                with patch.object(run, "execute", return_value=result):
                    with self.assertRaisesRegex(RuntimeError, "case/standalone"):
                        run.verify(None, None, "case", case, path)

    def test_dynamic_arguments_never_reuse_the_space_splitting_helper(self):
        argv = run.load_cases(["argv", "argvcheck"])
        self.assertTrue(argv)
        for case in argv.values():
            with self.subTest(path=case.directory):
                self.assertIn("ArgumentList.Add", case.source("standalone"))
                self.assertIn('CaptureAsync("git", args)', case.library_setup)
                self.assertNotIn(".Split(", case.library_setup)
                self.assertNotIn(case.library_setup, case.source("compact"))

    def test_shared_import_is_removed_once_from_the_comparison(self):
        source = run.PAIR_IMPORT + "\n\nvar pair = await BothAsync(A, B);"
        case = run.Case("pair", {"library": source})
        rows = {"one": {"compact": 16}}
        stats = run.shared_import_comparison({"one": case}, rows, len)["pair"]
        self.assertEqual(stats["body_total"], len("var pair = await BothAsync(A, B);"))
        self.assertEqual(stats["global_import_tokens"], len("global " + run.PAIR_IMPORT))
        case.code["library"] = source + "\n" + run.PAIR_IMPORT
        with self.assertRaises(ValueError):
            run.shared_import_comparison({"one": case}, rows, len)

    def test_independent_submissions_count_one_brief_per_author(self):
        examples = {"brief.first": dict.fromkeys(run.VARIANTS, 10), "brief.second": dict.fromkeys(run.VARIANTS, 13)}
        unrelated = {"other": dict.fromkeys(run.VARIANTS, 900)}
        self.assertEqual(run.authoring_comparison(unrelated, len), {})
        with patch.object(run, "read", side_effect=['{"standalone":"a","library":"bb","compact":"ccc"}', "test"]):
            authors = run.authoring_comparison(examples | unrelated, len)
        self.assertEqual(authors["compact"], {"brief_and_role": 9, "source": 23, "combined": 32})
        self.assertEqual(authors["library"]["combined"], 31)
        self.assertEqual(authors["standalone"]["combined"], 30)

    def test_ordered_git_helper_is_shared_and_not_part_of_the_bcl_source(self):
        for case in run.load_cases(["many", "manycheck"]).values():
            with self.subTest(path=case.directory):
                self.assertIn("MapAsync", case.library_setup)
                self.assertIn("ct, args(item)", case.library_setup)
                for variant in ["library", "compact"]:
                    self.assertIn(case.library_setup, case.source(variant))
                self.assertNotIn(case.library_setup, case.source("standalone"))


if __name__ == "__main__":
    unittest.main()
