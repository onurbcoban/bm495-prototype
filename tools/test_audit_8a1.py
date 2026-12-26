"""Audit of phase 8a-1: expected values come from faz-08a1-denetim-sartnamesi.md, section 5."""
import contextlib
import io
import json
import sys
import tempfile
import unittest
from pathlib import Path
from unittest import mock

import cv2
import numpy as np

import deney
import grafik
import ozet

HEADER = ("generation,index,fitness,dx,horizontal,t_fallen,t_airborne,t_torso,slip,"
          "foot_0,foot_1,foot_2,foot_3,invalid,early,steps")
OLD_HEADER = "generation,index,fitness,dx,horizontal,t_fallen,t_airborne,invalid,early,steps"
WALKER = dict(generation=0, index=0, fitness=1, dx=2, horizontal=2, t_fallen=0, t_airborne=0, t_torso=0, slip=0.5,
              foot_0=4, foot_1=4, foot_2=0, foot_3=0, invalid=0, early=0, steps=750)
SLIDER = dict(WALKER, slip=3)
STILL = dict(WALKER, dx=0, early=1, steps=250, foot_0=0, foot_1=0)
FALLEN = dict(WALKER, dx=0, t_fallen=13, early=1, steps=250)
IDS = ["k39-base", "k39-torso", "k39-slip", "k39-both"]


def write_run(out, id, seed, generations, stamp="20261226-120000", header=HEADER):
    """generations: one list of rows per generation; generation and index are filled in here."""
    run = Path(out) / f"{id}_s{seed}_{stamp}"
    (run / "best").mkdir(parents=True)
    (run / "config.json").write_text(json.dumps({"id": id, "seed": seed}), encoding="utf-8")
    lines, stats = [header], ["generation,best,mean,worst,std,diversity,invalid,sim_steps,eval_seconds"]
    for g, rows in enumerate(generations):
        for i, row in enumerate(rows):
            lines.append(",".join(str(dict(row, generation=g, index=i)[name]) for name in header.split(",")))
        stats.append(f"{g},{max(r['fitness'] for r in rows)},0,0,0,0.4,0,28500,4.5")
    (run / "individuals.csv").write_text("\n".join(lines) + "\n", encoding="utf-8")
    (run / "generations.csv").write_text("\n".join(stats) + "\n", encoding="utf-8")
    return run


class TempCase(unittest.TestCase):
    def setUp(self):
        temp = tempfile.TemporaryDirectory()
        self.addCleanup(temp.cleanup)
        self.dir = Path(temp.name)

    def row(self, **changes):
        """The row as ozet itself reads it from a file."""
        with tempfile.TemporaryDirectory() as out:
            return ozet.individuals(write_run(out, "x", 1, [[dict(WALKER, **changes)]]))[0]


class Configs(unittest.TestCase):
    def test_twelve_runs_in_order_with_all_four_weights(self):
        weights = {"k39-base": (0, 0), "k39-torso": (0.5, 0), "k39-slip": (0, 0.5), "k39-both": (0.5, 0.5)}
        configs = deney.configs("k39", 255)
        self.assertEqual([(c["id"], c["seed"]) for c in configs], [(id, s) for id in IDS for s in (1, 2, 3)])
        for c in configs:
            torso, slip = weights[c["id"]]
            self.assertEqual(c["fitness"], {"w_fallen": 0.5, "w_airborne": 0.5, "w_torso": torso, "w_slip": slip})

    def test_other_fields_equal_d3_evo(self):
        evo = next(c for c in deney.configs("d3", 77) if c["id"] == "d3-evo")
        self.assertEqual(evo["sim"]["solver_iterations"], 77)
        drop = ("id", "seed", "fitness")
        for c in deney.configs("k39", 77):
            self.assertEqual({k: v for k, v in c.items() if k not in drop},
                             {k: v for k, v in evo.items() if k not in drop})

    def main(self, *args):
        with mock.patch.object(sys, "argv", ["deney.py", *args]), mock.patch.object(deney, "build") as build, \
                mock.patch.object(deney, "run") as run, mock.patch.object(deney, "call"), \
                contextlib.redirect_stderr(io.StringIO()), contextlib.redirect_stdout(io.StringIO()):
            try:
                code = deney.main()
            except SystemExit as error:
                code = error.code
        return code, build, run

    def test_solver_iterations_is_required(self):
        code, build, run = self.main("k39")
        self.assertTrue(code)
        build.assert_not_called()
        run.assert_not_called()

    def test_main_runs_the_twelve_experiments(self):
        code, build, run = self.main("k39", "--solver-iterations", "255")
        self.assertFalse(code)
        build.assert_called_once()
        self.assertEqual(run.call_args.args[0], deney.configs("k39", 255))


