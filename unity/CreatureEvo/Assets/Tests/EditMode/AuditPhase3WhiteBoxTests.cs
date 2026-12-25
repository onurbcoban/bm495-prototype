using System;
using System.Globalization;
using System.IO;
using System.Linq;
using Evo.Core.Config;
using Evo.Core.Fitness;
using Evo.Core.GA;
using Evo.Core.Genomes;
using Evo.Core.IO;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace Evo.Core.Tests
{
    // Written after reading the implementation, to confirm or rule out suspected defects.
    public class AuditPhase3WhiteBoxTests
    {
        static ExperimentConfig Parse(string members) => ConfigLoader.Parse("{\"id\":\"a\"," + members + "}");

        [Test]
        public void LeadingZeroNeverSilentlyMeansAnotherNumber()
        {
            ulong seed;
            try { seed = Parse("\"seed\":010").Seed; }
            catch (ArgumentException) { return; }
            Assert.That(seed, Is.EqualTo(10UL));
        }

        [Test]
        public void AcceptedTimeStepGivesARunnableMeasurement()
        {
            ExperimentConfig c;
            try { c = Parse("\"sim\":{\"time_step\":1e-9}"); }
            catch (ArgumentException) { return; }
            // 1.5e10 steps do not fit an int; the run must not count as finished before its first step.
            Assert.That(new FitnessTracker(c.Fitness, c.Sim.TimeStep).Done, Is.False);
        }

        [Test]
        public void AcceptedWeightsGiveAFitnessTheGaAccepts()
        {
            ExperimentConfig c;
            try { c = Parse("\"population_size\":2,\"elite_count\":0,\"fitness\":{\"w_fallen\":1e40}"); }
            catch (ArgumentException) { return; }
            float fitness = WalkingFitness.Of(new Measurement { Dx = 1, FallenSeconds = 13 }, c.Fitness);
            var population = GeneticAlgorithm.CreatePopulation(c.Ga, c.Controller, c.NnHidden, new Rng(1));
            Assert.DoesNotThrow(() => GeneticAlgorithm.NextGeneration(population, new[] { fitness, 0f }, c.Ga, new Rng(2)));
        }

        [Test]
        public void EarlyStopOnTheWarmupStepIsRejected()
        {
            // warmup 2.005 s and early stop 2.015 s are both reached at step 101 (2.02 s), where Dx is 0 for everyone.
            string message = Assert.Throws<ArgumentException>(
                () => Parse("\"fitness\":{\"warmup\":2.005},\"early_stop\":{\"time\":2.015}")).Message;
            Assert.That(message, Does.StartWith("early_stop.time:"));
        }

        [Test]
        public void WarmupOnTheLastStepIsRejected()
        {
            // Both are reached at step 750, so nothing would be measured.
            string message = Assert.Throws<ArgumentException>(
                () => Parse("\"fitness\":{\"warmup\":14.995},\"early_stop\":{\"enabled\":false}")).Message;
            Assert.That(message, Does.StartWith("fitness.warmup:"));
        }

        [Test]
        public void WeightsThatReachTheInvalidScoreAreRejected()
        {
            // 15 s at a total weight of 66667 costs 1000005, more than the invalid score of -1e6.
            Assert.Throws<ArgumentException>(() => Parse("\"fitness\":{\"w_fallen\":33333.5,\"w_airborne\":33333.5}"));
            Assert.DoesNotThrow(() => Parse("\"fitness\":{\"w_fallen\":33333,\"w_airborne\":33333}"));
        }

        [TestCase("1e05", 1e05)]
        [TestCase("1E+05", 1e05)]
        [TestCase("1e-05", 1e-05)]
        [TestCase("0.05", 0.05)]
        [TestCase("0", 0)]
        [TestCase("10.05", 10.05)]
        public void ValidNumberFormsAreStillRead(string text, double expected) =>
            Assert.That(Parse("\"sim\":{\"damping\":" + text + "}").Sim.Damping, Is.EqualTo(expected));

        [Test]
        public void NumberLikeTextInsideStringsIsNotANumber() =>
            Assert.That(ConfigLoader.Parse("{\"id\":\"010\"}").Id, Is.EqualTo("010"));

        [Test]
        public void BadControllerTypeDoesNotHideErrorsElsewhere()
        {
            var o = JObject.Parse(GenomeFile.ToJson(GenomeFactory.Reference(), "a", 0, 1, 0));
            o["controller"]["type"] = "Sine";
            o["parts"][3]["size"][1] = 9;
            string message = Assert.Throws<ArgumentException>(() => GenomeFile.FromJson(o.ToString())).Message;
            Assert.That(message, Does.Contain("controller.type:"));
            Assert.That(message, Does.Contain("parts[3].size[1]:"));
        }

        [Test]
        public void EveryErrorStaysOnOneLine()
        {
            string message = Assert.Throws<ArgumentException>(() => Parse("\"a\\nb\":1")).Message;
            Assert.That(message.Split('\n').Length, Is.EqualTo(1));
        }

        [Test]
        public void TinyGenesRoundTripExactly()
        {
            var g = GenomeFactory.Random(ControllerKind.NeuralNet, 1, new Rng(3));
            var genes = g.GetControllerGenes();
            genes[1] = float.Epsilon;
            genes[2] = -1e-20f;
            genes[3] = 0.1f + 0.2f;
            genes[4] = 1.17549435e-38f;
            g.SetControllerGenes(genes);
            Assert.That(GenomeFile.FromJson(GenomeFile.ToJson(g, "a", 0, 1, 0)).GetControllerGenes(), Is.EqualTo(genes));
        }

        [Test]
        public void DuplicateFieldInsideAPartIsRejected()
        {
            string text = GenomeFile.ToJson(GenomeFactory.Reference(), "a", 0, 1, 0);
            string broken = text.Replace("\"id\": 3,", "\"id\": 3, \"id\": 3,");
            Assert.That(broken, Is.Not.EqualTo(text));
            Assert.Throws<ArgumentException>(() => GenomeFile.FromJson(broken));
        }

        [Test]
        public void CsvNumbersRoundTripForManyValues()
        {
            string root = Path.Combine(Path.GetTempPath(), "evo-audit3-" + Guid.NewGuid().ToString("N"));
            try
            {
                var rng = new Rng(77);
                const int n = 200;
                var population = Enumerable.Range(0, n).Select(_ => GenomeFactory.Reference()).ToArray();
                string dir = RunDirectory.Create(root, "a", 1, new DateTime(2026, 1, 1));
                using (var writer = new ResultWriter(dir, Parse("\"seed\":1"), "{}"))
                    for (int g = 0; g < 20; g++)
                    {
                        var m = Enumerable.Range(0, n).Select(_ => new Measurement
                        {
                            Dx = (double)rng.Range(-9, 9) / 3 + rng.Range(0, 1) * 1e-9, Horizontal = Math.Sqrt(rng.Range(0, 99)),
                            FallenSeconds = rng.NextInt(651) * 0.02, AirborneSeconds = rng.NextInt(651) * (double)0.02f
                        }).ToArray();
                        var fitness = Enumerable.Range(0, n).Select(_ => rng.Range(-20, 20) / 7).ToArray();
                        writer.WriteGeneration(g, population, m, fitness, 0);
                        string[][] rows = ReadShared(Path.Combine(dir, "individuals.csv")).Split('\n').Skip(1 + g * n).Take(n)
                            .Select(line => line.Split(',')).ToArray();
                        for (int i = 0; i < n; i++)
                        {
                            Assert.That(float.Parse(rows[i][2], CultureInfo.InvariantCulture), Is.EqualTo(fitness[i]));
                            Assert.That(Number(rows[i][3]), Is.EqualTo(m[i].Dx));
                            Assert.That(Number(rows[i][4]), Is.EqualTo(m[i].Horizontal));
                            Assert.That(Number(rows[i][5]), Is.EqualTo(m[i].FallenSeconds));
                            Assert.That(Number(rows[i][6]), Is.EqualTo(m[i].AirborneSeconds));
                        }
                    }
            }
            finally { if (Directory.Exists(root)) Directory.Delete(root, true); }
        }

        static double Number(string text) => double.Parse(text, CultureInfo.InvariantCulture);

        static string ReadShared(string path)
        {
            using (var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
            using (var reader = new StreamReader(stream)) return reader.ReadToEnd();
        }
    }
}
