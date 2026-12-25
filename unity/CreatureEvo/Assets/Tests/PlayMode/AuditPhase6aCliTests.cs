using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Evo.Runner;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Evo.Sim.Tests
{
    // Expected values come from the phase 6a specification, section 4, and "Headless" in section 4.2 of the design.
    public class AuditPhase6aCliTests
    {
        const string Valid = "{\"id\":\"cli\",\"seed\":3,\"population_size\":3,\"generations\":2," +
            "\"fitness\":{\"duration\":0.5,\"warmup\":0.1},\"early_stop\":{\"enabled\":false}}";

        SimulationMode _mode;
        string _dir, _config, _out;
        readonly List<string> _errors = new List<string>();

        [SetUp]
        public void SetUp()
        {
            _mode = Physics.simulationMode;
            Physics.simulationMode = SimulationMode.Script;
            _dir = Path.Combine(Path.GetTempPath(), "evo-audit6a-cli-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_dir);
            _config = Path.Combine(_dir, "config.json");
            _out = Path.Combine(_dir, "out");
            File.WriteAllText(_config, Valid);
            _errors.Clear();
            Application.logMessageReceived += OnLog;
        }

        [TearDown]
        public void TearDown()
        {
            Application.logMessageReceived -= OnLog;
            Physics.simulationMode = _mode;
            Directory.Delete(_dir, true);
        }

        void OnLog(string message, string stackTrace, LogType type)
        {
            if (type == LogType.Error || type == LogType.Exception) _errors.Add(message);
        }

        void AssertFails(params string[] args)
        {
            // The framework resets this flag after SetUp, so it is set here; the log itself is asserted below.
            LogAssert.ignoreFailingMessages = true;
            int exitCode = Cli.Run(args);
            LogAssert.ignoreFailingMessages = false;
            Assert.That(exitCode, Is.EqualTo(1));
            Assert.That(_errors, Is.Not.Empty, "nothing was logged");
            Assert.That(Directory.Exists(_out), Is.False, "the output directory was created");
        }

        [Test]
        public void AFinishedExperimentReturnsZeroWithoutErrors()
        {
            Assert.That(Cli.Run(new[] { "-config", _config, "-out", _out }), Is.EqualTo(0));
            Assert.That(_errors, Is.Empty);
            string run = Directory.GetDirectories(_out).Single();
            StringAssert.StartsWith("cli_s3_", Path.GetFileName(run));
            Assert.That(File.ReadAllLines(Path.Combine(run, "generations.csv")).Count(l => l.Length > 0), Is.EqualTo(3));
        }

        [Test]
        public void OptionOrderAndUnityArgumentsDoNotMatter()
        {
            Assert.That(Cli.Run(new[] { "CreatureEvo.exe", "-batchmode", "-out", _out, "-nographics",
                "-logFile", "player.log", "-config", _config, "-unknown", "value" }), Is.EqualTo(0));
            Assert.That(Directory.GetDirectories(_out).Length, Is.EqualTo(1));
        }

        [Test] public void NoArgumentsFail() => AssertFails();

        [Test] public void MissingOutFails() => AssertFails("app.exe", "-config", _config);

        [Test] public void MissingConfigFails() => AssertFails("app.exe", "-out", _out);

        [Test] public void ConfigAtTheEndWithoutValueFails() => AssertFails("app.exe", "-out", _out, "-config");

        [Test] public void OutAtTheEndWithoutValueFails() => AssertFails("app.exe", "-config", _config, "-out");

        [Test] public void ConfigFollowedByAnOptionFails() => AssertFails("app.exe", "-config", "-out", _out);

        [Test] public void OutFollowedByAnOptionFails() => AssertFails("app.exe", "-out", "-config", _config);

        [Test] public void OutFollowedByAUnityOptionFails() => AssertFails("-config", _config, "-out", "-batchmode");

        [Test] public void AnEmptyConfigValueFails() => AssertFails("-config", "", "-out", _out);

        [Test] public void AnUnreadableFileFails() =>
            AssertFails("-config", Path.Combine(_dir, "missing.json"), "-out", _out);

        [Test] public void ADirectoryAsConfigFails() => AssertFails("-config", _dir, "-out", _out);

        [TestCase("{")]
        [TestCase("")]
        [TestCase("{\"id\":\"a\",\"bogus\":1}")]
        [TestCase("{\"id\":\"a\",\"generations\":0}")]
        public void AnInvalidConfigFails(string json)
        {
            File.WriteAllText(_config, json);
            AssertFails("-config", _config, "-out", _out);
        }

        [Test]
        public void TheErrorNamesTheConfigFields()
        {
            File.WriteAllText(_config, "{\"id\":\"a\",\"bogus\":1,\"sim\":{\"lane_spacing\":-1}}");
            AssertFails("-config", _config, "-out", _out);
            string all = string.Join("\n", _errors);
            StringAssert.Contains("bogus", all);
            StringAssert.Contains("sim.lane_spacing", all);
        }

        [Test]
        public void AnOutputPathThatIsAFileFails()
        {
            File.WriteAllText(_out, "in the way");
            AssertFails("-config", _config, "-out", _out);
            Assert.That(File.ReadAllText(_out), Is.EqualTo("in the way"));
        }

        [Test]
        public void ARunCanFollowAFailedOne()
        {
            AssertFails("-config", _config);
            _errors.Clear();
            Assert.That(Cli.Run(new[] { "-config", _config, "-out", _out }), Is.EqualTo(0));
            Assert.That(_errors, Is.Empty);
        }
    }
}
