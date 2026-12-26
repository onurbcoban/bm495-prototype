using System;
using System.Globalization;
using System.IO;
using System.Threading;
using Evo.Core.Config;
using Evo.Core.Fitness;
using Evo.Core.Genomes;
using Evo.Core.IO;
using NUnit.Framework;

namespace Evo.Core.Tests
{
    // Expected values are derived by hand from faz-08a1-denetim-sartnamesi.md, sections 2 and 4.
    public class AuditPhase8a1ScoreTests
    {
        private static Measurement Sample() => new Measurement
        {
            Dx = 3, Horizontal = 3.5, FallenSeconds = 1, AirborneSeconds = 2, TorsoSeconds = 4, Slip = 5,
            FootSteps = new[] { 6, 7, 8, 9 }, Steps = 750
        };

        [Test]
        public void Score_SubtractsEveryWeightedPenalty()
        {
            // 3 - 0.5*1 - 0.25*2 - 0.125*4 - 0.0625*5 = 1.1875
            var settings = new FitnessSettings
                { FallenWeight = 0.5, AirborneWeight = 0.25, TorsoWeight = 0.125, SlipWeight = 0.0625 };
            Assert.That(WalkingFitness.Of(Sample(), settings), Is.EqualTo(1.1875f));
        }

        [TestCase(1, 0, -2.5f)]     // 3 - 0.5 - 1 - 4
        [TestCase(0, 1, -3.5f)]     // 3 - 0.5 - 1 - 5
        public void Score_WeightsAreIndependent(double torso, double slip, float expected)
        {
            var settings = new FitnessSettings { TorsoWeight = torso, SlipWeight = slip };
            Assert.That(WalkingFitness.Of(Sample(), settings), Is.EqualTo(expected));
        }

        [Test]
        public void Score_OfAnInvalidIndividualIgnoresTheMeasures()
        {
            Measurement m = Sample();
            m.Invalid = true;
            Assert.That(WalkingFitness.Of(m, new FitnessSettings { TorsoWeight = 1, SlipWeight = 1 }), Is.EqualTo(-1e6f));
        }

        [Test]
        public void Score_WithZeroNewWeights_IsBitForBitTheOldFormula()
        {
            var random = new Random(8103);
            var settings = new FitnessSettings();
            for (int i = 0; i < 20000; i++)
            {
                var m = new Measurement
                {
                    Dx = (random.NextDouble() - 0.5) * 40, FallenSeconds = random.Next(651) * 0.02,
                    AirborneSeconds = random.Next(651) * 0.02, TorsoSeconds = random.NextDouble() * 13,
                    Slip = random.NextDouble() * 500
                };
                settings.FallenWeight = random.NextDouble();
                settings.AirborneWeight = random.NextDouble();
                float old = (float)(m.Dx - settings.FallenWeight * m.FallenSeconds - settings.AirborneWeight * m.AirborneSeconds);
                Assert.That(BitConverter.ToInt32(BitConverter.GetBytes(WalkingFitness.Of(m, settings)), 0),
                    Is.EqualTo(BitConverter.ToInt32(BitConverter.GetBytes(old), 0)), "sample " + i);
            }
        }

        private static ExperimentConfig Parse(string fitness) =>
            ConfigLoader.Parse("{\"id\": \"audit\", \"fitness\": {" + fitness + "}}");

        [Test]
        public void Config_NewWeightsDefaultToZeroAndAreRead()
        {
            FitnessSettings defaults = Parse("").Fitness;
            Assert.That(new[] { defaults.TorsoWeight, defaults.SlipWeight }, Is.EqualTo(new[] { 0.0, 0.0 }));
            FitnessSettings given = Parse("\"w_torso\": 0.25, \"w_slip\": 0.75").Fitness;
            Assert.That(new[] { given.TorsoWeight, given.SlipWeight }, Is.EqualTo(new[] { 0.25, 0.75 }));
            Assert.That(new[] { given.FallenWeight, given.AirborneWeight }, Is.EqualTo(new[] { 0.5, 0.5 }));
        }

        [Test]
        public void Config_RejectsWeightsThatAreNegativeOrNotFinite(
            [Values("w_torso", "w_slip")] string field,
            [Values("-0.001", "NaN", "Infinity", "-Infinity", "1e999")] string value)
        {
            Exception error = Assert.Catch(() => Parse($"\"{field}\": {value}"));
            Assert.That(error.Message, Does.Contain(field));
        }

        // duration 10: the weight sum must stay below 100000, and w_slip counts 450 times.
        [TestCase("\"w_torso\": 99999", true)]
        [TestCase("\"w_torso\": 100000", false)]
        [TestCase("\"w_slip\": 222", true)]             // 99900
        [TestCase("\"w_slip\": 223", false)]            // 100350
        [TestCase("\"w_torso\": 77499, \"w_slip\": 50", true)]      // 99999
        [TestCase("\"w_torso\": 77500, \"w_slip\": 50", false)]     // 100000 exactly
        [TestCase("\"w_fallen\": 25000, \"w_airborne\": 25000, \"w_torso\": 25000, \"w_slip\": 55", true)]   // 99750
        [TestCase("\"w_fallen\": 25000, \"w_airborne\": 25000, \"w_torso\": 25000, \"w_slip\": 56", false)]  // 100200
        public void Config_BoundsTheLargestPenalty(string weights, bool accepted)
        {
            string fitness = "\"duration\": 10, "
                + (weights.Contains("w_fallen") ? "" : "\"w_fallen\": 0, \"w_airborne\": 0, ") + weights;
            if (accepted)
                Assert.DoesNotThrow(() => Parse(fitness));
            else
                Assert.Catch(() => Parse(fitness));
        }

        [Test]
        public void IndividualsFile_HasTheNewColumnsInOrder_InAnyCulture()
        {
            CultureInfo culture = Thread.CurrentThread.CurrentCulture;
            string directory = Path.Combine(Path.GetTempPath(), "audit8a1-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(directory);
            try
            {
                Thread.CurrentThread.CurrentCulture = new CultureInfo("tr-TR");
                const string json = "{\"id\": \"audit\"}";
                Measurement early = Sample();
                early.StoppedEarly = true;
                early.Slip = 0.125;
                early.TorsoSeconds = 0.0625;
                early.Steps = 250;
                Genome genome = GenomeFactory.Reference();
                using (var writer = new ResultWriter(directory, ConfigLoader.Parse(json), json))
                    writer.WriteGeneration(3, new[] { genome, genome, genome },
                        new[] { Sample(), early, new Measurement { Invalid = true, Steps = 12 } },
                        new[] { 1.5f, -0.25f, -1e6f }, 0.5);
                string[] lines = File.ReadAllLines(Path.Combine(directory, "individuals.csv"));
                Assert.That(lines, Has.Length.EqualTo(4));
                Assert.That(lines[0], Is.EqualTo("generation,index,fitness,dx,horizontal,t_fallen,t_airborne,"
                    + "t_torso,slip,foot_0,foot_1,foot_2,foot_3,invalid,early,steps"));
                Assert.That(lines[1], Is.EqualTo("3,0,1.5,3,3.5,1,2,4,5,6,7,8,9,0,0,750"));
                Assert.That(lines[2], Is.EqualTo("3,1,-0.25,3,3.5,1,2,0.0625,0.125,6,7,8,9,0,1,250"));
                Assert.That(lines[3], Is.EqualTo("3,2,-1000000,0,0,0,0,0,0,0,0,0,0,1,0,12"));
            }
            finally
            {
                Thread.CurrentThread.CurrentCulture = culture;
                Directory.Delete(directory, true);
            }
        }
    }
}
