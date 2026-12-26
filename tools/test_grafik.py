import json
import tempfile
import unittest
import contextlib
from pathlib import Path

import cv2
import numpy as np

import grafik
from deney import PLACEMENTS, SEEDS


class ChartTest(unittest.TestCase):
    def setUp(self):
        directory = tempfile.TemporaryDirectory()
        self.addCleanup(directory.cleanup)
        self.out = Path(directory.name)

    def write(self, id, seed, lines, header="generation,eval_seconds"):
        run = self.out / f"{id}_s{seed}_20260101-000000"
        run.mkdir()
        (run / "config.json").write_text(json.dumps({"id": id, "seed": seed}), encoding="utf-8")
        (run / "generations.csv").write_text("\n".join([header, *lines, ""]), encoding="utf-8")
        return run

    def evolution(self, id, seed, best, mean):
        return self.write(id, seed, [f"{g},{b},{m}" for g, (b, m) in enumerate(zip(best, mean))],
                          "generation,best,mean")

    def test_d2_lines_are_medians_and_bars_reach_min_and_max(self):
        sizes = (1, 10, 25, 50, 100)
        # Per placement: seeds take base+2, base+9, base+1 seconds, so median base+2, range base+1..base+9.
        for base, placement in zip((0, 10, 20), PLACEMENTS):
            for k in sizes:
                for seed, extra in zip(SEEDS, (2, 9, 1)):
                    # Two generations: a run's time is their sum.
                    self.write(f"d2-{placement}-k{k}", seed, [f"0,{base + extra}", f"1,{k}"])
        containers = grafik.d2(self.out).axes[0].containers
        self.assertEqual(len(containers), 3)
        for base, container in zip((0, 10, 20), containers):
            line, _, (bars,) = container.lines
            self.assertEqual(list(line.get_xdata()), list(sizes))
            self.assertEqual(list(line.get_ydata()), [base + 2 + k for k in sizes])
            self.assertEqual([[y for _, y in segment] for segment in bars.get_segments()],
                             [[base + 1 + k, base + 9 + k] for k in sizes])

    def test_evrim_panels_hold_best_and_mean(self):
        runs = [self.evolution("a", 2, (3, 4), (1, 2)), self.evolution("a", 1, (5, 6.5), (-1, 0))]
        best, mean = grafik.evrim(runs).axes
        # Seed order, whatever the order of the arguments.
        self.assertEqual([list(line.get_ydata()) for line in best.get_lines()], [[5, 6.5], [3, 4]])
        self.assertEqual([list(line.get_ydata()) for line in mean.get_lines()], [[-1, 0], [1, 2]])
        self.assertEqual([list(line.get_xdata()) for line in best.get_lines()], [[0, 1], [0, 1]])

    def test_evrim_colour_follows_the_seed(self):
        line = grafik.evrim([self.evolution("a", 2, (1,), (0,))]).axes[0].get_lines()[0]
        self.assertEqual(line.get_color(), grafik.COLORS[1])

    def test_evrim_rejects_different_ids(self):
        with self.assertRaises(ValueError):
            grafik.evrim([self.evolution("a", 1, (1,), (0,)), self.evolution("b", 2, (1,), (0,))])

    def test_evrim_rejects_a_repeated_seed(self):
        run = self.evolution("a", 1, (1,), (0,))
        with self.assertRaises(ValueError):
            grafik.evrim([run, run])

    def population(self, seed, generations):
        """One run whose generations hold the given numbers of walking, sliding, standing and fallen."""
        # dx, t_fallen, slip and foot steps that ozet.stage puts into each stage.
        kinds = ((2, 0, 0, 5), (2, 0, 3, 5), (0, 0, 0, 0), (0, 8, 0, 0))
        lines = [f"{g},0,0,{dx},{fallen},0,{slip},{feet},{feet},{feet},{feet}"
                 for g, counts in enumerate(generations)
                 for count, (dx, fallen, slip, feet) in zip(counts, kinds)
                 for _ in range(count)]
        run = self.write("a", seed, [])
        header = "generation,invalid,early,dx,t_fallen,t_torso,slip,foot_0,foot_1,foot_2,foot_3"
        (run / "individuals.csv").write_text("\n".join([header, *lines, ""]), encoding="utf-8")
        return run

    def heights(self, axes):
        """Height of every area at each of its x values, bottom area first."""
        found = []
        for area in axes.collections:
            points = area.get_paths()[0].vertices
            found.append([float(np.ptp(points[points[:, 0] == x, 1])) for x in np.unique(points[:, 0])])
        return found

    def test_asama_areas_hold_the_counts_of_each_stage(self):
        runs = [self.population(2, [(0, 1, 2, 7), (3, 3, 3, 1)]), self.population(1, [(1, 2, 3, 4), (4, 3, 2, 1)])]
        fig = grafik.asama(runs)
        first, second = fig.axes
        self.assertEqual([first.get_title(), second.get_title()], ["Tohum 1", "Tohum 2"])
        self.assertEqual(self.heights(first), [[1, 4], [2, 3], [3, 2], [4, 1]])
        self.assertEqual(self.heights(second), [[0, 3], [1, 3], [2, 3], [7, 1]])
        self.assertEqual(first.get_ylim(), (0, 10))
        self.assertEqual(second.get_ylim(), (0, 10))
        self.assertEqual([text.get_text() for text in fig.legends[0].get_texts()],
                         ["Yürüyen", "Kayan", "Duran", "Devrik"])

    def test_asama_single_generation_has_width(self):
        axes = grafik.asama([self.population(1, [(1, 2, 3, 4)])]).axes[0]
        self.assertEqual(self.heights(axes), [[1, 1], [2, 2], [3, 3], [4, 4]])
        self.assertEqual([x for x in axes.get_xticks() if -0.4 <= x <= 0.4], [0])

    def test_asama_rejects_a_repeated_seed(self):
        run = self.population(1, [(1, 0, 0, 0)])
        with self.assertRaises(ValueError):
            grafik.asama([run, run])

    def video(self, name, frames, fps=5):
        """A video whose frame n has the grey level 3 n."""
        # cv2 cannot open a path with non-ASCII letters, so write under an ASCII name and rename.
        with contextlib.chdir(self.out):
            writer = cv2.VideoWriter("new.avi", cv2.VideoWriter_fourcc(*"MJPG"), fps, (64, 36))
            for n in range(frames):
                writer.write(np.full((36, 64, 3), 3 * n, np.uint8))
            writer.release()
        return (self.out / "new.avi").replace(self.out / name)

    def test_kareler_takes_the_frame_of_each_second(self):
        fig = grafik.kareler([self.video("yürüme.avi", 71), self.video("kayma.avi", 71)])
        self.assertEqual(len(fig.axes), 12)
        self.assertEqual([a.get_title() for a in fig.axes[:6]], ["1 s", "3 s", "5 s", "8 s", "11 s", "14 s"])
        self.assertEqual([a.get_ylabel() for a in fig.axes[::6]], ["yürüme", "kayma"])
        for axes, second in zip(fig.axes, (1, 3, 5, 8, 11, 14) * 2):
            self.assertAlmostEqual(float(axes.images[0].get_array().mean()), 3 * (second * 5 - 1), delta=1)
            self.assertEqual(list(axes.get_xticks()) + list(axes.get_yticks()), [])

    def test_kareler_height_follows_the_rows(self):
        video = self.video("a.avi", 71)
        self.assertGreater(grafik.kareler([video] * 3).get_figheight(), grafik.kareler([video]).get_figheight())

    def test_kareler_leaves_the_seconds_after_the_end_empty(self):
        # 25 frames at 5 fps: the last one shows second 5, where an individual is stopped early.
        fig = grafik.kareler([self.video("kısa.avi", 25)])
        self.assertEqual([len(axes.images) for axes in fig.axes], [1, 1, 1, 0, 0, 0])

    def test_kareler_names_a_missing_or_broken_video(self):
        broken = self.out / "bozuk.mp4"
        broken.write_bytes(b"not a video")
        for video in (self.out / "yok.mp4", broken):
            with self.assertRaisesRegex(RuntimeError, video.name):
                grafik.kareler([video])


if __name__ == "__main__":
    unittest.main()
