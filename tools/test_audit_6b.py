"""Audit of phase 6b: black-box tests of tools/ozet.py. Expected values are derived by hand from the specification."""
import re
import subprocess
import sys
import tempfile
import unittest
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
import ozet

HEAD = "generation,index,fitness,dx,horizontal,t_fallen,t_airborne,invalid,early,steps"
GEN_HEAD = "generation,best,mean,worst,std,diversity,invalid,sim_steps,eval_seconds"
NS, KS = (6, 12, 30, 60, 255), (1, 10, 25, 50, 100)
PLACEMENTS = ("lanes20", "lanes0", "scenes")


def row(dx=0.0, fallen=0.0, airborne=0.0, invalid=0, horizontal=0.5, early=0, steps=750):
    fitness = -1000000 if invalid else dx - 0.5 * fallen - 0.5 * airborne
    return dict(fitness=fitness, dx=dx, horizontal=horizontal, t_fallen=fallen, t_airborne=airborne,
                invalid=invalid, early=early, steps=steps)


def write_run(out, run_id, seed, rows, seconds=(1.0,), stamp="20260101-000000", best="{}"):
    run = Path(out) / f"{run_id}_s{seed}_{stamp}"
    (run / "best").mkdir(parents=True)
    (run / "config.json").write_text("{}")
    lines = [HEAD]
    for generation in range(len(seconds)):
        lines += [f"{generation},{i}," + ",".join(str(v) for v in r.values()) for i, r in enumerate(rows)]
        (run / "best" / f"gen_{generation:04d}.json").write_text(best)
    (run / "individuals.csv").write_text("\n".join(lines) + "\n")
    (run / "generations.csv").write_text(
        "\n".join([GEN_HEAD] + [f"{g},1,0,-1,1,0.4,0,75000,{s}" for g, s in enumerate(seconds)]) + "\n")
    return run


def tables(text):
    """All Markdown tables, each as a list of rows of cells, header first and without the separator."""
    found, current = [], None
    for line in text.splitlines():
        if line.startswith("|"):
            if current is None:
                current = []
                found.append(current)
            cells = [c.strip() for c in line.strip().strip("|").split("|")]
            if not all(re.fullmatch(r":?-+:?", c) for c in cells):
                current.append(cells)
        else:
            current = None
    return found


def numbers(cell):
    """Decimal comma or point; '–' separates a range, a leading '-' is a sign."""
    return [float(x.replace(",", ".")) for x in re.findall(r"-?\d+(?:[.,]\d+)?(?:e-?\d+)?", cell)]


class Folder(unittest.TestCase):
    def setUp(self):
        temp = tempfile.TemporaryDirectory()
        self.addCleanup(temp.cleanup)
        self.out = Path(temp.name)


class RunsTests(Folder):
    def add(self, *names):
        for name in names:
            (self.out / name).mkdir()

    def test_iteration_6_does_not_match_60(self):
        self.add("d1-ref-it6_s1_20260101-000000", "d1-ref-it60_s1_20260101-000001")
        self.assertEqual(["d1-ref-it6_s1_20260101-000000"], [p.name for p in ozet.runs(self.out, "d1-ref-it6", 1)])
        self.assertEqual(["d1-ref-it60_s1_20260101-000001"], [p.name for p in ozet.runs(self.out, "d1-ref-it60", 1)])

    def test_seed_1_does_not_match_12(self):
        self.add("a_s1_20260101-000000", "a_s12_20260101-000000")
        self.assertEqual(["a_s1_20260101-000000"], [p.name for p in ozet.runs(self.out, "a", 1)])

    def test_id_does_not_match_as_a_suffix(self):
        self.add("a_s1_20260101-000000", "x-a_s1_20260101-000000")
        self.assertEqual(["a_s1_20260101-000000"], [p.name for p in ozet.runs(self.out, "a", 1)])

    def test_two_runs_come_in_name_order_with_the_numbered_suffix(self):
        self.add("a_s1_20260102-000000", "a_s1_20260101-000000_1", "a_s1_20260101-000000")
        self.assertEqual(["a_s1_20260101-000000", "a_s1_20260101-000000_1", "a_s1_20260102-000000"],
                         [p.name for p in ozet.runs(self.out, "a", 1, count=3)])

    def test_wrong_count_raises(self):
        with self.assertRaises(ValueError):
            ozet.runs(self.out, "a", 1)
        self.add("a_s1_20260101-000000")
        with self.assertRaises(ValueError):
            ozet.runs(self.out, "a", 1, count=2)
        self.add("a_s1_20260101-000001")
        with self.assertRaises(ValueError):
            ozet.runs(self.out, "a", 1)

    def test_a_file_is_not_a_run_folder(self):
        self.add("a_s1_20260101-000000")
        (self.out / "a_s1_20260101-000001.zip").write_text("")
        self.assertEqual(1, len(ozet.runs(self.out, "a", 1)))


