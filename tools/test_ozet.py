import os
import subprocess
import sys
import tempfile
import unittest
from pathlib import Path

import ozet
from deney import configs

HEADER = "generation,index,fitness,dx,horizontal,t_fallen,t_airborne,invalid,early,steps"


def genome(index, fitness, dx=0.0, fallen=0.0, invalid=0):
    return f"0,{index},{fitness},{dx},0,{fallen},0,{invalid},0,500"


ROWS = [genome(0, 1, dx=1), genome(1, 2, dx=2, fallen=0.5), genome(2, 3, dx=5),
        genome(3, -1000000, dx=100, fallen=1, invalid=1)]


class SummaryTest(unittest.TestCase):
    def setUp(self):
        directory = tempfile.TemporaryDirectory()
        self.addCleanup(directory.cleanup)
        self.out = Path(directory.name)

    def write(self, id, seed=1, rows=ROWS, seconds=30.0, stamp="20260101-000000", best=b"{}"):
        run = self.out / f"{id}_s{seed}_{stamp}"
        (run / "best").mkdir(parents=True)
        (run / "individuals.csv").write_bytes("\n".join([HEADER, *rows, ""]).encode())
        (run / "generations.csv").write_bytes(
            f"generation,best,sim_steps,eval_seconds\n0,3,2000,{seconds}\n".encode())
        (run / "best" / "gen_0000.json").write_bytes(best)
        return run

    def read(self, name, rows):
        return ozet.individuals(self.write(name, rows=rows))

    def test_runs_does_not_mix_it6_with_it60(self):
        six = self.write("d1-ref-it6")
        self.write("d1-ref-it60")
        self.assertEqual(ozet.runs(self.out, "d1-ref-it6", 1), [six])

    def test_runs_rejects_missing_and_extra_runs(self):
        with self.assertRaises(ValueError):
            ozet.runs(self.out, "a", 1)
        first = self.write("a")
        second = self.write("a", stamp="20260101-000000_2")
        with self.assertRaises(ValueError):
            ozet.runs(self.out, "a", 1)
        self.assertEqual(ozet.runs(self.out, "a", 1, count=2), [first, second])

    def test_individuals_parses_numbers(self):
        row = self.read("a", ROWS)[3]
        self.assertEqual((row["fitness"], row["dx"], row["invalid"], row["steps"]), (-1e6, 100.0, 1, 500))
        self.assertIsInstance(row["index"], int)
        self.assertIsInstance(row["t_fallen"], float)

    def test_compare_same_and_reversed(self):
        a = self.read("a", [genome(i, i) for i in range(5)])
        b = self.read("b", [genome(i, -i) for i in range(5)])
        same = ozet.compare(a, a)
        self.assertEqual((same["rho"], same["top"], same["changed"], same["max"]), (1.0, 1.0, 0, 0.0))
        self.assertAlmostEqual(ozet.compare(a, b)["rho"], -1.0)
        with self.assertRaises(ValueError):
            ozet.compare(a, b[:4])

    def test_compare_by_hand(self):
        a = self.read("a", [genome(i, f) for i, f in enumerate((1, 2, 3, 4, 5))])
        b = self.read("b", [genome(i, f) for i, f in enumerate((1, 3, 2.5, 4, 8))])
        result = ozet.compare(a, b)
        # Ranks differ by one swap: 1 - 6 * 2 / (5 * 24).
        self.assertAlmostEqual(result["rho"], 0.9)
        self.assertEqual(result["changed"], 3)
        self.assertEqual(result["median"], 0.5)
        self.assertEqual(result["max"], 3.0)

    def test_compare_leaves_invalid_genomes_out_of_the_differences(self):
        a = self.read("a", [genome(0, 1), genome(1, 2), genome(2, 3)])
        b = self.read("b", [genome(0, 1), genome(1, 2.5), genome(2, -1000000, invalid=1)])
        result = ozet.compare(a, b)
        self.assertEqual((result["changed"], result["median"], result["max"]), (2, 0.25, 0.5))

    def test_compare_top_takes_the_smaller_index_on_a_tie(self):
        a = self.read("a", [genome(0, 9), genome(1, 9), genome(2, 1)])
        first = self.read("b", [genome(0, 9), genome(1, 1), genome(2, 1)])
        second = self.read("c", [genome(0, 1), genome(1, 9), genome(2, 1)])
        self.assertEqual(ozet.compare(a, first)["top"], 1.0)
        self.assertEqual(ozet.compare(a, second)["top"], 0.0)

    def test_d1_fallen_share_and_medians_with_an_invalid_genome(self):
        for config in configs("d1"):
            self.write(config["id"], config["seed"])
        line = next(line for line in ozet.d1(self.out).splitlines() if line.startswith("| 6 |"))
        # N, invalid, fallen %, median dx, median fitness: 1 of 4 genomes per seed is fallen and valid.
        self.assertEqual(line.split(" | ")[1:5], ["3", "25,0", "2,000", "2,000"])
        self.assertIn("| 3,0 |", line)

    def test_d2_counts_genomes_unchanged_by_group_size(self):
        for config in configs("d2", 6):
            rows = ROWS
            if config["id"] == "d2-scenes-k1" and config["seed"] == 2:
                rows = [genome(0, 1.5, dx=1), *ROWS[1:]]
            self.write(config["id"], config["seed"], rows=rows)
        text = ozet.d2(self.out)
        self.assertIn("| lanes0 | 12 / 12 |", text)
        self.assertIn("| scenes | 11 / 12 |", text)
        self.assertIn("30,0 (30,0–30,0)", text)

    def write_d3(self, second=None):
        for placement in ("lanes20", "lanes0", "scenes"):
            for seed in (1, 2, 3):
                self.write(f"d2-{placement}-k100", seed)
        for config in configs("d3", 6):
            if config["id"] != "d3-evo":
                self.write(config["id"], rows=[genome(i, 0.123456789, dx=2) for i in range(8)])
        for seed in (1, 2, 3):
            self.write("d3-evo", seed)
            self.write("d3-evo", seed, stamp="20260101-000001", **(second or {}))

    def evolution_rows(self):
        text = ozet.d3(self.out)
        return [line for line in text.splitlines() if "evet" in line or "hayır" in line]

    def test_d3_pair_differing_only_in_eval_seconds_is_equal(self):
        self.write_d3(second={"seconds": 31.0})
        rows = self.evolution_rows()
        self.assertEqual(rows[0], "| 1 | evet | evet | evet | 30,0 / 31,0 |")
        self.assertEqual(len(rows), 3)

    def test_d3_pair_with_one_different_byte_in_best_is_not_equal(self):
        self.write_d3(second={"best": b"{ "})
        self.assertEqual(self.evolution_rows()[0], "| 1 | evet | hayır | evet | 30,0 / 30,0 |")

    def test_prints_to_a_pipe_on_a_non_utf8_console(self):
        self.write_d3()
        result = subprocess.run([sys.executable, ozet.__file__, "d3", "--out", str(self.out)], capture_output=True,
                                env={**os.environ, "PYTHONIOENCODING": "cp1252"})
        self.assertEqual(result.returncode, 0, result.stderr.decode(errors="replace"))
        text = result.stdout.decode("utf-8")
        self.assertIn("ρ", text)
        self.assertIn("0,123456789", text)


if __name__ == "__main__":
    unittest.main()
