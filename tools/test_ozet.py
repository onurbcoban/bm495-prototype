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


K39_HEADER = ("generation,index,fitness,dx,horizontal,t_fallen,t_airborne,t_torso,slip,"
              "foot_0,foot_1,foot_2,foot_3,invalid,early,steps")
K39_IDS = ("k39-base", "k39-torso", "k39-slip", "k39-both")


def walker(**changes):
    row = {"generation": 9, "index": 0, "fitness": 1.0, "dx": 2.0, "horizontal": 2.0, "t_fallen": 0.0,
           "t_airborne": 0.0, "t_torso": 0.0, "slip": 0.5, "foot_0": 4, "foot_1": 4, "foot_2": 0, "foot_3": 0,
           "invalid": 0, "early": 0, "steps": 750}
    return {**row, **changes}


class WalkingTest(unittest.TestCase):
    def test_each_condition_at_its_limit_and_one_step_past(self):
        self.assertTrue(ozet.walks(walker()))
        self.assertTrue(ozet.walks(walker(dx=1.0)))
        self.assertFalse(ozet.walks(walker(dx=0.999)))
        for time in ("t_fallen", "t_torso"):
            # 6 and 7 physics steps, with the rounding noise of summing 0.02.
            self.assertTrue(ozet.walks(walker(**{time: 0.12000001})))
            self.assertFalse(ozet.walks(walker(**{time: 0.14})))
        self.assertFalse(ozet.walks(walker(foot_1=3)))
        self.assertTrue(ozet.walks(walker(foot_0=0, foot_2=4)))
        self.assertTrue(ozet.walks(walker(slip=1.999)))
        self.assertFalse(ozet.walks(walker(slip=2.0)))
        self.assertFalse(ozet.walks(walker(invalid=1)))
        self.assertFalse(ozet.walks(walker(early=1)))

    def test_stage_values_and_priority(self):
        self.assertEqual(ozet.stage(walker()), "yürüyen")
        self.assertEqual(ozet.stage(walker(slip=2.0)), "kayan")
        self.assertEqual(ozet.stage(walker(dx=1.0, slip=5.0)), "kayan")
        self.assertEqual(ozet.stage(walker(dx=0.999)), "duran")
        self.assertEqual(ozet.stage(walker(t_fallen=6.5)), "kayan")
        self.assertEqual(ozet.stage(walker(t_fallen=6.52)), "devrik")
        self.assertEqual(ozet.stage(walker(invalid=1)), "devrik")
        self.assertEqual(ozet.stage(walker(dx=0.0, t_fallen=13.0)), "devrik")


