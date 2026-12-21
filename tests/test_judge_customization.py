"""Offline checks for the Jev rubric boundary and evidence cache."""
import sys
import tempfile
import unittest
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent.parent / 'tools'))
import judge_customization as judge


class TestCustomizationJudge(unittest.TestCase):
    def setUp(self):
        self.answers = {key: {"type": "noul", "noul": .5} for key in judge.QUESTIONS}
        self.raw = {"model": judge.RETURNED_MODEL, "answers": self.answers}

    def test_model_answer_keys_and_probabilities_are_strict(self):
        judge.validate(self.raw)
        with self.assertRaises(ValueError):
            judge.validate(dict(self.raw, model=judge.RETURNED_MODEL + "-other"))
        for value in (True, "0.5", None, -1, 1.01, float("nan")):
            self.answers["body_attached"]["noul"] = value
            with self.assertRaises(ValueError):
                judge.validate(self.raw)
        self.answers.pop("body_attached")
        with self.assertRaises(ValueError):
            judge.validate(self.raw)

    def test_checks_use_the_unrounded_boundary(self):
        self.answers["body_attached"]["noul"] = .4999999
        score, _, passed = judge.score_answers(self.answers)
        self.assertFalse(passed["body_attached"])
        self.assertTrue(passed["body_blends"])
        self.assertAlmostEqual(score, 100 * 37 / 38)

    def test_details_are_distinct_and_have_equal_weight(self):
        self.assertEqual((len(judge.ORIGINAL), len(judge.DETAILS), len(judge.QUESTIONS)), (19, 19, 38))
        self.assertEqual(len(set(judge.QUESTIONS.values())), 38)
        for name in judge.DETAILS:
            self.answers[name]["noul"] = .49
        score, _, passed = judge.score_answers(self.answers)
        self.assertEqual(score, 50)
        self.assertEqual(judge.breakdown(passed), {
            "original": {"passed": 19, "total": 19}, "details": {"passed": 0, "total": 19}})
        with self.assertRaises(ValueError):
            judge.validate(dict(self.raw, answers={k: self.answers[k] for k in judge.ORIGINAL}))

    def test_replacing_any_evidence_invalidates_cached_decision(self):
        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp)
            ref = root / 'ref'
            ref.mkdir()
            images = [root / f"car-{i}.png" for i in range(1, 4)]
            refs = [ref / p.name for p in images]
            for file in images + refs:
                file.write_bytes(b"original")
            notes = root / 'car-measurements.txt'
            notes.write_text("measured\n" * 12)
            def payload():
                return judge.payload(images, 'car', 'Test car', ref)
            for file in images + refs + [notes]:
                before = payload()
                file.write_bytes(file.read_bytes().replace(b"original", b"updated").replace(b"measured", b"changed"))
                self.assertNotEqual(before, payload())


if __name__ == '__main__':
    unittest.main()
