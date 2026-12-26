"""Draw the D2 timing chart, the fitness curves and population stages of evolution runs, and
frames of replay videos into docs/grafikler.

Usage: python tools/grafik.py d2
       python tools/grafik.py evrim RUN_DIRECTORY [...]
       python tools/grafik.py asama RUN_DIRECTORY [...]
       python tools/grafik.py kareler VIDEO [...] --ad NAME
"""
import argparse
import contextlib
import json
import shutil
import tempfile
from pathlib import Path
from statistics import median

import cv2
from matplotlib.figure import Figure
from matplotlib.ticker import FuncFormatter, MaxNLocator

from deney import OUT, PLACEMENTS, ROOT, SEEDS, configs
from ozet import individuals, num, rows, runs, seconds, stage

CHARTS = ROOT / "docs" / "grafikler"
COLORS = ("#257de0", "#f47230", "#00b894", "#7820b6", "#931a1a")
INK, MUTED, GRID, AXIS = "#191919", "#666666", "#e7e7e7", "#c2c2c2"
NAMES = {"lanes20": "Şerit, 20 m", "lanes0": "Aralık 0", "scenes": "Ayrı sahneler"}
# The figure is designed at 960 x 540 pixels and saved at twice that, 200 dpi.
SIZE, DPI = (9.6, 5.4), 200
PX = 72 / 100
LINE = 2 * PX
NFR_SECONDS = 60
# Population stages, bottom area first: walking stands out, fallen recedes.
STAGES = {"yürüyen": COLORS[0], "kayan": COLORS[1], "duran": MUTED, "devrik": AXIS}
FRAME_SECONDS = (1, 3, 5, 8, 11, 14)
# Half of the player's 1280 x 720 would leave a three-row PNG well over 1 MB.
FRAME_SIZE = (320, 180)


def figure():
    return Figure(figsize=SIZE, dpi=DPI, layout="constrained", facecolor="white")


def style(axes):
    axes.grid(axis="y", color=GRID, linewidth=PX)
    axes.set_axisbelow(True)
    axes.spines[["top", "right"]].set_visible(False)
    axes.spines[["left", "bottom"]].set_color(AXIS)
    axes.tick_params(color=AXIS, labelcolor=MUTED)
    axes.xaxis.label.set_color(INK)
    axes.yaxis.label.set_color(INK)
    axes.yaxis.set_major_formatter(FuncFormatter(lambda value, _: f"{value:g}".replace(".", ",")))


def legend(fig, handles, labels):
    fig.legend(handles, labels, loc="outside upper center", ncols=len(labels), frameon=False, labelcolor=INK)


def d2(out):
    sizes = sorted({config["sim"]["group_size"] for config in configs("d2", 0)})
    fig = figure()
    axes = fig.subplots()
    style(axes)
    ends = []
    for placement, color in zip(PLACEMENTS, COLORS):
        spent = [[seconds(runs(out, f"d2-{placement}-k{k}", seed)[0]) for seed in SEEDS] for k in sizes]
        middle = [median(values) for values in spent]
        axes.errorbar(sizes, middle, label=NAMES[placement], color=color, linewidth=LINE,
                      marker="o", markersize=8 * PX, elinewidth=PX, capsize=3 * PX,
                      yerr=[[m - min(v) for m, v in zip(middle, spent)],
                            [max(v) - m for m, v in zip(middle, spent)]])
        ends.append((middle[-1], placement))

    top = max(NFR_SECONDS, max(bar.get_ydata().max() for c in axes.containers for bar in c.lines[1])) * 1.1
    axes.set_ylim(0, top)
    # Room on the right for the name and value of each line end.
    axes.set_xlim(0, sizes[-1] * 1.3)
    axes.set_xticks(sizes)
    axes.spines["bottom"].set_bounds(0, sizes[-1])
    axes.set_xlabel("Grup büyüklüğü K")
    axes.set_ylabel("100 yaratığın değerlendirme süresi (s)")
    axes.axhline(NFR_SECONDS, color=MUTED, linewidth=PX, linestyle="--")
    axes.annotate(f"NFR-08 sınırı: {NFR_SECONDS} s", (sizes[-1] / 2, NFR_SECONDS), (0, 4),
                  textcoords="offset points", ha="center", color=MUTED)
    # Labels of close line ends are pushed apart, lowest first.
    placed = -top
    for value, placement in sorted(ends):
        placed = max(value, placed + top * 0.05)
        axes.annotate(f"{NAMES[placement]}: {num(value, 1)} s", (sizes[-1], placed), (10, 0),
                      textcoords="offset points", va="center", color=INK)
    legend(fig, *axes.get_legend_handles_labels())
    return fig


def experiment_of(run):
    config = json.loads((Path(run) / "config.json").read_text(encoding="utf-8"))
    return config["id"], config["seed"]


def seeded(runs):
    """(id, seed, path) of runs of one experiment, one per seed, in seed order."""
    found = sorted((*experiment_of(run), Path(run)) for run in runs)
    if len({id for id, _, _ in found}) != 1:
        raise ValueError("the runs must be of one experiment id")
    if len({seed for _, seed, _ in found}) != len(found):
        raise ValueError("a seed is given twice")
    return found


