"""The parts of tools/playtest.py that must hold for every run: storage stays bounded, telemetry survives, and the numbers mean what they say."""
import contextlib
import io
import sqlite3
import sys
import tempfile
import unittest
from pathlib import Path
from unittest import mock

sys.path.insert(0, str(Path(__file__).resolve().parent.parent / 'tools'))
import playtest


class Storage(unittest.TestCase):
    def setUp(self):
        folder = tempfile.TemporaryDirectory()
        self.addCleanup(folder.cleanup)
        self.home = Path(folder.name)
        patch = mock.patch.object(playtest, 'HOME', self.home)
        patch.start()
        self.addCleanup(patch.stop)
        quiet = contextlib.redirect_stdout(io.StringIO())
        quiet.__enter__()
        self.addCleanup(quiet.__exit__, None, None, None)
        self.db = playtest.open_db()
        self.addCleanup(self.db.close)

    def add_run(self, rows=10, columns=('t', 'speed_mps')):
        run = self.db.execute("INSERT INTO runs(started) VALUES('now')").lastrowid
        car = self.db.execute("INSERT INTO cars(run, car, game, name, spec) VALUES(?, 'c', 'g', 'n', '{}')", (run,)).lastrowid
        playtest.store_samples(self.db, car, list(columns), [('street', [i / 60, *[1.23] * (len(columns) - 1)]) for i in range(rows)])
        self.db.execute("INSERT INTO metrics VALUES(?, 'm', 1)", (car,))
        self.db.commit()
        return run

    def test_done_leaves_only_the_database(self):
        self.add_run()
        for name in ('media/car/street.mp4', 'media/car/walkaround.jpg', 'work/car/telemetry.csv'):
            (self.home / name).parent.mkdir(parents=True, exist_ok=True)
            (self.home / name).write_bytes(b'x')
        playtest.purge()
        self.assertEqual([p.name for p in self.home.iterdir()], ['playtest.sqlite'])
        self.assertEqual(self.db.execute('SELECT COUNT(*) FROM telemetry').fetchone()[0], 10)

    def test_telemetry_reads_back_in_real_units_and_may_grow_columns(self):
        self.add_run()
        self.add_run(columns=('t', 'speed_mps', 'hits'))
        self.assertEqual(self.db.execute('SELECT speed_mps FROM telemetry LIMIT 1').fetchone()[0], 1.23)
        self.assertEqual(self.db.execute('SELECT hits FROM telemetry WHERE run = 1 LIMIT 1').fetchone()[0], None)

    def test_an_oversized_database_drops_old_samples_but_not_old_results(self):
        for _ in range(3):
            self.add_run(rows=5000)
        playtest.trim(self.db, limit=1)
        self.assertEqual(self.db.execute('SELECT DISTINCT run FROM telemetry').fetchall(), [(3,)])
        self.assertEqual(self.db.execute('SELECT COUNT(*) FROM metrics').fetchone()[0], 3)

    def test_work_stops_when_the_folder_is_full(self):
        (self.home / 'work').mkdir()
        script = f"import pathlib, time; pathlib.Path({str(self.home / 'big')!r}).write_bytes(bytes(100000)); time.sleep(30)"
        with mock.patch.object(playtest, 'LIMIT', 50_000), self.assertRaises(SystemExit):
            playtest.work_through(1, {'car': [sys.executable, '-c', script]})


class Numbers(unittest.TestCase):
    def test_reversals_ignore_small_wobbles(self):
        self.assertEqual(playtest.reversals([0, 5, 0, 5, 0], 3), 3)
        self.assertEqual(playtest.reversals([0, 1, 0, 1, 5, 9], 3), 0)

    def test_a_car_on_another_cars_physics_is_noticed(self):
        for name, media, same in (("Chevrolet Camaro SS '69", 'CHE_CamaroSS_69', True), ('Mazda RX-7 A-Spec LM', 'MAZ_RX7_97', True),
                                  ("BMW 120i '04", 'BMW_Z4GT3_10', False), ("Ford GT '04", 'AUD_S4_04', False), ('Ford GT', 'FOR_GT_05', True)):
            self.assertEqual(playtest.same_car(name, media), same, name)

    def test_five_curated_cars_come_from_every_game(self):
        cars = playtest.pick(sqlite3.connect(':memory:'), 'curated', 5)
        games = [playtest.game_of(c) for c in cars]
        self.assertEqual({g: games.count(g) for g in games}, dict.fromkeys(games, 5))
        self.assertEqual(len(set(games)), 5)


if __name__ == '__main__':
    unittest.main()
