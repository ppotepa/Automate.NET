"""Check the preservation harness independently of the .NET compiler."""

import tempfile
import unittest
from codecs import BOM_UTF8
from pathlib import Path
from unittest.mock import patch

import compatibility


class CompatibilityTests(unittest.TestCase):
    def test_marker_starts_a_new_line_without_normalizing_existing_text(self):
        source = b"// one\r\n// two\n// three  "
        self.assertEqual(compatibility.with_marker(source), source + b"\r\n// :=\r\n")

    def test_selects_nul_delimited_csharp_names_and_rejects_an_empty_corpus(self):
        names = b"src/a b.cs\0tests/x.autocs\0tests/x.csproj\0samples/a.cs\0"
        with patch.object(compatibility.subprocess, "check_output", return_value=names):
            self.assertEqual(compatibility.tracked_sources(), [Path("src/a b.cs"), Path("samples/a.cs")])
        with patch.object(compatibility.subprocess, "check_output", return_value=b""):
            with self.assertRaisesRegex(ValueError, "No tracked"):
                compatibility.tracked_sources()

    def test_batch_ignores_bom_and_detects_a_release_only_line_ending_change(self):
        def translate(command, *, cwd, **kwargs):
            _, _, mode, manifest, output, symbols = command
            self.assertEqual(mode, "--batch")
            relative = Path(manifest.read_bytes().decode("utf-8").rstrip("\n"))
            source = cwd / relative
            self.assertEqual(source.read_bytes(), BOM_UTF8 + b"// text  \r\n// :=\r\n")
            body = source.read_bytes().removeprefix(BOM_UTF8)
            if "RELEASE" in symbols.split(","):
                body = body.replace(b"\r\n", b"\n")
            generated = output / (str(relative) + ".g.cs")
            generated.parent.mkdir(parents=True)
            generated.write_bytes(BOM_UTF8 + f'#line 1 "{source}"\n'.encode() + body)

        with tempfile.TemporaryDirectory() as temp:
            root = Path(temp)
            path = Path("src/a b.cs")
            (root / path).parent.mkdir()
            (root / path).write_bytes(BOM_UTF8 + b"// text  \r\n")
            with patch.object(compatibility, "REPO", root), patch.object(compatibility.subprocess, "run", translate):
                with self.assertRaisesRegex(ValueError, "Release: translation changed"):
                    compatibility.verify("compiler.dll", root / "work", [path])
