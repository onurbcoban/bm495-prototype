"""Audit tests of phase 7 (replay video and charts), written from the audit specification."""

import json
import re
import shutil
import subprocess
import sys
import tempfile
import unittest
from pathlib import Path

import cv2
import numpy as np
from matplotlib.backends.backend_agg import FigureCanvasAgg
from matplotlib.colors import to_hex

ROOT = Path(__file__).resolve().parent.parent
sys.path.insert(0, str(ROOT / "tools"))

import grafik
import video

PLAYER = ROOT / "Builds" / "CreatureEvo.exe"
GROUP_SIZES = [1, 10, 25, 50, 100]
PLACEMENTS = {
    "lanes0": {"placement": "lanes", "lane_spacing": 0},
    "lanes20": {"placement": "lanes", "lane_spacing": 20},
    "scenes": {"placement": "scenes"},
}
HEADER = "generation,best,mean,worst,std,diversity,invalid,sim_steps,eval_seconds"


class TempDirTest(unittest.TestCase):
    def setUp(self):
        self.root = Path(tempfile.mkdtemp(prefix="audit7-"))
        self.addCleanup(shutil.rmtree, self.root, True)


# --- video.encode ---------------------------------------------------------------------------------


def write_frame(path, level, size=(1280, 720)):
    cv2.imwrite(str(path), np.full((size[1], size[0], 3), level, np.uint8))


def read_video(path):
    capture = cv2.VideoCapture(str(path))
    try:
        fourcc = int(capture.get(cv2.CAP_PROP_FOURCC)).to_bytes(4, "little").decode("ascii")
        rate = capture.get(cv2.CAP_PROP_FPS)
        frames = []
        while True:
            ok, frame = capture.read()
            if not ok:
                return fourcc, rate, frames
            frames.append(frame)
    finally:
        capture.release()


class EncodeTest(TempDirTest):
    def setUp(self):
        super().setUp()
        self.frames = self.root / "frames"
        self.frames.mkdir()
        self.target = self.root / "out.mp4"

    def test_frames_become_an_h264_video_in_name_order(self):
        # Written in reverse, so the order of creation and the order of names differ.
        levels = [20, 220, 60, 180, 100, 140, 30, 200, 80, 160, 40, 120]
        for i in reversed(range(len(levels))):
            write_frame(self.frames / f"frame_{i:04d}.png", levels[i])

        video.encode(self.frames, self.target)

        fourcc, rate, frames = read_video(self.target)
        self.assertIn(fourcc.lower(), ("h264", "avc1"))
        self.assertAlmostEqual(25.0, rate, places=3)
        self.assertEqual(len(levels), len(frames))
        for level, frame in zip(levels, frames):
            self.assertEqual((720, 1280, 3), frame.shape)
            self.assertAlmostEqual(level, float(frame.mean()), delta=8)

    def test_only_png_files_are_used(self):
        for i in range(5):
            write_frame(self.frames / f"frame_{i:04d}.png", 100)
        (self.frames / "notes.txt").write_text("not a picture")

        video.encode(self.frames, self.target)

        self.assertEqual(5, len(read_video(self.target)[2]))

    def test_an_empty_directory_is_a_value_error(self):
        with self.assertRaises(ValueError):
            video.encode(self.frames, self.target)
        self.assertFalse(self.target.exists())

    def test_a_directory_without_png_files_is_a_value_error(self):
        (self.frames / "notes.txt").write_text("not a picture")
        with self.assertRaises(ValueError):
            video.encode(self.frames, self.target)

    def test_a_writer_that_cannot_open_is_a_runtime_error(self):
        # No H.264 encoder takes a picture of 2 x 2 pixels.
        write_frame(self.frames / "frame_0000.png", 100, (2, 2))
        with self.assertRaises(RuntimeError):
            video.encode(self.frames, self.target)

    def test_paths_with_turkish_letters_work(self):
        # A user name such as "\u015eule" puts them into the temporary directory and the repository path.
        folder = self.root / "\u015eule \u0131\u011f"
        folder.mkdir()
        for i in range(5):
            write_frame(self.frames / f"frame_{i:04d}.png", 100)

        with self.subTest("target"):
            target = folder / "out.mp4"
            video.encode(self.frames, target)
            self.assertTrue(target.exists(), "encode reported success but the file is not there")

        with self.subTest("frames"):
            shutil.copytree(self.frames, folder / "frames")
            video.encode(folder / "frames", self.target)
            self.assertEqual(5, len(read_video(self.target)[2]))

    def test_a_dropped_frame_is_a_runtime_error(self):
        # OpenCV silently drops a frame of another size, so the file has 5 frames for 6 pictures.
        for i in range(6):
            write_frame(self.frames / f"frame_{i:04d}.png", 100, (640, 360) if i == 3 else (1280, 720))
        with self.assertRaises(RuntimeError):
            video.encode(self.frames, self.target)


