"""Build the player and run the D1-D3, K-39 and K-42 experiments, one process per config.

Usage: python tools/deney.py d1
       python tools/deney.py {d2,d3,k39,k42} --solver-iterations N
"""
import argparse
import json
import subprocess
import sys
import tempfile
import time
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent
UNITY = Path("C:/Users/onurb/Desktop/Unity/6000.6.12f1/Editor/Unity.exe")
PLAYER = ROOT / "Builds" / "CreatureEvo.exe"
OUT = ROOT / "experiments" / "out"
LOGS = ROOT / "TestResults"
BUILD_LOG = LOGS / "build.log"
PLAYER_LOG = LOGS / "player.log"

SEEDS = (1, 2, 3)
# The "sim" fields of each placement. Values are written even when they equal the code's defaults,
# so that changing a default cannot change what an experiment id stands for.
PLACEMENTS = {"lanes20": {"placement": "lanes", "lane_spacing": 20},
              "lanes0": {"placement": "lanes", "lane_spacing": 0},
              "scenes": {"placement": "scenes"}}

# The (w_torso, w_slip) of each candidate walking score (K-39), simplest first.
K39_WEIGHTS = {"k39-base": (0, 0), "k39-torso": (0.5, 0), "k39-slip": (0, 0.5), "k39-both": (0.5, 0.5)}
# The two scores of K-39 that are tried again over more generations (K-42).
K42_WEIGHTS = {"k42-torso": (0.5, 0), "k42-both": (0.5, 0.5)}


def experiment(name, placement, iterations, seed=1, group_size=100, population_size=100,
               generations=1, early_stop=False, start_from_reference=False, **fields):
    return {"id": name, "seed": seed, "generations": generations, "population_size": population_size,
            "start_from_reference": start_from_reference, "early_stop": {"enabled": early_stop},
            "sim": {**PLACEMENTS[placement], "group_size": group_size, "solver_iterations": iterations},
            **fields}


def configs(name, solver_iterations=None):
    """Return the experiment configs of a set, in run order. d1 sweeps the iterations itself."""
    result = []
    if name == "d1":
        # 255 is Unity's maximum: the reference that the smaller counts are compared with.
        for n in (6, 12, 30, 60, 255):
            # Copies of the reference need separate lanes: at spacing 0 they would all give the same result.
            result.append(experiment(f"d1-ref-it{n}", "lanes20", n, start_from_reference=True))
            result += [experiment(f"d1-rnd-it{n}", "lanes0", n, seed, population_size=1000) for seed in SEEDS]
            # The same genomes as seed 1 above: how much a change of position alone changes the results.
            result.append(experiment(f"d1-lane-it{n}", "lanes20", n, population_size=1000))
    elif name == "d2":
        for placement in PLACEMENTS:
            for k in (1, 10, 25, 50, 100):
                result += [experiment(f"d2-{placement}-k{k}", placement, solver_iterations, seed, group_size=k)
                           for seed in SEEDS]
    elif name == "d3":
        result += [experiment(f"d3-ref-{placement}", placement, solver_iterations, start_from_reference=True)
                   for placement in PLACEMENTS]
        result.append(experiment("d3-ref-solo", "lanes0", solver_iterations, start_from_reference=True,
                                 population_size=1, elite_count=0))
        # Each seed twice: the pairs must give identical results.
        result += [experiment("d3-evo", "lanes0", solver_iterations, seed, generations=10, early_stop=True)
                   for seed in SEEDS for _ in range(2)]
    elif name in ("k39", "k42"):
        # d3-evo with only the fitness weights changed, and for k42 the number of generations.
        weights, generations = (K39_WEIGHTS, 10) if name == "k39" else (K42_WEIGHTS, 100)
        result += [experiment(id, "lanes0", solver_iterations, seed, generations=generations, early_stop=True,
                              fitness={"w_fallen": 0.5, "w_airborne": 0.5, "w_torso": torso, "w_slip": slip})
                   for id, (torso, slip) in weights.items() for seed in SEEDS]
    else:
        raise ValueError(f"unknown set: {name}")
    return result


def call(command, log):
    code = subprocess.run([str(part) for part in command]).returncode
    if code != 0:
        print(f"Failed with exit code {code}, see {log}", file=sys.stderr)
        # A crash code can be negative or huge; keep the script's own exit status a plain 1.
        sys.exit(1)


def build():
    LOGS.mkdir(exist_ok=True)
    call([UNITY, "-batchmode", "-quit", "-projectPath", ROOT / "unity" / "CreatureEvo",
          "-buildWindows64Player", PLAYER, "-logFile", BUILD_LOG], BUILD_LOG)


def run(experiments, out=OUT):
    with tempfile.TemporaryDirectory() as directory:
        for number, config in enumerate(experiments, 1):
            path = Path(directory) / "config.json"
            path.write_text(json.dumps(config), encoding="utf-8")
            label = f"[{number}/{len(experiments)}] {config['id']} seed {config['seed']}"
            print(label, flush=True)
            start = time.perf_counter()
            call([PLAYER, "-batchmode", "-nographics", "-logFile", PLAYER_LOG,
                  "-config", path, "-out", out], PLAYER_LOG)
            print(f"{label}: {time.perf_counter() - start:.1f} s", flush=True)


def main():
    parser = argparse.ArgumentParser(description="Build the player and run the D1-D3, K-39 and K-42 experiments.")
    parser.add_argument("set", choices=("d1", "d2", "d3", "k39", "k42"))
    parser.add_argument("--solver-iterations", type=int, metavar="N", help="required for d2, d3, k39 and k42")
    args = parser.parse_args()
    if args.set == "d1" and args.solver_iterations is not None:
        parser.error("--solver-iterations does not apply to d1, which sweeps it")
    if args.set != "d1" and args.solver_iterations is None:
        parser.error(f"--solver-iterations is required for {args.set}")

    print("Building the player", flush=True)
    build()
    run(configs(args.set, args.solver_iterations))


if __name__ == "__main__":
    main()
