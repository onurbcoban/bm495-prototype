"""Print the D1-D3 result tables as Markdown, computed from the CSV files of the runs.

Usage: python tools/ozet.py {d1,d2,d3} [--out DIRECTORY]
"""
import argparse
import csv
import re
import sys
from pathlib import Path
from statistics import correlation, median

from deney import OUT, PLACEMENTS, SEEDS, configs

FLOATS = ("fitness", "dx", "horizontal", "t_fallen", "t_airborne")


def runs(out, id, seed, count=1):
    pattern = re.escape(f"{id}_s{seed}_") + r"\d{8}-\d{6}(_\d+)?"
    found = sorted(path for path in Path(out).iterdir() if re.fullmatch(pattern, path.name))
    if len(found) != count:
        raise ValueError(f"expected {count} run(s) of {id} seed {seed} in {out}, found {len(found)}")
    return found


def rows(path):
    with open(path, newline="", encoding="utf-8") as file:
        return list(csv.DictReader(file))


def individuals(run):
    return [{key: float(value) if key in FLOATS else int(value) for key, value in row.items()}
            for row in rows(Path(run) / "individuals.csv")]


def read(out, id, seed=1):
    return individuals(runs(out, id, seed)[0])


def seconds(run):
    return sum(float(row["eval_seconds"]) for row in rows(run / "generations.csv"))


def result_of(row):
    # repr, so that two NaN measurements count as the same result.
    return repr([value for key, value in row.items() if key not in ("generation", "index")])


