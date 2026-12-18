#!/usr/bin/env python3
"""Unit and catalog-level tests for tools/sanitize_car_names.py."""

import json
import sys
import tempfile
import unittest
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent.parent / 'tools'))
import sanitize_car_names as scn


class TestSanitizeCarNames(unittest.TestCase):
    def test_resolves_internal_race_mod_codes(self):
        raw = [
            {'id': 'gt_simulation_c_30n', 'name': 'CAMARO Z28 30th', 'price': 8000, 'power': 1.0, 'top': 1.0, 'grip': 1.0, 'steer': 1.0, 'drive': 'rwd'},
            {'id': 'gt_simulation_c_30r', 'name': '_c-30r', 'price': 8000, 'power': 1.0, 'top': 1.0, 'grip': 1.0, 'steer': 1.0, 'drive': 'rwd'},
        ]
        out = scn.sanitize_catalog(raw)
        self.assertEqual(out[0]['name'], 'Chevrolet Camaro Z28 30th')
        self.assertEqual(out[1]['name'], 'Chevrolet Camaro Z28 30th Race Mod')
        self.assertEqual(out[1]['category'], 'exotic')

    def test_fixes_ocr_typos_and_game_traces(self):
        raw = [
            {'id': 'gt_simulation_mlnon', 'name': 'LANCER Evolutionlll GSR', 'price': 8000, 'power': 1.0, 'top': 1.0, 'grip': 1.0, 'steer': 1.0, 'drive': 'awd'},
            {'id': 'gt4_asl_0001', 'name': 'ARTA GARAeya 03', 'price': 8000, 'power': 1.05, 'top': 1.0, 'grip': 1.0, 'steer': 1.0, 'drive': 'rwd'},
            {'id': 'gt4_nism0007', 'name': "NISMO Fairlady Z S-Tune Concept by GRANTURISMO (Z33) '02", 'price': 8000, 'power': 1.05, 'top': 1.0, 'grip': 1.0, 'steer': 1.0, 'drive': 'rwd'},
            {'id': 'mcla_vp_chv_camaro_06_dub', 'name': 'CAMARO CONCEPT "DUB EDITION"', 'price': 15000, 'power': 1.15, 'top': 1.05, 'grip': 0.98, 'steer': 1.0, 'drive': 'rwd'},
            {'id': 'gt4_daih0008', 'name': "Daihatsu Cuore TR-XX Avanzato R (J) '97", 'price': 5000, 'power': 0.9, 'top': 0.9, 'grip': 1.0, 'steer': 1.0, 'drive': 'fwd'},
        ]
        out = scn.sanitize_catalog(raw)
        self.assertEqual(out[0]['name'], 'Mitsubishi Lancer Evolution III GSR')
        self.assertEqual(out[1]['name'], "ARTA Garaiya '03")
        self.assertEqual(out[2]['name'], "NISMO Fairlady Z S-Tune Concept (Z33) '02")
        self.assertEqual(out[3]['name'], 'Chevrolet Camaro Concept Custom')
        self.assertEqual(out[4]['name'], "Daihatsu Cuore TR-XX Avanzato R '97")
        self.assertEqual(scn.check_catalog(out), [])

    def test_disambiguates_duplicates(self):
        raw = [
            {'id': 'gt_simulation_t_plr', 'name': 'CASTROL SUPRA GT', 'price': 8000, 'power': 1.0, 'top': 1.0, 'grip': 1.0, 'steer': 1.0, 'drive': 'rwd'},
            {'id': 'gt_simulation_tsplr', 'name': 'CASTROL SUPRA GT', 'price': 8000, 'power': 1.0, 'top': 1.0, 'grip': 1.0, 'steer': 1.0, 'drive': 'rwd'},
        ]
        out = scn.sanitize_catalog(raw)
        self.assertEqual(out[0]['name'], 'Toyota Castrol Supra GT')
        self.assertEqual(out[1]['name'], 'Toyota Castrol Supra GT (II)')
        self.assertEqual(scn.check_catalog(out), [])

    def test_strips_source_game_fields_and_keeps_categories(self):
        raw = [
            {'id': 'mcla_vp_duc_999r_06', 'name': '2006 999R', 'tag': 'midnight-club-los-angeles', 'source': 'midnight-club-los-angeles', 'code': 'mcla_vp_duc_999r_06', 'price': 15000, 'power': 1.15, 'top': 1.05, 'grip': 1.0, 'steer': 1.05, 'drive': 'rwd'},
        ]
        out = scn.sanitize_catalog(raw)
        self.assertNotIn('source', out[0])
        self.assertNotIn('tag', out[0])
        self.assertNotIn('code', out[0])
        self.assertEqual(out[0]['name'], "Ducati 999R '06")
        self.assertEqual(out[0]['category'], 'bike')

    def test_word_boundary_categories_and_pontiac_gto_disambiguation(self):
        specs = {s['id']: s for s in scn.load_catalog()}
        self.assertEqual(specs['mc3_vp_gto_68']['name'], "Pontiac GTO '68")
        self.assertEqual(specs['mc3_vp_gto_70']['name'], "Pontiac GTO '70")
        self.assertEqual(specs['gt4_niss0113']['category'], 'exotic')  # Xanavi Hiroto GT-R (JGTC)
        self.assertEqual(specs['gt4_niss0024']['category'], 'exotic')  # Xanavi NISMO GT-R (JGTC)
        self.assertEqual(specs['gt4_citr0003']['category'], 'sport')   # Citroen Xantia
        self.assertEqual(specs['gt4_niss0042']['category'], 'tuner')   # Nissan Exa

    def test_catalog_shares_stat_profiles_and_round_trips(self):
        sport = {'category': 'sport', 'price': 1000, 'power': 1.1, 'top': 1.2, 'grip': 1.3, 'steer': 1.4, 'drive': 'awd'}
        specs = [
            {'id': 'first', 'name': 'First', **sport},
            {'id': 'second', 'name': 'Second', **sport},
            {'id': 'third', 'name': 'Third', **{**sport, 'price': 2000, 'drive': 'fwd'}},
        ]
        with tempfile.TemporaryDirectory() as directory:
            path = Path(directory) / 'cars_catalog.js'
            scn.write_catalog(specs, path)
            text = path.read_text()
            self.assertIn('  [1000, 1.1, 1.2, 1.3, 1.4, "awd"],\n  [2000, 1.1, 1.2, 1.3, 1.4, "fwd"],\n];', text)
            self.assertIn('  ["first", "First", "sport", 0], ["second", "Second", "sport", 0],\n', text)
            self.assertIn('  ["third", "Third", "sport", 1],\n];', text)
            self.assertEqual(scn.load_catalog(path), specs)

    def test_mesh_data_wraps_rows_and_decodes_by_field(self):
        meshes = {
            f'car_{i}': {'factory': 100 + i, 'sx': 1, 'sy': 2, 'sz': 3, 'version': f'v{i}'}
            for i in range(3)
        }
        with tempfile.TemporaryDirectory() as directory:
            path = Path(directory) / 'cars_data.js'
            scn.write_mesh_data(36, meshes, path)
            text = path.read_text()
            self.assertIn('export const CAR_DENSITY = 36;', text)
            self.assertIn('  ["car_0", 100, 1, 2, 3, "v0"], ["car_1", 101, 1, 2, 3, "v1"],\n', text)
            self.assertIn('  ["car_2", 102, 1, 2, 3, "v2"],\n];', text)
            self.assertEqual(
                scn.read_rows(text, 'MESH_ROWS'),
                [[car_id, *(mesh[k] for k in scn.MESH_FIELDS)] for car_id, mesh in meshes.items()],
            )

    def test_committed_catalog_is_clean_and_idempotent(self):
        specs = scn.load_catalog()
        self.assertEqual(len(specs), 1262)
        self.assertEqual(scn.check_catalog(specs), [])
        # Re-running sanitization on already-sanitized catalog is idempotent
        again = scn.sanitize_catalog(specs)
        self.assertEqual(again, specs)
        with tempfile.TemporaryDirectory() as directory:
            regenerated = Path(directory) / 'cars_catalog.js'
            scn.write_catalog(again, regenerated)
            self.assertEqual(regenerated.read_text(), scn.CATALOG_PATH.read_text())


if __name__ == '__main__':
    unittest.main()
