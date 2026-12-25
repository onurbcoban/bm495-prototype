import json
import tempfile
import unittest
from pathlib import Path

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


if __name__ == "__main__":
    unittest.main()