class IndividualsTests(Folder):
    def test_types_values_and_every_generation(self):
        run = write_run(self.out, "a", 1, [row(1.5, 2, 1, early=1, steps=250), row(9, 4, invalid=1)], seconds=(1, 1))
        rows = ozet.individuals(run)
        self.assertEqual(4, len(rows))
        self.assertEqual(dict(generation=0, index=0, fitness=0.0, dx=1.5, horizontal=0.5, t_fallen=2.0,
                              t_airborne=1.0, invalid=0, early=1, steps=250), rows[0])
        self.assertEqual((1, 1, -1e6, 1), tuple(rows[3][k] for k in ("generation", "index", "fitness", "invalid")))
        for key, value in rows[0].items():
            kind = float if key in ("fitness", "dx", "horizontal", "t_fallen", "t_airborne") else int
            self.assertIs(kind, type(value), key)


class CompareTests(unittest.TestCase):
    @staticmethod
    def rows(*fitness):
        return [dict(row(f), generation=0, index=i) if f > -1e6 else dict(row(0, invalid=1), generation=0, index=i)
                for i, f in enumerate(fitness)]

    def test_rho_without_ties(self):
        # d = 0, 1, 1, 0: 1 - 6 * 2 / (4 * 15) = 0.8
        self.assertAlmostEqual(0.8, ozet.compare(self.rows(1, 2, 3, 4), self.rows(10, 30, 20, 40))["rho"], 12)
        self.assertAlmostEqual(-1, ozet.compare(self.rows(1, 2, 3, 4), self.rows(4, 3, 2, 1))["rho"], 12)

    def test_rho_ties_share_their_average_rank(self):
        # ranks 1, 2.5, 2.5, 4 against 1, 2, 3, 4: covariance 4.5, variances 4.5 and 5
        self.assertAlmostEqual(4.5 / 22.5 ** 0.5, ozet.compare(self.rows(1, 2, 2, 4), self.rows(1, 2, 3, 4))["rho"], 12)

    def test_rho_ranks_invalid_genomes_too(self):
        # ranks 2, 3, 4, 1 against 1, 2, 3, 4: 1 - 6 * 12 / 60 = -0.2 (leaving the genome out would give 1)
        self.assertAlmostEqual(-0.2, ozet.compare(self.rows(1, 2, 3, -1e6), self.rows(1, 2, 3, 4))["rho"], 12)

    def test_top_is_the_share_of_the_best_tenth(self):
        a = self.rows(*range(30))                      # best three: 29, 28, 27
        b = self.rows(*(99 if i == 0 else i for i in range(30)))  # best three: 0, 29, 28
        self.assertAlmostEqual(2 / 3, ozet.compare(a, b)["top"], 12)

    def test_top_tie_takes_the_smaller_index(self):
        # One genome is worse than the rest: with a constant fitness rho has no value.
        a = self.rows(*[5] * 19, 4)                    # best two: 0, 1
        self.assertAlmostEqual(1.0, ozet.compare(a, self.rows(9, 8, *[5] * 17, 4))["top"], 12)
        self.assertAlmostEqual(0.5, ozet.compare(a, self.rows(9, 5, 8, *[5] * 16, 4))["top"], 12)
        self.assertAlmostEqual(0.0, ozet.compare(a, self.rows(*[5] * 17, 9, 8, 4))["top"], 12)

    def test_changed_sees_every_measurement_but_not_generation_and_index(self):
        base = self.rows(*range(10))
        self.assertEqual(0, ozet.compare(base, [dict(r, generation=7) for r in base])["changed"])
        for key in ("fitness", "dx", "horizontal", "t_fallen", "t_airborne", "invalid", "early", "steps"):
            other = [dict(r) for r in base]
            other[3][key] = other[3][key] + 1
            self.assertEqual(1, ozet.compare(base, other)["changed"], key)

    def test_median_and_max_leave_out_genomes_invalid_in_either_run(self):
        # differences of the genomes valid in both: 1, 2, 4, 10 -> median 3, largest 10
        a = self.rows(0, 0, 0, 0, -1e6, 5)
        b = self.rows(1, -2, 4, 10, 3, -1e6)
        result = ozet.compare(a, b)
        self.assertAlmostEqual(3, result["median"], 12)
        self.assertAlmostEqual(10, result["max"], 12)

    def test_different_lengths_raise(self):
        with self.assertRaises(ValueError):
            ozet.compare(self.rows(1, 2, 3), self.rows(1, 2))


