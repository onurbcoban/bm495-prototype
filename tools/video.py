"""Replay saved genomes in the player and encode the frames as MP4 videos.

Usage: python tools/video.py <genome.json> [<genome.json> ...]
"""
import argparse
import tempfile
from pathlib import Path

import cv2

from deney import PLAYER, PLAYER_LOG, ROOT, call

VIDEOS = ROOT / "experiments" / "videos"
# FrameRecorder.FrameRate in the player.
FRAME_RATE = 25


def encode(frames, target):
    """Write the PNG files of a directory, in name order, as an H.264 MP4."""
    paths = sorted(Path(frames).glob("*.png"))
    if not paths:
        raise ValueError(f"no frames in {frames}")
    target = Path(target)
    target.parent.mkdir(parents=True, exist_ok=True)
    # So that an old video cannot pass the check below.
    target.unlink(missing_ok=True)
    height, width = cv2.imread(str(paths[0])).shape[:2]
    writer = cv2.VideoWriter(str(target), cv2.CAP_MSMF, cv2.VideoWriter_fourcc(*"H264"),
                             FRAME_RATE, (width, height))
    try:
        if not writer.isOpened():
            raise RuntimeError(f"cannot open a video writer for {target}")
        for path in paths:
            writer.write(cv2.imread(str(path)))
    finally:
        writer.release()

    # OpenCV does not report write errors, so read the file back.
    capture = cv2.VideoCapture(str(target))
    count = 0
    while capture.grab():
        count += 1
    capture.release()
    if count != len(paths):
        raise RuntimeError(f"{target} has {count} frames, expected {len(paths)}")


def render(genome):
    """Replay <run>/best/<name>.json with the run's config and return the path of the video."""
    genome = Path(genome).resolve()
    run = genome.parent.parent
    target = VIDEOS / f"{run.name}_{genome.stem}.mp4"
    with tempfile.TemporaryDirectory() as frames:
        # No -nographics: the frames need a graphics device.
        call([PLAYER, "-batchmode", "-logFile", PLAYER_LOG, "-replay", genome,
              "-config", run / "config.json", "-frames", frames], PLAYER_LOG)
        encode(frames, target)
    return target


def main():
    parser = argparse.ArgumentParser(description="Replay saved genomes and encode them as MP4 videos.")
    parser.add_argument("genomes", nargs="+", metavar="genome.json")
    for genome in parser.parse_args().genomes:
        print(render(genome), flush=True)


if __name__ == "__main__":
    main()
