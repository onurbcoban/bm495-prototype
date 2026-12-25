import tempfile
import unittest
from pathlib import Path
from unittest import mock

import cv2
import numpy as np

import video


def write_frames(directory, count):
    directory.mkdir(parents=True, exist_ok=True)
    # Written last to first, so that the order in the video can only come from the names.
    for i in reversed(range(count)):
        cv2.imwrite(str(directory / f"frame_{i:04d}.png"), np.full((720, 1280, 3), i * 25, np.uint8))


class VideoTest(unittest.TestCase):
    def setUp(self):
        directory = tempfile.TemporaryDirectory()
        self.addCleanup(directory.cleanup)
        self.root = Path(directory.name)

    def read(self, path):
        capture = cv2.VideoCapture(str(path))
        self.addCleanup(capture.release)
        frames = []
        while True:
            ok, frame = capture.read()
            if not ok:
                return capture.get(cv2.CAP_PROP_FPS), frames
            frames.append(frame)

    def test_encode_keeps_count_size_rate_and_name_order(self):
        write_frames(self.root / "frames", 10)
        video.encode(self.root / "frames", self.root / "out" / "a.mp4")
        fps, frames = self.read(self.root / "out" / "a.mp4")
        self.assertEqual(len(frames), 10)
        self.assertEqual(frames[0].shape, (720, 1280, 3))
        self.assertAlmostEqual(fps, 25, places=2)
        self.assertLess(frames[0].mean(), 30)
        self.assertGreater(frames[-1].mean(), 180)

    def test_encode_rejects_a_directory_without_frames(self):
        with self.assertRaises(ValueError):
            video.encode(self.root, self.root / "a.mp4")

    def test_render_runs_the_player_with_graphics_and_encodes_its_frames(self):
        genome = self.root / "d3-evo_s1" / "best" / "gen_0009.json"
        commands = []

        def player(command, log):
            commands.append(command)
            write_frames(Path(command[command.index("-frames") + 1]), 10)

        with mock.patch.object(video, "call", player), mock.patch.object(video, "VIDEOS", self.root / "videos"):
            target = video.render(genome)

        self.assertEqual(target, self.root / "videos" / "d3-evo_s1_gen_0009.mp4")
        self.assertEqual(len(self.read(target)[1]), 10)
        command, = commands
        self.assertEqual(command[0], video.PLAYER)
        self.assertIn("-batchmode", command)
        self.assertNotIn("-nographics", command)
        self.assertEqual(command[command.index("-replay") + 1], genome.resolve())
        self.assertEqual(command[command.index("-config") + 1], genome.resolve().parent.parent / "config.json")


if __name__ == "__main__":
    unittest.main()