# --- video.render ---------------------------------------------------------------------------------


@unittest.skipUnless(PLAYER.exists(), "needs the built player")
class RenderTest(TempDirTest):
    CONFIG = {
        "id": "audit7", "seed": 4, "generations": 1, "population_size": 4,
        "early_stop": {"enabled": False}, "fitness": {"duration": 0.4, "warmup": 0.1},
    }

    def setUp(self):
        super().setUp()
        config = self.root / "config.json"
        config.write_text(json.dumps(self.CONFIG))
        subprocess.run([str(PLAYER), "-batchmode", "-nographics", "-logFile", str(self.root / "make.log"),
                        "-config", str(config), "-out", str(self.root)], check=True, timeout=120)
        self.run_dir = next(p for p in self.root.iterdir() if p.is_dir())
        self.genome = self.run_dir / "best" / "gen_0000.json"
        self.video = ROOT / "experiments" / "videos" / f"{self.run_dir.name}_gen_0000.mp4"
        self.addCleanup(self.video.unlink, True)

    def test_render_writes_the_video_and_overwrites_an_old_one(self):
        self.video.parent.mkdir(parents=True, exist_ok=True)
        self.video.write_bytes(b"old")

        result = video.render(self.genome)

        self.assertEqual(self.video.resolve(), Path(result).resolve())
        # 0.4 s = 20 steps, a picture at every 2nd.
        self.assertEqual(10, len(read_video(self.video)[2]))

    def test_a_replay_that_fails_its_check_gives_no_video(self):
        text = self.genome.read_text()
        self.genome.write_text(re.sub(r'"fitness":\s*[^,]+,', '"fitness": 99.5,', text, count=1))

        # The specification does not name the error; the tools end with SystemExit when the player fails.
        with self.assertRaises((Exception, SystemExit)):
            video.render(self.genome)
        self.assertFalse(self.video.exists())

    def test_command_line_takes_several_genomes_and_relative_paths(self):
        second = self.genome.with_name("gen_0001.json")
        shutil.copy(self.genome, second)
        other = self.video.with_name(f"{self.run_dir.name}_gen_0001.mp4")
        self.addCleanup(other.unlink, True)

        subprocess.run([sys.executable, str(ROOT / "tools" / "video.py"),
                        str(self.genome.relative_to(self.root)), str(second.relative_to(self.root))],
                       cwd=self.root, check=True, timeout=300, capture_output=True)

        self.assertTrue(self.video.exists())
        self.assertTrue(other.exists())


# --- charts: shared helpers -----------------------------------------------------------------------


def make_run(out, name, config, rows):
    run = out / name
    run.mkdir(parents=True)
    (run / "config.json").write_text(json.dumps(config))
    lines = [f"{g},{best!r},{mean!r},-9.5,1.5,0.4,0,75000,{seconds!r}"
             for g, (best, mean, seconds) in enumerate(rows)]
    (run / "generations.csv").write_text("\n".join([HEADER, *lines]) + "\n")
    return run


def drawn(figure):
    FigureCanvasAgg(figure).draw()
    return figure


def y_values(line):
    return [float(y) for y in line.get_ydata()]


def legend_texts(figure):
    legends = [axes.get_legend() for axes in figure.axes] + figure.legends
    return [t.get_text() for legend in legends if legend for t in legend.get_texts()]


def tick_labels(axis):
    low, high = sorted(axis.get_view_interval())
    return [t.label1.get_text() for t in axis.get_major_ticks()
            if low - 1e-9 <= t.get_loc() <= high + 1e-9 and t.label1.get_visible() and t.label1.get_text()]


