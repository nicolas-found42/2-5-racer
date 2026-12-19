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
        for cid, f in fit.items():
            if cars[cid]['category'] == 'bike':
                self.assertEqual(f['slots'], [], cid)
            else:
                self.assertTrue({'front', 'rear', 'hood', 'spoiler'} <= set(f['slots']), cid)

    def test_fit_is_reproducible_from_the_meshes(self):
        import json
        stored = json.loads(car_fit.FIT.read_text(encoding='utf-8'))
        cars = {c['id']: c for c in json.loads(car_fit.CATALOG.read_text(encoding='utf-8'))['cars']}
        for cid in ('cobra', 'ford_gt', 'f150'):
            cells = car_fit.read_cells(car_fit.ROOT / 'data/cars' / f'{cid}.bin')
            self.assertEqual(car_fit.fit_car(cells, cars[cid]['category']), stored[cid])


if __name__ == '__main__':
    unittest.main()