class K39Test(unittest.TestCase):
    def setUp(self):
        directory = tempfile.TemporaryDirectory()
        self.addCleanup(directory.cleanup)
        self.out = Path(directory.name)

    def write(self, passing, rows_of=None, ids=K39_IDS, summarize=ozet.k39):
        """passing: id -> seeds whose best individual walks."""
        for id in ids:
            for seed in (1, 2, 3):
                slip = 0.5 if seed in passing.get(id, ()) else 3.0
                rows = [walker(generation=8, fitness=99.0, slip=9.0),
                        walker(index=1, fitness=5.0, slip=9.0, dx=0.0),
                        walker(index=0, fitness=5.0, slip=slip)]
                if rows_of:
                    rows = rows_of(id, seed, rows)
                run = self.out / f"{id}_s{seed}_20260101-000000"
                run.mkdir()
                lines = [",".join(str(row[key]) for key in K39_HEADER.split(",")) for row in rows]
                (run / "individuals.csv").write_text("\n".join([K39_HEADER, *lines, ""]), encoding="utf-8")
        return summarize(self.out)

    def test_tables_use_the_last_generation_and_the_smaller_index(self):
        text = self.write({"k39-torso": (1, 2, 3)})
        self.assertIn("| bugünkü | 1 | 2,000 | 0,00 | 0,00 | 1,50 | 4 / 4 / 0 / 0 | hayır |", text)
        self.assertIn("| gövde | 3 | 2,000 | 0,00 | 0,00 | 0,25 | 4 / 4 / 0 / 0 | evet |", text)
        # fallen, standing, sliding, walking
        self.assertIn("| gövde | 1 | 0 | 1 | 0 | 1 |", text)
        self.assertIn("| bugünkü | 1 | 0 | 1 | 1 | 0 |", text)

    def test_an_interrupted_run_is_rejected(self):
        for cut in (lambda rows: rows[:1], lambda rows: rows[:2]):
            self.setUp()
            with self.assertRaisesRegex(ValueError, "k39-both seed 3"):
                self.write({}, lambda id, seed, rows: cut(rows) if (id, seed) == ("k39-both", 3) else rows)

    def test_slip_ratio_without_progress_is_a_dash(self):
        text = self.write({}, lambda id, seed, rows: [walker(dx=0.0)])
        self.assertIn("| bugünkü | 1 | 0,000 | 0,00 | 0,00 | – |", text)

    def test_only_both_passing_selects_it(self):
        text = self.write({"k39-both": (1, 2, 3)})
        self.assertTrue(text.endswith("Ölçütü sağlayan puanlar: ikisi. Seçilen puan: ikisi.\n"), text)

    def test_the_simplest_passing_score_is_selected(self):
        text = self.write({"k39-slip": (1, 2, 3), "k39-both": (1, 2, 3)})
        self.assertTrue(text.endswith("Ölçütü sağlayan puanlar: kayma, ikisi. Seçilen puan: kayma.\n"), text)

    def test_two_of_three_seeds_is_not_enough(self):
        text = self.write({"k39-base": (1, 3)})
        self.assertTrue(text.endswith(
            "Ölçütü sağlayan puanlar: yok. Seçilen puan: yok, kullanıcıya sorulur.\n"), text)

    def test_k39_configs(self):
        result = configs("k39", 255)
        self.assertEqual([(c["id"], c["seed"]) for c in result],
                         [(id, seed) for id in K39_IDS for seed in (1, 2, 3)])
        weights = {c["id"]: (c["fitness"]["w_fallen"], c["fitness"]["w_airborne"],
                             c["fitness"]["w_torso"], c["fitness"]["w_slip"]) for c in result}
        self.assertEqual(weights, {"k39-base": (0.5, 0.5, 0, 0), "k39-torso": (0.5, 0.5, 0.5, 0),
                                   "k39-slip": (0.5, 0.5, 0, 0.5), "k39-both": (0.5, 0.5, 0.5, 0.5)})
        evolution = {c["seed"]: c for c in configs("d3", 255) if c["id"] == "d3-evo"}
        for config in result:
            rest = {key: value for key, value in config.items() if key not in ("id", "fitness")}
            self.assertEqual(rest, {k: v for k, v in evolution[config["seed"]].items() if k != "id"})

class K42Test(unittest.TestCase):
    setUp = K39Test.setUp

    def write(self, passing, rows_of=None):
        return K39Test.write(self, passing, rows_of, ids=("k42-torso", "k42-both"), summarize=ozet.k42)

    def test_only_both_passing_selects_it(self):
        text = self.write({"k42-both": (1, 2, 3)})
        self.assertTrue(text.endswith("Ölçütü sağlayan puanlar: ikisi. Seçilen puan: ikisi.\n"), text)

    def test_the_simpler_passing_score_is_selected(self):
        text = self.write({"k42-torso": (1, 2, 3), "k42-both": (1, 2, 3)})
        self.assertTrue(text.endswith("Ölçütü sağlayan puanlar: gövde, ikisi. Seçilen puan: gövde.\n"), text)

    def test_two_of_three_seeds_is_not_enough(self):
        text = self.write({"k42-torso": (1, 3)})
        self.assertTrue(text.endswith(
            "Ölçütü sağlayan puanlar: yok. Seçilen puan: yok, kullanıcıya sorulur.\n"), text)

    def test_titles_name_k42(self):
        text = self.write({})
        self.assertIn("K-42: son neslin en iyisi", text)
        self.assertIn("K-42: son neslin dağılımı", text)
        self.assertNotIn("K-39", text)

    def test_an_interrupted_run_is_rejected(self):
        with self.assertRaisesRegex(ValueError, "k42-both seed 3"):
            self.write({}, lambda id, seed, rows: rows[:1] if (id, seed) == ("k42-both", 3) else rows)

    def test_k42_configs(self):
        result = configs("k42", 255)
        self.assertEqual([(c["id"], c["seed"]) for c in result],
                         [(id, seed) for id in ("k42-torso", "k42-both") for seed in (1, 2, 3)])
        weights = {c["id"]: (c["fitness"]["w_fallen"], c["fitness"]["w_airborne"],
                             c["fitness"]["w_torso"], c["fitness"]["w_slip"]) for c in result}
        self.assertEqual(weights, {"k42-torso": (0.5, 0.5, 0.5, 0), "k42-both": (0.5, 0.5, 0.5, 0.5)})
        short = {(c["id"], c["seed"]): c for c in configs("k39", 255)}
        for config in result:
            self.assertEqual(config["generations"], 100)
            twin = short[config["id"].replace("k42", "k39"), config["seed"]]
            self.assertEqual({**config, "id": twin["id"], "generations": twin["generations"]}, twin)


if __name__ == "__main__":
    unittest.main()