def overlapping(figure, texts):
    renderer = figure.canvas.get_renderer()
    boxes = [(t.get_text(), t.get_window_extent(renderer)) for t in texts]
    return [(a, b) for i, (a, box) in enumerate(boxes) for b, other in boxes[i + 1:] if box.overlaps(other)]


# --- grafik.d2 ------------------------------------------------------------------------------------


class D2Test(TempDirTest):
    BASE = {"lanes0": 10.0, "lanes20": 14.0, "scenes": 33.0}

    def make(self, base=None, factor=1.0):
        """Three seeds with sums base + K / 100 + (-1, 0, 4) in the order 2, 0, 1; median = base + K / 100."""
        base = base or self.BASE
        for name, sim in PLACEMENTS.items():
            for k in GROUP_SIZES:
                for seed, offset in ((1, 4.0), (2, -1.0), (3, 0.0)):
                    total = (base[name] + k / 100 + offset) * factor
                    config = {"id": f"d2-{name}-k{k}", "seed": seed, "generations": 2, "population_size": 100,
                              "sim": dict(sim, group_size=k, solver_iterations=255)}
                    # Two generations: only their sum is the time of the run.
                    make_run(self.root, f"d2-{name}-k{k}_s{seed}_20260101-00{seed:02d}{k % 60:02d}", config,
                             [(1.0, 0.0, total * 0.75), (1.0, 0.0, total * 0.25)])
        return self.root

    def data_lines(self, axes):
        return [line for line in axes.get_lines()
                if len(line.get_xdata()) == 5 and np.allclose(sorted(line.get_xdata()), GROUP_SIZES)
                and line.get_linestyle() not in ("None", "")]

    def test_one_line_per_placement_with_the_median(self):
        axes = drawn(grafik.d2(self.make())).axes[0]
        lines = {round(y_values(line)[0], 2): y_values(line) for line in self.data_lines(axes)}
        self.assertEqual({10.01, 14.01, 33.01}, set(lines))
        for base in (10.0, 14.0, 33.0):
            np.testing.assert_allclose(lines[base + 0.01], [base + k / 100 for k in GROUP_SIZES])

    def test_bars_reach_from_the_minimum_to_the_maximum(self):
        axes = drawn(grafik.d2(self.make())).axes[0]
        bars = set()
        for collection in axes.collections:
            for path in collection.get_paths():
                points = path.vertices
                if len(points) == 2 and points[0][0] == points[1][0]:
                    bars.add((round(points[0][0], 6), *np.round(sorted(points[:, 1]), 6)))
        expected = {(k, round(base + k / 100 - 1, 6), round(base + k / 100 + 4, 6))
                    for base in self.BASE.values() for k in GROUP_SIZES}
        self.assertEqual(expected, bars)

    def test_axes_are_linear_and_y_starts_at_zero(self):
        axes = drawn(grafik.d2(self.make())).axes[0]
        self.assertEqual("linear", axes.get_xscale())
        self.assertEqual("linear", axes.get_yscale())
        self.assertEqual(0.0, axes.get_ylim()[0])
        self.assertEqual([str(k) for k in GROUP_SIZES], tick_labels(axes.xaxis))

    def test_the_limit_is_a_dashed_line_at_sixty_seconds_in_view(self):
        figure = drawn(grafik.d2(self.make()))
        axes = figure.axes[0]
        limits = [line for line in axes.get_lines() if len(set(line.get_ydata())) == 1 and line.get_ydata()[0] == 60]
        self.assertEqual(1, len(limits))
        self.assertIn(limits[0].get_linestyle(), ("--", "dashed"))
        self.assertGreater(axes.get_ylim()[1], 60)
        texts = [t.get_text() for t in axes.texts] + legend_texts(figure)
        self.assertTrue(any("NFR-08" in t for t in texts), texts)

    def test_every_value_stays_in_view_above_the_limit(self):
        axes = drawn(grafik.d2(self.make(factor=3.0))).axes[0]
        self.assertGreaterEqual(axes.get_ylim()[1], (33 + 1 + 4) * 3)

    def end_labels(self, figure):
        return [t for t in figure.axes[0].texts if re.search(r"\d", t.get_text()) and "NFR" not in t.get_text()]

    def test_end_labels_name_the_line_and_its_last_value(self):
        figure = drawn(grafik.d2(self.make()))
        labels = [t.get_text() for t in self.end_labels(figure)]
        self.assertEqual(3, len(labels), labels)
        for value in ("11,0", "15,0", "34,0"):
            self.assertTrue(any(value in label for label in labels), (value, labels))
        self.assertEqual(3, len([t for t in legend_texts(figure) if "NFR" not in t]))

    def test_end_labels_do_not_overlap_when_the_lines_end_together(self):
        for name, base in (("equal", (30.0, 30.0, 30.0)), ("near", (30.0, 30.4, 30.9)),
                           ("low", (0.2, 0.4, 0.6)), ("at the limit", (59.0, 59.0, 59.5))):
            with self.subTest(name):
                shutil.rmtree(self.root)
                base = dict(zip(PLACEMENTS, base))
                if name == "low":
                    # Offsets of -1 would make negative times.
                    base = {k: v + 1 for k, v in base.items()}
                figure = drawn(grafik.d2(self.make(base)))
                texts = [t for t in figure.axes[0].texts if t.get_text()]
                self.assertEqual([], overlapping(figure, texts))
                width, height = figure.canvas.get_width_height()
                for text in texts:
                    box = text.get_window_extent(figure.canvas.get_renderer())
                    self.assertTrue(box.x0 >= 0 and box.y0 >= 0 and box.x1 <= width and box.y1 <= height,
                                    text.get_text())