class TableTests(Folder):
    def test_d1(self):
        falling = [row(-0.01 * i) for i in range(1000)]
        rising = [row(0.01 * i) for i in range(1000)]
        # N = 6: 0..99 fell for 2 s, 100..799 flew for 1 s, 800..999 invalid (their t_fallen must not count).
        mixed = [row(-0.01 * i, fallen=2) if i < 100 else row(-0.01 * i, airborne=1) if i < 800
                 else row(-0.01 * i, fallen=1, invalid=1) for i in range(1000)]
        for n in NS:
            for seed, seconds in ((1, 10.0), (2, 40.0), (3, 20.0)):
                rows = mixed if n == 6 else rising if (n, seed) == (12, 2) else falling
                write_run(self.out, f"d1-rnd-it{n}", seed, rows, (seconds,))
            lane = [row(0.25)] + falling[1:] if n == 30 else falling
            write_run(self.out, f"d1-lane-it{n}", 1, lane)
            # Lane i travels 0.01 * (i + 1); the shortest and the longest are invalid; lanes 10..16 fell.
            write_run(self.out, f"d1-ref-it{n}", 1,
                      [row(0.01 * (i + 1), fallen=1 if i in (0, 99) or 10 <= i < 17 else 0, invalid=int(i in (0, 99)))
                       for i in range(100)])
        random, lanes, reference = tables(ozet.d1(self.out))

        six, twelve, last = random[1], random[2], random[5]
        self.assertEqual(["6", "12", "30", "60", "255"], [r[0] for r in random[1:]])
        self.assertEqual([600], numbers(six[1]))
        self.assertEqual([10.0], numbers(six[2]))      # 300 of 3000, not of the 2400 valid ones
        self.assertEqual([-3.995], numbers(six[3]))    # middle of 0 .. -7.99
        self.assertEqual([-4.495], numbers(six[4]))    # 1.00-1.49 once, 1.50-1.99 twice, 2.00-8.49 once
        self.assertEqual([2.0], numbers(six[7]))       # 20 s for 1000 genomes
        self.assertEqual([-1, 1], numbers(twelve[5]))  # seed 2 is the reverse order
        self.assertEqual([0, 100], numbers(twelve[6]))
        self.assertEqual([1, 1], numbers(last[5]))

        self.assertEqual([[30], [1], [100], [1], [0], [0.25]], [numbers(c) for c in lanes[3]])
        self.assertEqual([[60], [2], [7], [0.02], [0.505], [0.99]], [numbers(c) for c in reference[4]])

    def write_d2(self):
        for placement in PLACEMENTS:
            for k in KS:
                for seed, seconds in ((1, 30.0), (2, 5.0), (3, 7.0)):
                    rows = [row(-0.01 * i) for i in range(100)]
                    if (placement, k, seed) == ("lanes0", 50, 1):
                        rows[4]["horizontal"] = 0.75
                    if (placement, k, seed) == ("lanes0", 1, 3):
                        rows[9]["steps"] = 740
                    if placement == "lanes20" and seed == 2:
                        rows[0] = row(k)               # every K different, still one genome
                    if (placement, k, seed) == ("lanes20", 100, 1):
                        rows[99], rows[0] = row(3), row(-0.99)
                    write_run(self.out, f"d2-{placement}-k{k}", seed, rows, (seconds,))

    def test_d2(self):
        self.write_d2()
        time, effect = tables(ozet.d2(self.out))
        self.assertEqual(["1", "10", "25", "50", "100"], [r[0] for r in time[1:]])
        for cells in time[1:]:
            self.assertEqual([[7, 5, 30]] * 3, [numbers(c) for c in cells[1:]])
        same = {r[0]: numbers(r[1])[0] for r in effect[1:]}
        self.assertEqual({"lanes20": 297, "lanes0": 298, "scenes": 300}, same)

    def test_d3(self):
        self.write_d2()
        write_run(self.out, "d3-ref-solo", 1, [row(0.5)])
        write_run(self.out, "d3-ref-lanes0", 1, [row(1.5)] * 100)
        write_run(self.out, "d3-ref-scenes", 1, [row(2.5)] * 100)
        write_run(self.out, "d3-ref-lanes20", 1, [row(7.5, fallen=1) if i == 7 else row(3.5 + i % 2) for i in range(100)])
        base = [row(-0.01 * i) for i in range(5)]
        for seed in (1, 2, 3):
            write_run(self.out, "d3-evo", seed, base, [1.0] * 10)
            changed = [dict(r, steps=1) for r in base] if seed == 3 else base
            second = write_run(self.out, "d3-evo", seed, changed, [2.0] * 10, stamp="20260101-000001",
                               best="{} " if seed == 2 else "{}")
            if seed == 3:
                path = second / "generations.csv"
                path.write_text(path.read_text().replace("9,1,0,", "9,1,0.5,"))
        reference, different, random, pairs = tables(ozet.d3(self.out))

        self.assertEqual([[0.5, 0.5], [1.5, 1.5], [2.5, 2.5], [3.5, 3.5], [7.5, 7.0]],
                         [numbers(r[1]) + numbers(r[2]) for r in reference[1:]])
        self.assertEqual({"lanes20": 3, "lanes0": 1, "scenes": 1}, {r[0]: numbers(r[1])[0] for r in different[1:]})

        # 20 m, seed 1: genomes 0 (0 -> -0.99) and 99 (-0.99 -> 3) differ; the best ten share 1..9.
        cells = next(r for r in random[1:] if r[0] == "lanes20" and r[1] == "1")
        self.assertEqual([[90], [2], [0], [3.99]], [numbers(c) for c in cells[3:]])
        self.assertEqual(6, len(random) - 1)

        self.assertEqual([["evet", "evet", "evet"], ["evet", "hayır", "evet"], ["hayır", "evet", "hayır"]],
                         [r[1:4] for r in pairs[1:]])
        self.assertEqual([10, 20], numbers(pairs[1][4]))

    def test_d3_pair_with_a_missing_best_file_is_not_identical(self):
        self.write_d2()
        write_run(self.out, "d3-ref-solo", 1, [row(0.5)])
        for placement in PLACEMENTS:
            write_run(self.out, f"d3-ref-{placement}", 1, [row(1.5)] * 100)
        for seed in (1, 2, 3):
            write_run(self.out, "d3-evo", seed, [row(1)], [1.0] * 10)
            second = write_run(self.out, "d3-evo", seed, [row(1)], [1.0] * 10, stamp="20260101-000001")
            if seed == 1:
                (second / "best" / "gen_0009.json").unlink()
        pairs = tables(ozet.d3(self.out))[3]
        self.assertEqual(["hayır", "evet", "evet"], [r[2] for r in pairs[1:]])


class CommandLineTests(Folder):
    def call(self, *args):
        return subprocess.run([sys.executable, str(Path(ozet.__file__)), *args], capture_output=True, encoding="utf-8")

    def test_prints_the_tables_and_writes_no_file(self):
        TableTests.write_d2(self)
        before = {p: p.stat().st_mtime_ns for p in self.out.rglob("*")}
        done = self.call("d2", "--out", str(self.out))
        self.assertEqual(0, done.returncode, done.stderr)
        self.assertEqual(ozet.d2(self.out).strip(), done.stdout.strip())
        self.assertEqual(before, {p: p.stat().st_mtime_ns for p in self.out.rglob("*")})

    def test_missing_runs_end_with_an_error(self):
        done = self.call("d1", "--out", str(self.out))
        self.assertNotEqual(0, done.returncode)
        self.assertEqual("", done.stdout)


if __name__ == "__main__":
    unittest.main()