class Walks(TempCase):
    def check(self, expected, **changes):
        with self.subTest(**changes):
            self.assertEqual(bool(ozet.walks(self.row(**changes))), expected)

    def test_every_limit(self):
        self.check(True)
        self.check(False, invalid=1)
        self.check(False, early=1)
        self.check(True, dx=1)
        self.check(False, dx=0.9999)
        self.check(False, dx=-2)
        for name in ("t_fallen", "t_torso"):
            self.check(True, **{name: 0.12})
            self.check(True, **{name: 0.12000000000000001})
            self.check(False, **{name: 0.14})
        self.check(True, t_fallen=0.12, t_torso=0.12)      # each on its own, not their sum
        self.check(True, t_airborne=5)
        self.check(False, slip=2)                          # slip must be below dx
        self.check(True, slip=1.9999)

    def test_feet(self):
        for feet, expected in (((4, 4, 0, 0), True), ((0, 4, 0, 4), True), ((0, 0, 9, 4), True),
                               ((4, 3, 3, 3), False), ((40, 0, 0, 0), False), ((3, 3, 3, 3), False)):
            self.check(expected, **{f"foot_{i}": n for i, n in enumerate(feet)})


class Stages(TempCase):
    def check(self, expected, **changes):
        with self.subTest(**changes):
            self.assertEqual(ozet.stage(self.row(**changes)), expected)

    def test_order_and_limits(self):
        self.check("yürüyen")
        self.check("devrik", invalid=1)
        self.check("devrik", t_fallen=6.52)
        self.check("kayan", t_fallen=6.5)
        self.check("duran", t_fallen=6.5, dx=0.5)
        self.check("kayan", slip=2)
        self.check("kayan", dx=1, slip=1)
        self.check("kayan", early=1)
        self.check("duran", dx=0.99)
        self.check("duran", dx=-5)


class K39(TempCase):
    def table(self, best, last=None):
        """best: {id: [row of the best individual of the last generation per seed]}; others are fallen."""
        for id in IDS:
            for seed in (1, 2, 3):
                first = [dict(WALKER, fitness=50)] + [dict(FALLEN, fitness=-6)] * 99
                final = [dict(FALLEN, fitness=-6)] * 99
                final.insert(40, dict(best[id][seed - 1], fitness=5))
                write_run(self.dir, id, seed, [first] * 9 + [last or final])
        return ozet.k39(self.dir)

    def choice(self, text):
        # The specification leaves the wording open: the sentence that names the choice ends the text.
        line = text.strip().splitlines()[-1]
        last = line.rstrip(".").split()[-1]
        return [id for id in IDS if last in (id, ozet.K39_LABELS[id])] or (["yok"] if " yok" in line else [line])

    def test_chooses_the_first_passing_score_in_order(self):
        good, bad = [WALKER] * 3, [WALKER, SLIDER, WALKER]
        text = self.table({"k39-base": bad, "k39-torso": bad, "k39-slip": good, "k39-both": good})
        self.assertEqual(self.choice(text), ["k39-slip"], text)

    def test_base_wins_when_everything_passes(self):
        text = self.table({id: [WALKER] * 3 for id in IDS})
        self.assertEqual(self.choice(text), ["k39-base"], text)

    def test_none_passes(self):
        # The first nine generations are led by walkers: only the last one may count.
        text = self.table({id: [WALKER, WALKER, SLIDER] for id in IDS})
        self.assertEqual(self.choice(text), ["yok"], text)

    def test_ties_go_to_the_smaller_index(self):
        for first, second, expected in ((WALKER, SLIDER, "k39-base"), (SLIDER, WALKER, "yok")):
            with self.subTest(expected), tempfile.TemporaryDirectory() as out:
                self.dir = Path(out)
                last = [dict(FALLEN, fitness=-6)] * 100
                last[10], last[11] = dict(first, fitness=5), dict(second, fitness=5)
                text = self.table({id: [WALKER] * 3 for id in IDS}, last)
                self.assertEqual(self.choice(text), [expected], text)

    def test_counts_the_stages_of_the_last_generation(self):
        last = ([dict(WALKER, fitness=5)] * 13 + [dict(SLIDER, fitness=4)] * 17 + [dict(STILL, fitness=0)] * 29
                + [dict(FALLEN, fitness=-6)] * 41)
        text = self.table({id: [WALKER] * 3 for id in IDS}, last)
        lines = [line for line in text.splitlines() if all(n in line for n in ("13", "17", "29", "41"))]
        self.assertGreaterEqual(len(lines), 12, text)


class OldRuns(TempCase):
    def test_summaries_read_runs_without_the_new_columns(self):
        for i, c in enumerate(deney.configs("d1") + deney.configs("d2", 255) + deney.configs("d3", 255)):
            write_run(self.dir, c["id"], c["seed"],
                      [[dict(WALKER, fitness=n) for n in range(c["population_size"])]] * c["generations"],
                      f"20261225-{i:06d}", OLD_HEADER)
        for summary in (ozet.d1, ozet.d2, ozet.d3):
            with self.subTest(summary.__name__):
                self.assertIn("|", summary(self.dir))