# --- grafik.evrim ---------------------------------------------------------------------------------


class EvrimTest(TempDirTest):
    def run_dir(self, seed, generations=4, experiment="audit-evo", folder=None):
        rows = [(seed + g * 0.5, -seed - g * 0.25, 1.0) for g in range(generations)]
        return make_run(self.root, folder or f"{experiment}_s{seed}_x", {"id": experiment, "seed": seed}, rows)

    def curves(self, axes, generations=4):
        return [line for line in axes.get_lines() if len(line.get_xdata()) == generations]

    def test_two_panels_with_best_and_mean_sharing_y(self):
        figure = drawn(grafik.evrim([self.run_dir(seed) for seed in (1, 2, 3)]))
        self.assertEqual(2, len(figure.axes))
        best, mean = figure.axes
        self.assertEqual(best.get_ylim(), mean.get_ylim())
        self.assertTrue(best.get_shared_y_axes().joined(best, mean))
        for axes, value in ((best, lambda s, g: s + g * 0.5), (mean, lambda s, g: -s - g * 0.25)):
            curves = sorted(tuple(y_values(line)) for line in self.curves(axes))
            self.assertEqual(sorted(tuple(value(s, g) for g in range(4)) for s in (1, 2, 3)), curves)
            for line in self.curves(axes):
                self.assertEqual([0, 1, 2, 3], list(line.get_xdata()))

    def colours(self, seeds):
        for path in self.root.iterdir():
            shutil.rmtree(path)
        figure = drawn(grafik.evrim([self.run_dir(seed) for seed in seeds]))
        found = []
        for axes, first in zip(figure.axes, (lambda y: y, lambda y: -y)):
            found.append({int(first(y_values(line)[0])): to_hex(line.get_color()) for line in self.curves(axes)})
        self.assertEqual(found[0], found[1], "a seed has one colour in both panels")
        return found[0]

    def test_the_colour_follows_the_seed(self):
        everything = self.colours([1, 2, 3])
        self.assertEqual(3, len(set(everything.values())))
        self.assertEqual(everything, self.colours([3, 1, 2]))
        self.assertEqual({2: everything[2], 3: everything[3]}, self.colours([2, 3]))
        self.assertEqual({3: everything[3]}, self.colours([3]))

    def test_seeds_beyond_three_are_drawn_in_different_colours(self):
        # The full project uses five seeds (design, section 6).
        self.assertEqual(5, len(set(self.colours([1, 2, 3, 4, 5]).values())))

    def test_id_and_seed_come_from_the_config_not_the_folder_name(self):
        figure = drawn(grafik.evrim([self.run_dir(7, folder="other_s1_x"), self.run_dir(8, folder="thing_s1_y")]))
        texts = legend_texts(figure) + [t.get_text() for a in figure.axes for t in a.texts]
        self.assertTrue(any("7" in t for t in texts) and any("8" in t for t in texts), texts)

    def test_different_ids_or_a_repeated_seed_are_value_errors(self):
        with self.assertRaises(ValueError):
            grafik.evrim([self.run_dir(1), self.run_dir(2, experiment="audit-other")])
        with self.assertRaises(ValueError):
            grafik.evrim([self.run_dir(3), self.run_dir(3, folder="again")])

    def test_a_hundred_generations_stay_readable(self):
        figure = drawn(grafik.evrim([self.run_dir(seed, 100) for seed in (1, 2, 3)]))
        for axes in figure.axes:
            self.assertEqual(3, len(self.curves(axes, 100)))
            ticks = [t for t in axes.xaxis.get_major_ticks() if t.label1.get_text() and t.label1.get_visible()]
            self.assertLessEqual(len(tick_labels(axes.xaxis)), 15)
            self.assertEqual([], overlapping(figure, [t.label1 for t in ticks]))
            for line in self.curves(axes, 100):
                marked = line.get_marker() not in (None, "None", "", " ")
                self.assertFalse(marked and line.get_markevery() in (None, 1), "100 markers hide the curve")

    def test_generation_ticks_are_whole_numbers(self):
        for generations in (2, 4, 11, 50):
            with self.subTest(generations):
                shutil.rmtree(self.root)
                figure = drawn(grafik.evrim([self.run_dir(1, generations)]))
                for label in tick_labels(figure.axes[0].xaxis):
                    self.assertRegex(label, r"^\d+$")

    def test_a_single_generation_is_drawn(self):
        figure = drawn(grafik.evrim([self.run_dir(1, 1)]))
        line = self.curves(figure.axes[0], 1)[0]
        self.assertNotIn(line.get_marker(), (None, "None", "", " "), "one point without a marker is invisible")

    def test_numbers_use_a_decimal_comma(self):
        rows = [(0.1, 0.05, 1.0), (0.35, 0.2, 1.0)]
        figure = drawn(grafik.evrim([make_run(self.root, "a", {"id": "audit-evo", "seed": 1}, rows)]))
        labels = tick_labels(figure.axes[0].yaxis)
        self.assertTrue(any("," in label for label in labels), labels)
        every = labels + [t.get_text() for a in figure.axes for t in a.texts]
        self.assertFalse([t for t in every if re.search(r"\d\.\d", t)], every)


