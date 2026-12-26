using System;
using System.Globalization;
using System.IO;
using Evo.Core.IO;
using Evo.Runner;
using NUnit.Framework;

namespace Evo.Sim.Tests
{
    // faz-08a1-denetim-sartnamesi.md, sections 2, 3 and 4: the score in the files, repeat runs and replay.
    public class AuditPhase8a1RunTests
    {
        private const string Config = "{\"id\": \"audit8a1\", \"seed\": 5, \"generations\": 2, \"population_size\": 8, "
            + "\"fitness\": {\"duration\": 6, \"warmup\": 1, \"w_fallen\": 0.5, \"w_airborne\": 0.25, "
            + "\"w_torso\": 0.75, \"w_slip\": 0.375}, \"early_stop\": {\"enabled\": true, \"time\": 3}}";

        private string _root;

        [SetUp]
        public void SetUp() => _root = Path.Combine(Path.GetTempPath(), "audit8a1-" + Guid.NewGuid().ToString("N"));

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(_root))
                Directory.Delete(_root, true);
        }

        [Test]
        public void Run_ScoresRepeatsAndReplaysWithTheNewWeights()
        {
            string first = ExperimentRunner.Run(Config, Path.Combine(_root, "a"));
            string second = ExperimentRunner.Run(Config, Path.Combine(_root, "b"));
            Assert.That(File.ReadAllBytes(Path.Combine(second, "individuals.csv")),
                Is.EqualTo(File.ReadAllBytes(Path.Combine(first, "individuals.csv"))));

            string[] lines = File.ReadAllLines(Path.Combine(first, "individuals.csv"));
            Assert.That(lines, Has.Length.EqualTo(17));
            string[] names = lines[0].Split(',');
            double Value(string[] row, string name) =>
                double.Parse(row[Array.IndexOf(names, name)], CultureInfo.InvariantCulture);
            int slipping = 0;
            for (int i = 1; i < lines.Length; i++)
            {
                string[] row = lines[i].Split(',');
                double expected = Value(row, "invalid") == 1 ? -1e6 : Value(row, "dx") - 0.5 * Value(row, "t_fallen")
                    - 0.25 * Value(row, "t_airborne") - 0.75 * Value(row, "t_torso") - 0.375 * Value(row, "slip");
                Assert.That(Value(row, "fitness"), Is.EqualTo(expected).Within(1e-5 + Math.Abs(expected) * 1e-6), lines[i]);
                if (Value(row, "slip") > 0)
                    slipping++;
            }
            Assert.That(slipping, Is.GreaterThan(4));

            for (int generation = 0; generation < 2; generation++)
            {
                string genome = File.ReadAllText(Path.Combine(first, "best", $"gen_{generation:D4}.json"));
                GenomeFile.FromJson(genome, out float stored);
                float replayed = Replay.Run(genome, Config, Path.Combine(_root, "frames" + generation));
                Assert.That(replayed, Is.EqualTo(stored));
            }
        }
    }
}
