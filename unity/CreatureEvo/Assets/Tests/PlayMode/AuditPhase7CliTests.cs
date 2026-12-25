using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Evo.Runner;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Evo.Sim.Tests
{
    public class AuditPhase7CliTests
    {
        private const string Config = "{\"id\": \"audit7c\", \"seed\": 2, \"generations\": 1, " +
            "\"population_size\": 4, \"early_stop\": {\"enabled\": false}, " +
            "\"fitness\": {\"duration\": 0.2, \"warmup\": 0.1}}";

        private string _root, _config, _genome, _frames;
        private readonly List<string> _log = new List<string>();

        [SetUp]
        public void SetUp()
        {
            _root = Path.Combine(Path.GetTempPath(), "audit7c-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_root);
            _config = Path.Combine(_root, "config.json");
            File.WriteAllText(_config, Config);
            string run = ExperimentRunner.Run(Config, Path.Combine(_root, "made"));
            _genome = Path.Combine(run, "best", "gen_0000.json");
            _frames = Path.Combine(_root, "frames");
            _log.Clear();
            Application.logMessageReceived += Remember;
        }

        [TearDown]
        public void TearDown()
        {
            Application.logMessageReceived -= Remember;
            Directory.Delete(_root, true);
        }

        private void Remember(string message, string stack, LogType type) => _log.Add(message);

        [Test]
        public void ReplayWritesThePicturesAndReturnsZero()
        {
            int code = Cli.Run(new[]
            {
                "CreatureEvo.exe", "-batchmode", "-logFile", "x.log", "-screen-width", "100",
                "-replay", _genome, "-config", _config, "-frames", _frames, "-force-d3d11"
            });

            Assert.AreEqual(0, code);
            Assert.AreEqual(5, Directory.GetFiles(_frames, "frame_*.png").Length);
        }

        [Test]
        public void TheOrderOfTheOptionsDoesNotMatter()
        {
            Assert.AreEqual(0, Cli.Run(new[] { "-frames", _frames, "-config", _config, "-replay", _genome }));
            Assert.AreEqual(5, Directory.GetFiles(_frames).Length);
        }

        [Test]
        public void ExperimentStillRunsWithoutReplay()
        {
            string output = Path.Combine(_root, "out");

            Assert.AreEqual(0, Cli.Run(new[] { "-batchmode", "-nographics", "-config", _config, "-out", output }));

            Assert.AreEqual(1, Directory.GetDirectories(output).Length);
        }

        [Test]
        public void AMissingReplayOptionShowsTheUsageAndReturnsOne()
        {
            LogAssert.ignoreFailingMessages = true;
            var cases = new[]
            {
                new[] { "-replay", _genome, "-config", _config },
                new[] { "-replay", _genome, "-frames", _frames },
                new[] { "-replay", _genome, "-config", _config, "-frames" },
                new[] { "-config", _config, "-frames", _frames, "-replay" },
                new[] { "-replay" },
            };
            foreach (string[] args in cases)
            {
                _log.Clear();
                Assert.AreEqual(1, Cli.Run(args), string.Join(" ", args));
                string log = string.Join("\n", _log);
                StringAssert.Contains("-replay", log);
                StringAssert.Contains("-frames", log);
                StringAssert.Contains("-config", log);
                Assert.IsFalse(Directory.Exists(_frames), string.Join(" ", args));
            }
        }

        [Test]
        public void AMissingExperimentOptionStillReturnsOne()
        {
            LogAssert.ignoreFailingMessages = true;
            Assert.AreEqual(1, Cli.Run(new[] { "-config", _config }));
            StringAssert.Contains("-out", string.Join("\n", _log));
        }

        [Test]
        public void ReplayErrorsReturnOneAndAreLogged()
        {
            LogAssert.ignoreFailingMessages = true;
            string wrong = Path.Combine(_root, "wrong.json");
            File.WriteAllText(wrong,
                Regex.Replace(File.ReadAllText(_genome), "\"fitness\":\\s*[^,]+,", "\"fitness\": 99.5,"));

            Assert.AreEqual(1, Cli.Run(new[] { "-replay", wrong, "-config", _config, "-frames", _frames }));
            StringAssert.Contains("99.5", string.Join("\n", _log));

            _log.Clear();
            string missing = Path.Combine(_root, "nothing.json");
            Assert.AreEqual(1, Cli.Run(
                new[] { "-replay", missing, "-config", _config, "-frames", Path.Combine(_root, "f2") }));
            Assert.IsTrue(_log.Any(l => l.Contains("nothing.json")));
            Assert.IsFalse(Directory.Exists(Path.Combine(_root, "f2")));

            Assert.AreEqual(1, Cli.Run(new[] { "-replay", _genome, "-config", _config, "-frames", _root }));
        }
    }
}