# --- grafik command line --------------------------------------------------------------------------


class ChartCommandTest(TempDirTest):
    """Runs a copy of the script in a temporary tree, so that the repository's charts are not touched."""

    def setUp(self):
        super().setUp()
        (self.root / "tools").mkdir()
        for script in (ROOT / "tools").glob("*.py"):
            if not script.name.startswith("test_"):
                shutil.copy(script, self.root / "tools")

    def call(self, *arguments):
        return subprocess.run([sys.executable, "tools/grafik.py", *arguments], cwd=self.root,
                              capture_output=True, text=True, timeout=120)

    def test_evrim_writes_the_chart_named_after_the_id(self):
        for seed in (1, 2):
            make_run(self.root / "runs", f"r{seed}", {"id": "audit-evo", "seed": seed},
                     [(1.0, 0.0, 1.0), (2.0, 0.5, 1.0)])
        result = self.call("evrim", "runs/r1", "runs/r2")
        self.assertEqual(0, result.returncode, result.stderr)
        self.assertTrue((self.root / "docs/grafikler/audit-evo-evrim.png").exists())

    def test_d2_writes_its_chart(self):
        out = self.root / "experiments" / "out"
        for name, sim in PLACEMENTS.items():
            for k in GROUP_SIZES:
                for seed in (1, 2, 3):
                    make_run(out, f"d2-{name}-k{k}_s{seed}_20260101-000000", {
                        "id": f"d2-{name}-k{k}", "seed": seed, "population_size": 100,
                        "sim": dict(sim, group_size=k)}, [(1.0, 0.0, 10.0 + seed)])
        result = self.call("d2")
        self.assertEqual(0, result.returncode, result.stderr)
        self.assertTrue((self.root / "docs/grafikler/d2-sure.png").exists())


if __name__ == "__main__":
    unittest.main()
