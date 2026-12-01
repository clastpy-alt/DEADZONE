#!/usr/bin/env python3
"""Self-tests for Tools/file_integrity.py. Run: python -I Tools/test_file_integrity.py"""
import sys
import unittest
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
import file_integrity as fi  # noqa: E402


class PrefixTests(unittest.TestCase):
    def test_triple_prefix_repaired(self):
        text = "1\t1\t1\tusing X;\n2\t2\t2\t\n3\t3\t3\tclass A {}\n"
        fixed, count = fi.repair_text(text)
        self.assertEqual(fixed, "using X;\n\nclass A {}\n")
        self.assertEqual(count, 3)

    def test_triple_wrapped_blank_line_leaves_no_number(self):
        fixed, _ = fi.repair_text("1\t1\t1\tusing X;\n2\t2\t2\n3\t3\t3\tclass A {}\n")
        self.assertEqual(fixed, "using X;\n\nclass A {}\n")

    def test_residual_self_numbered_line_detected_and_cleared(self):
        text = "using X;\nusing Y;\n3\nclass A {}\n"
        self.assertEqual(fi.corrupt_lines(text.split("\n")), [2])
        self.assertEqual(fi.repair_text(text)[0], "using X;\nusing Y;\n\nclass A {}\n")

    def test_single_prefix_run_and_bare_blank_repaired(self):
        fixed, count = fi.repair_text("1\ta\n2\n3\tb\n")
        self.assertEqual((fixed, count), ("a\n\nb\n", 3))

    def test_crlf_and_bom_preserved(self):
        fixed, _ = fi.repair_text("﻿1\tx\r\n2\ty\r\n")
        self.assertEqual(fixed, "﻿x\r\ny\r\n")

    def test_legitimate_numbers_untouched(self):
        text = "Step 1\n5\n| 3 | 4 |\n7\tlone tab value\n"
        self.assertEqual(fi.repair_text(text), (text, 0))


class ValidatorTests(unittest.TestCase):
    def test_csharp_balanced_with_strings_and_comments(self):
        src = 'class A { string s = "}"; char c = \'{\'; // }\n /* { */ string v = @"a""}"; ' \
              'string i = $"x{(1 + 2)}{{y}}"; }\n'
        self.assertIsNone(fi.check_csharp(src))

    def test_csharp_truncated_file_detected(self):
        self.assertIn("unclosed", fi.check_csharp("class A { void M() { }\n"))

    def test_csharp_extra_brace_detected(self):
        self.assertIn("unbalanced", fi.check_csharp("class A { }\n}\n"))

    def test_json(self):
        self.assertIsNone(fi.check_json('﻿{"a": [1, 2]}'))
        self.assertIsNotNone(fi.check_json('{"a": [1, 2}'))

    def test_markdown_fence(self):
        self.assertIsNone(fi.check_markdown("```cs\nx\n```\n"))
        self.assertIsNotNone(fi.check_markdown("```cs\nx\n"))

    def test_conflict_marker(self):
        self.assertTrue(any("conflict" in p for p in fi.check_text("a.cs", "<<<<<<< HEAD\nx\n")))


if __name__ == "__main__":
    unittest.main(verbosity=1)