class Asama(TempCase):
    def setUp(self):
        super().setUp()
        patch = mock.patch.multiple(grafik, CHARTS=self.dir / "charts", ROOT=self.dir)
        patch.start()
        self.addCleanup(patch.stop)
        (self.dir / "charts").mkdir()

    def draw(self, *runs):
        with mock.patch.object(sys, "argv", ["grafik.py", "asama", *map(str, runs)]), \
                contextlib.redirect_stdout(io.StringIO()):
            grafik.main()

    def test_area_of_each_stage_follows_its_count(self):
        rows = [WALKER] * 10 + [SLIDER] * 20 + [STILL] * 30 + [FALLEN] * 40
        self.draw(*(write_run(self.dir, "k39-base", seed, [rows] * 10) for seed in (1, 2, 3)))
        picture = cv2.imread(str(self.dir / "charts" / "k39-base-asama.png"))
        area = {}
        for name, color in grafik.STAGES.items():
            bgr = [int(color[i:i + 2], 16) for i in (5, 3, 1)]
            area[name] = int((np.abs(picture.astype(int) - bgr).max(axis=2) <= 3).sum())
        whole = sum(area.values())
        for name, share in (("yürüyen", 0.1), ("kayan", 0.2), ("duran", 0.3), ("devrik", 0.4)):
            self.assertAlmostEqual(area[name] / whole, share, delta=0.03, msg=str(area))

    def test_rejects_mixed_ids_and_repeated_seeds(self):
        rows = [[WALKER, FALLEN]] * 2
        a = write_run(self.dir, "k39-base", 1, rows)
        other = write_run(self.dir, "k39-slip", 2, rows)
        again = write_run(self.dir, "k39-base", 1, rows, "20261226-130000")
        for pair in ((a, other), (a, again)):
            with self.subTest(pair=pair[1].name), self.assertRaises(ValueError):
                grafik.asama(list(pair))


class Kareler(TempCase):
    def video(self, name, frames, rate):
        path = self.dir / name
        writer = cv2.VideoWriter(str(path), cv2.VideoWriter_fourcc(*"mp4v"), rate, (640, 360))
        self.assertTrue(writer.isOpened())
        for index in range(frames):
            picture = np.zeros((360, 640, 3), np.uint8)
            for bit in range(10):       # ten vertical bars hold the frame number in binary
                if index >> bit & 1:
                    picture[:, bit * 64:(bit + 1) * 64] = 255
            writer.write(picture)
        writer.release()
        return path

    @staticmethod
    def number(frame):
        height, width = frame.shape[:2]
        return sum((int(frame[height // 2, int((bit + 0.5) * width / 10)].mean()) > 127) << bit for bit in range(10))

    def test_frames_are_taken_at_the_exact_seconds(self):
        for rate in (50, 25):
            with self.subTest(rate=rate):
                frames = list(grafik.frames_of(self.video(f"v{rate}.mp4", 15 * rate, rate)))
                self.assertEqual(len(frames), 6)
                for second, frame in zip((1, 3, 5, 8, 11, 14), frames):
                    # The frame that shows second s is s * rate, or the one before it when frame 0 is step 1.
                    self.assertAlmostEqual(self.number(np.asarray(frame)), second * rate, delta=1)

    def test_short_video_leaves_the_other_columns_empty(self):
        frames = list(grafik.frames_of(self.video("short.mp4", 200, 50)))      # 4 s
        self.assertEqual([frame is not None for frame in frames + [None] * (6 - len(frames))],
                         [True, True, False, False, False, False])

    def test_writes_one_picture(self):
        charts = self.dir / "charts"
        charts.mkdir()
        long, short = self.video("a.mp4", 750, 50), self.video("b.mp4", 200, 50)
        with mock.patch.multiple(grafik, CHARTS=charts, ROOT=self.dir), contextlib.redirect_stdout(io.StringIO()), \
                mock.patch.object(sys, "argv", ["grafik.py", "kareler", str(long), str(short), "--ad", "deneme"]):
            grafik.main()
        self.assertEqual([p.name for p in charts.iterdir()], ["deneme.png"])
        self.assertIsNotNone(cv2.imread(str(charts / "deneme.png")))

    def test_unreadable_video_is_an_error(self):
        broken = self.dir / "broken.mp4"
        broken.write_bytes(b"not a video")
        for path in (broken, self.dir / "missing.mp4"):
            with self.subTest(path.name), self.assertRaises(Exception):
                grafik.kareler([path])


if __name__ == "__main__":
    unittest.main()
