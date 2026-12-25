using System;
using System.IO;
using System.Text.RegularExpressions;
using Evo.Runner;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Evo.Sim.Tests
{
    public class CliTests : PhysicsTestBase
    {
        private const string Small =
            "{ \"id\": \"small\", \"seed\": 1, \"generations\": 1, \"population_size\": 6, " +
            "\"fitness\": { \"duration\": 1, \"warmup\": 0.2 }, \"early_stop\": { \"enabled\": false } }";

        private string _temp;
        private string _config;
        private string _out;

        [SetUp]
        public void SetUp()
        {
            _temp = Path.Combine(Path.GetTempPath(), "evo_cli_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_temp);
            _config = Path.Combine(_temp, "config.json");
            File.WriteAllText(_config, Small);
            _out = Path.Combine(_temp, "out");
        }

        [TearDown]
        public void TearDown() => Directory.Delete(_temp, true);

        private void AssertRejected(string message, params string[] args)
        {
            LogAssert.Expect(LogType.Exception, new Regex(message));

            Assert.AreEqual(1, Cli.Run(args));
            Assert.IsFalse(Directory.Exists(_out));
        }

        [Test]
        public void Runs_the_experiment_and_ignores_unity_arguments()
        {
            int code = Cli.Run(new[]
            {
                "CreatureEvo.exe", "-batchmode", "-config", _config, "-logFile", "x", "-out", _out
            });

            Assert.AreEqual(0, code);
            Assert.AreEqual(1, Directory.GetDirectories(_out).Length);
        }

        [Test]
        public void Replays_a_saved_genome()
        {
            Assert.AreEqual(0, Cli.Run(new[] { "-config", _config, "-out", _out }));
            string run = Directory.GetDirectories(_out)[0];
            string genome = Directory.GetFiles(Path.Combine(run, "best"), "*.json")[0];
            string frames = Path.Combine(_temp, "frames");

            int code = Cli.Run(new[] { "x.exe", "-batchmode", "-replay", genome, "-config", _config, "-frames", frames });

            Assert.AreEqual(0, code);
            Assert.AreEqual(25, Directory.GetFiles(frames, "*.png").Length);
        }

        [Test]
        public void Rejects_a_replay_without_a_frames_option() =>
            AssertRejected("Usage:", "-replay", "genome.json", "-config", _config);

        [Test]
        public void Rejects_a_missing_config_option() => AssertRejected("Usage:", "-out", _out);

        [Test]
        public void Rejects_a_missing_out_option() => AssertRejected("Usage:", "-config", _config);

        [Test]
        public void Rejects_config_without_a_value_at_the_end() => AssertRejected("Usage:", "-out", _out, "-config");

        [Test]
        public void Rejects_an_option_in_place_of_a_value() => AssertRejected("Usage:", "-config", "-out", _out);

        [Test]
        public void Rejects_a_config_file_that_does_not_exist() =>
            AssertRejected("FileNotFoundException", "-config", _config + ".missing", "-out", _out);

        [Test]
        public void Rejects_an_invalid_config()
        {
            File.WriteAllText(_config, Small.Replace("\"generations\": 1", "\"generations\": 0"));

            AssertRejected("generations", "-config", _config, "-out", _out);
        }
    }
}