def evrim(runs):
    found = seeded(runs)
    fig = figure()
    panels = fig.subplots(1, 2, sharey=True)
    for axes, column, title in zip(panels, ("best", "mean"), ("En iyi birey", "Popülasyon ortalaması")):
        style(axes)
        axes.set_title(title, color=INK)
        axes.set_xlabel("Nesil")
        axes.xaxis.set_major_locator(MaxNLocator(integer=True))
        for _, seed, run in found:
            data = rows(run / "generations.csv")
            # shortcut: five colours, so seeds 1 and 6 share one; add colours when a set has more seeds.
            axes.plot([int(row["generation"]) for row in data], [float(row[column]) for row in data],
                      color=COLORS[(seed - 1) % len(COLORS)], label=f"Tohum {seed}", linewidth=LINE,
                      # A line of one point is invisible.
                      marker="o" if len(data) == 1 else None, markersize=8 * PX)
    panels[0].set_ylabel("Fitness")
    legend(fig, *panels[0].get_legend_handles_labels())
    return fig


def asama(runs):
    found = seeded(runs)
    fig = figure()
    panels = fig.subplots(1, len(found), sharey=True, squeeze=False)[0]
    size = 0
    for axes, (_, seed, run) in zip(panels, found):
        generations = {}
        for row in individuals(run):
            generations.setdefault(row["generation"], []).append(stage(row))
        x = sorted(generations)
        counts = [[generations[g].count(name) for g in x] for name in STAGES]
        size = max(size, *(len(stages) for stages in generations.values()))
        # An area of one point has no width.
        if len(x) == 1:
            x, counts = [x[0] - 0.4, x[0] + 0.4], [values * 2 for values in counts]
        style(axes)
        areas = axes.stackplot(x, counts, colors=list(STAGES.values()),
                               labels=[name.capitalize() for name in STAGES],
                               edgecolor="white", linewidth=PX)
        axes.set_xlim(x[0], x[-1])
        axes.set_title(f"Tohum {seed}", color=INK)
        axes.set_xlabel("Nesil")
        axes.xaxis.set_major_locator(MaxNLocator(integer=True, min_n_ticks=1))
    panels[0].set_ylim(0, size)
    panels[0].set_ylabel("Birey sayısı")
    legend(fig, areas, [area.get_label() for area in areas])
    return fig


def frames_of(video):
    """The frames of a video at FRAME_SECONDS, scaled down, in RGB; none after its end."""
    video = Path(video).resolve()
    # cv2 reads paths as ANSI, so it gets a relative ASCII name of a copy.
    copy = "video" + video.suffix
    with tempfile.TemporaryDirectory() as folder, contextlib.chdir(folder):
        try:
            shutil.copyfile(video, copy)
        except OSError as error:
            raise RuntimeError(f"cannot open {video}: {error}") from error
        capture = cv2.VideoCapture(copy)
        try:
            if not capture.isOpened():
                raise RuntimeError(f"cannot open {video}")
            fps = capture.get(cv2.CAP_PROP_FPS)
            frames, number = [], -1
            for second in FRAME_SECONDS:
                # Frame 0 is taken one frame interval after the start, so second t is frame t * fps - 1.
                # Read in order: seeking by frame number is not exact in compressed video.
                while number < round(second * fps) - 1:
                    if not capture.grab():
                        # The replay of an individual that was stopped early.
                        return frames
                    number += 1
                ok, frame = capture.retrieve()
                if not ok:
                    raise RuntimeError(f"cannot read second {second} of {video}")
                frame = cv2.resize(frame, FRAME_SIZE, interpolation=cv2.INTER_AREA)
                frames.append(cv2.cvtColor(frame, cv2.COLOR_BGR2RGB))
        finally:
            capture.release()
    return frames


def kareler(videos):
    fig = figure()
    fig.set_size_inches(12, 0.4 + 0.95 * len(videos))
    grid = fig.subplots(len(videos), len(FRAME_SECONDS), squeeze=False)
    for line, video in zip(grid, videos):
        for axes in line:
            axes.set_xticks([])
            axes.set_yticks([])
            axes.spines[:].set_visible(False)
        for axes, frame in zip(line, frames_of(video)):
            axes.imshow(frame)
        line[0].set_ylabel(Path(video).stem, rotation=0, ha="right", va="center", color=INK, fontsize=8)
    for axes, second in zip(grid[0], FRAME_SECONDS):
        axes.set_title(f"{second} s", color=INK)
    return fig


def main():
    parser = argparse.ArgumentParser(description="Draw the D2 chart, the charts of runs or video frames.")
    charts = parser.add_subparsers(dest="chart", required=True)
    charts.add_parser("d2")
    for chart in ("evrim", "asama"):
        charts.add_parser(chart).add_argument("runs", nargs="+", type=Path, metavar="RUN_DIRECTORY")
    frames = charts.add_parser("kareler")
    frames.add_argument("videos", nargs="+", type=Path, metavar="VIDEO")
    frames.add_argument("--ad", required=True, help="name of the PNG, without .png")
    args = parser.parse_args()
    if args.chart == "d2":
        fig, name = d2(OUT), "d2-sure.png"
    elif args.chart == "kareler":
        fig, name = kareler(args.videos), f"{args.ad}.png"
    else:
        draw = evrim if args.chart == "evrim" else asama
        fig, name = draw(args.runs), f"{experiment_of(args.runs[0])[0]}-{args.chart}.png"
    CHARTS.mkdir(parents=True, exist_ok=True)
    fig.savefig(CHARTS / name)
    print((CHARTS / name).relative_to(ROOT).as_posix())


if __name__ == "__main__":
    main()