def compare(a, b):
    if len(a) != len(b):
        raise ValueError(f"different number of genomes: {len(a)} and {len(b)}")
    size = max(1, len(a) // 10)
    best_a, best_b = ({row["index"] for row in sorted(run, key=lambda r: (-r["fitness"], r["index"]))[:size]}
                      for run in (a, b))
    differences = [abs(x["fitness"] - y["fitness"]) for x, y in zip(a, b)
                   if not (x["invalid"] or y["invalid"])]
    return {"rho": correlation([x["fitness"] for x in a], [y["fitness"] for y in b], method="ranked"),
            "top": len(best_a & best_b) / size,
            "changed": sum(result_of(x) != result_of(y) for x, y in zip(a, b)),
            "median": median(differences), "max": max(differences)}


def num(value, digits=3):
    return f"{value:.{digits}f}".replace(".", ",")


def exact(value):
    return repr(value).replace(".", ",")


def span(values, digits, scale=1):
    return f"{num(min(values) * scale, digits)}–{num(max(values) * scale, digits)}"


def table(title, header, body):
    lines = [header, ["---"] * len(header), *body]
    return f"### {title}\n\n" + "".join("| " + " | ".join(map(str, line)) + " |\n" for line in lines)


def fallen(genomes):
    return sum(g["t_fallen"] > 0 and not g["invalid"] for g in genomes)


def d1(out):
    counts = sorted({config["sim"]["solver_iterations"] for config in configs("d1")})
    top = counts[-1]
    random, lane, reference = [], [], []
    for n in counts:
        paths = [runs(out, f"d1-rnd-it{n}", seed)[0] for seed in SEEDS]
        sets = [individuals(path) for path in paths]
        pooled = [g for genomes in sets for g in genomes]
        valid = [g for g in pooled if not g["invalid"]]
        against = [compare(genomes, read(out, f"d1-rnd-it{top}", seed)) for seed, genomes in zip(SEEDS, sets)]
        random.append([n, len(pooled) - len(valid), num(100 * fallen(pooled) / len(pooled), 1),
                       num(median(g["dx"] for g in valid)), num(median(g["fitness"] for g in valid)),
                       span([c["rho"] for c in against], 3), span([c["top"] for c in against], 1, 100),
                       num(median(seconds(path) / 10 for path in paths), 1)])

        moved = compare(sets[0], read(out, f"d1-lane-it{n}"))
        lane.append([n, num(moved["rho"]), num(100 * moved["top"], 1), moved["changed"],
                     num(moved["median"]), num(moved["max"])])

        copies = read(out, f"d1-ref-it{n}")
        dx = [g["dx"] for g in copies if not g["invalid"]]
        reference.append([n, len(copies) - len(dx), fallen(copies),
                          num(min(dx)), num(median(dx)), num(max(dx))])
    return "\n".join([
        table(f"D1: rastgele genomlar, {len(SEEDS)} × 1000",
              ["N", "Kararsız", "Devrilen %", "Ortanca Δx", "Ortanca fitness", f"ρ(N, {top})",
               "En iyi %10 ortak (%)", "100 genom (s)"], random),
        table("D1: şerit duyarlılığı, tohum 1",
              ["N", "ρ(şerit, aralık 0)", "En iyi %10 ortak (%)", "Sonucu değişen",
               "Fitness farkı, ortanca", "Fitness farkı, en çok"], lane),
        table("D1: referans, 100 şerit",
              ["N", "Kararsız", "Devrilen", "Δx en az", "Δx ortanca", "Δx en çok"], reference)])


def d2(out):
    sizes = sorted({config["sim"]["group_size"] for config in configs("d2", 0)})
    times = [[k] for k in sizes]
    unchanged = []
    for placement in PLACEMENTS:
        sets = []
        for line, k in zip(times, sizes):
            paths = [runs(out, f"d2-{placement}-k{k}", seed)[0] for seed in SEEDS]
            spent = [seconds(path) for path in paths]
            line.append(f"{num(median(spent), 1)} ({span(spent, 1)})")
            sets.append([result_of(g) for path in paths for g in individuals(path)])
        if len({len(results) for results in sets}) != 1:
            raise ValueError(f"different number of genomes across K for {placement}")
        same = [len(set(results)) == 1 for results in zip(*sets)]
        unchanged.append([placement, f"{sum(same)} / {len(same)}"])
    return "\n".join([
        table("D2: süre, saniye: ortanca (en az–en çok)", ["K", *PLACEMENTS], times),
        table("D2: K'nin sonuca etkisi", ["Yerleşim", "Bütün K'lerde satırı aynı kalan genom"], unchanged)])


def d3(out):
    copies = {placement: read(out, f"d3-ref-{placement}") for placement in PLACEMENTS}
    reference = [[label, exact(g["dx"]), exact(g["fitness"])] for label, g in (
        ("tek başına", read(out, "d3-ref-solo")[0]), ("aralık 0", copies["lanes0"][0]),
        ("ayrı sahne", copies["scenes"][0]), ("şerit 0", copies["lanes20"][0]),
        ("şerit 7", copies["lanes20"][7]))]
    distinct = [[placement, len({result_of(g) for g in genomes})] for placement, genomes in copies.items()]

    placements = []
    for placement in ("lanes20", "scenes"):
        for seed in SEEDS:
            c = compare(read(out, "d2-lanes0-k100", seed), read(out, f"d2-{placement}-k100", seed))
            placements.append([placement, seed, num(c["rho"]), num(100 * c["top"], 1), c["changed"],
                               num(c["median"]), num(c["max"])])

    pairs = []
    for seed in SEEDS:
        a, b = runs(out, "d3-evo", seed, count=2)
        best = [{file.name: file.read_bytes() for file in (run / "best").iterdir()} for run in (a, b)]
        # The last column of generations.csv is the wall-clock time, which is never equal.
        stats = [[line.rsplit(b",", 1)[0] for line in (run / "generations.csv").read_bytes().split(b"\n")]
                 for run in (a, b)]
        equal = [(a / "individuals.csv").read_bytes() == (b / "individuals.csv").read_bytes(),
                 best[0] == best[1], stats[0] == stats[1]]
        pairs.append([seed, *("evet" if same else "hayır" for same in equal),
                      f"{num(seconds(a), 1)} / {num(seconds(b), 1)}"])
    return "\n".join([
        table("D3: referans yaratık", ["Koşul", "Δx", "Fitness"], reference),
        table("D3: 100 kopyanın farklı sonuç sayısı", ["Yerleşim", "Farklı sonuç"], distinct),
        table("D3: rastgele genomlar, aralık 0'a karşı (K = 100)",
              ["Yerleşim", "Tohum", "ρ", "En iyi %10 ortak (%)", "Sonucu değişen",
               "Fitness farkı, ortanca", "Fitness farkı, en çok"], placements),
        table("D3: aynı tohumla iki evrim koşusu",
              ["Tohum", "individuals.csv aynı", "best/ aynı", "generations.csv aynı (süre hariç)",
               "10 nesil (s)"], pairs)])


def main():
    parser = argparse.ArgumentParser(description="Print the D1-D3 result tables.")
    parser.add_argument("set", choices=("d1", "d2", "d3"))
    parser.add_argument("--out", type=Path, default=OUT)
    args = parser.parse_args()
    # A redirected Windows stdout defaults to the ANSI code page, which has no ρ.
    sys.stdout.reconfigure(encoding="utf-8")
    print({"d1": d1, "d2": d2, "d3": d3}[args.set](args.out), end="")


if __name__ == "__main__":
    main()
