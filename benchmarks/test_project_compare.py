"""Guard the generated project variants and the source-size model."""

import re
import tempfile
import unittest
from pathlib import Path

import project_compare as projects


class ProjectTests(unittest.TestCase):
    def setUp(self):
        self.branch = projects.HERE / "cases" / "branch.autocs"
        self.target = projects.HERE / "cases" / "target-version.autocs"

    def test_direct_and_mixed_calls_preserve_arguments_and_imports(self):
        direct = projects.program("direct", [self.branch])
        self.assertIn('CaptureAsync("git", "rev-parse", "--abbrev-ref", "HEAD")', direct)
        self.assertNotIn("static Task", direct)
        self.assertNotIn(projects.XML, direct)
        mixed = projects.program("git_wrapper", [self.branch, self.target])
        self.assertIn('CaptureAsync("dotnet", "--version")', mixed)
        self.assertIn('await Git("show HEAD:Directory.Build.props")', mixed)
        self.assertEqual(mixed.count("static Task<string> Git("), 1)
        self.assertNotIn("static Task<string> Dotnet(", mixed)
        self.assertEqual(mixed.count(projects.XML), 1)
        self.assertEqual(projects.project("git_wrapper", "1.0"), projects.project("direct", "1.0"))

    def test_existing_code_counts_only_the_added_blocks(self):
        cases = [self.branch, self.target]
        for variant in ("library", "compact"):
            added = projects.program(variant, cases, existing=True)
            self.assertNotIn("using ", added)
            self.assertNotIn("static Task", added)
            self.assertIn(added, projects.program(variant, cases))

    def test_all_subsets_count_once_and_use_the_shortest_hosting_option(self):
        cases = [self.branch, self.target]
        xml = dict.fromkeys(projects.VARIANTS, 20)
        xml["compact"] = 30
        groups = projects.model(cases, len, xml)
        self.assertEqual([g["count"] for g in groups], [2, 1])
        full = groups[1]["samples"][0]
        self.assertEqual(full["tasks"], ["branch", "target-version"])
        best = min(len(projects.program(v, cases)) for v in projects.WRAPPERS) + 20
        self.assertEqual(full["new"]["compact"], len(projects.program("compact", cases)) + 30)
        self.assertAlmostEqual(full["new_savings"], 100 * (1 - full["new"]["compact"] / best))
        self.assertEqual(full["existing"]["library"], len(projects.program("library", cases, existing=True)))

    def test_unrecognized_arguments_do_not_generate_a_different_command(self):
        with tempfile.TemporaryDirectory() as temp:
            path = Path(temp) / "report.cs"
            path.write_text('var version = await Git("status");\nvar info = await Git(command);')
            with self.assertRaisesRegex(ValueError, "Unexpected process call syntax"):
                projects.program("direct", [path.with_suffix(".autocs")])

    def test_full_variants_keep_the_same_literal_commands_in_source_order(self):
        cases = sorted((projects.HERE / "cases").glob("*.autocs"))

        def commands(source):
            # Only the simple literal calls used by this fixed project.
            pattern = (r'await (Git|Dotnet)\("([^"]+)"\)|'
                       r'await CaptureAsync\("([^"]+)", ([^)]*)\)|'
                       r':= \$(git|dotnet) ([^;]+);')
            for helper, literal, direct, args, binding, text in re.findall(pattern, source):
                if helper:
                    yield [helper.lower(), *literal.split(" ")]
                elif direct:
                    yield [direct, *re.findall(r'"([^"]+)"', args)]
                else:
                    yield [binding, *text.split(" ")]

        expected = list(commands(projects.program("standalone", cases)))
        self.assertEqual(len(expected), 20)
        for variant in projects.VARIANTS:
            with self.subTest(variant=variant):
                source = projects.program(variant, cases)
                self.assertEqual(list(commands(source)), expected)
                if variant in projects.ALTERNATIVES:
                    blocks = projects.program(variant, cases, existing=True)
                    self.assertEqual(blocks.count("\n}\n"), len(cases))
                    self.assertFalse("using " in blocks or "Task<string>" in blocks)
                    self.assertEqual(list(commands(blocks)), expected)


if __name__ == "__main__":
    unittest.main()
