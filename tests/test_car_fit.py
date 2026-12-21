#!/usr/bin/env python3
"""Checks that the cosmetic-part fit covers every car and stays inside the bodies it was measured from."""

import sys
import unittest
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent.parent / 'tools'))
import car_fit


class TestCarFit(unittest.TestCase):
    def test_committed_fit_is_healthy(self):
        import json
        fit = json.loads(car_fit.FIT.read_text(encoding='utf-8'))
        self.assertEqual(car_fit.problems(fit), [])

    def test_bikes_take_no_parts_and_cars_take_all_five(self):
        import json
        fit = json.loads(car_fit.FIT.read_text(encoding='utf-8'))
        cars = {c['id']: c for c in json.loads(car_fit.CATALOG.read_text(encoding='utf-8'))['cars']}
        all_five = {'front', 'skirts', 'rear', 'hood', 'spoiler'}
        for cid, f in fit.items():
            if f['slots']:
                self.assertEqual(set(f['slots']), all_five, cid)
            else:
                self.assertEqual(f['body'], 'bike', cid)
                if cars[cid]['category'] != 'bike':
                    self.assertFalse(f['wheels'], cid)
                    self.assertLessEqual(f['x1'] - f['x0'] + 1, 105, cid)

    def test_factory_wing_is_not_a_bumper(self):
        import json
        fit = json.loads(car_fit.FIT.read_text(encoding='utf-8'))
        for cid in ('gt4_opel0002', 'gt4_vxhl0001', 'gt4_lnca0003'):
            car = fit[cid]
            self.assertLess(car['tz'], .4 * car['h'], cid)
            self.assertGreater(car['rg'][0], 0, cid)

    def test_fit_is_reproducible_from_the_meshes(self):
        import json
        stored = json.loads(car_fit.FIT.read_text(encoding='utf-8'))
        cars = {c['id']: c for c in json.loads(car_fit.CATALOG.read_text(encoding='utf-8'))['cars']}
        for cid in ('cobra', 'ford_gt', 'f150', 'mcla_vp_vw_golf_83', 'gt4_opel0002'):
            self.assertEqual(car_fit.fit_file(cars[cid]), stored[cid])


if __name__ == '__main__':
    unittest.main()
