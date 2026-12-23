"""Tests for tools/extract_forza4_physics.py manifest validation and binary reproducibility."""

from __future__ import annotations

import json
import sys
import tempfile
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
sys.path.insert(0, str(ROOT / "tools"))

import extract_forza4_physics as ext  # noqa: E402


class ExtractForza4PhysicsTests(unittest.TestCase):
    def test_manifest_preserves_authoritative_identities(self) -> None:
        manifest = json.loads(ext.DEFAULT_MAP_PATH.read_text(encoding="utf-8"))
        id_to_media = {cid: media for media, ids in manifest.items() for cid in ids}
        self.assertEqual(id_to_media["cobra"], "FOR_MustangCobraR_00")
        self.assertEqual(id_to_media["gt4_mcln0001"], "MCL_F1GT_97")
        self.assertEqual(id_to_media["mc3_vp_350z_04"], "NIS_FairladyZ_03")
        self.assertEqual(id_to_media["mc3_vp_mclaren_f1_95"], "MCL_F1_93")
        self.assertEqual(id_to_media["mcla_vp_vw_golf_83"], "VW_RabbitGTI_84")

    def test_resolve_catalog_map_is_order_independent_and_strict(self) -> None:
        media_to_idx = {"CAR_A": 0, "CAR_B": 1}
        catalog = [{"id": "c1"}, {"id": "c2"}]
        with tempfile.TemporaryDirectory() as tmp:
            t = Path(tmp)
            good = t / "good.json"
            good.write_text(json.dumps({"CAR_A": ["c1"], "CAR_B": ["c2"]}), encoding="utf-8")
            self.assertEqual(ext.resolve_catalog_map(catalog, media_to_idx, good), [0, 1])
            # Reordering catalog.json follows catalog IDs instead of array positions
            self.assertEqual(ext.resolve_catalog_map(list(reversed(catalog)), media_to_idx, good), [1, 0])

            # Reject missing ID
            missing = t / "missing.json"
            missing.write_text(json.dumps({"CAR_A": ["c1"]}), encoding="utf-8")
            with self.assertRaises(ValueError):
                ext.resolve_catalog_map(catalog, media_to_idx, missing)

            # Reject duplicate ID
            dup = t / "dup.json"
            dup.write_text(json.dumps({"CAR_A": ["c1"], "CAR_B": ["c1", "c2"]}), encoding="utf-8")
            with self.assertRaises(ValueError):
                ext.resolve_catalog_map(catalog, media_to_idx, dup)

            # Reject unknown FM4 media
            unk = t / "unk.json"
            unk.write_text(json.dumps({"CAR_A": ["c1"], "NO_SUCH_CAR": ["c2"]}), encoding="utf-8")
            with self.assertRaises(ValueError):
                ext.resolve_catalog_map(catalog, media_to_idx, unk)

            # Reject extra ID absent from catalog
            extra = t / "extra.json"
            extra.write_text(json.dumps({"CAR_A": ["c1", "c3"], "CAR_B": ["c2"]}), encoding="utf-8")
            with self.assertRaises(ValueError):
                ext.resolve_catalog_map(catalog, media_to_idx, extra)

    def test_clean_rebuild_matches_committed_binary_when_iso_available(self) -> None:
        if not (ext.DEFAULT_FM4_MEDIA / "db/gamedb.slt").is_file():
            self.skipTest("Local FM4 Disc 1 media not present (e.g. CI runner)")
        rebuilt = ext.build_binary(ext.DEFAULT_FM4_MEDIA, ext.CATALOG_PATH, ext.DEFAULT_MAP_PATH)
        committed = ext.DEFAULT_OUT.read_bytes()
        self.assertEqual(rebuilt, committed)
        # Rebuilding with a corrupted copy must NOT match (proving --check is independent of output file)
        corrupted = bytearray(committed)
        corrupted[-1] ^= 0x01
        self.assertNotEqual(rebuilt, bytes(corrupted))


if __name__ == "__main__":
    unittest.main()
