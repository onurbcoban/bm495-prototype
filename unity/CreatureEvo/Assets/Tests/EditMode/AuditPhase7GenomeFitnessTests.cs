using System;
using System.Globalization;
using System.Threading;
using Evo.Core.Genomes;
using Evo.Core.IO;
using NUnit.Framework;

namespace Evo.Core.Tests
{
    public class AuditPhase7GenomeFitnessTests
    {
        private static readonly float[] Values =
        {
            0f, -0f, 1f / 3f, -6.7396640777587891f, 0.06256977f, 16777217f, 1e-7f, -1e6f, 123456.789f,
            float.Epsilon, float.MaxValue, float.MinValue, 0.1f, 1.00000012f,
        };

        [TestCaseSource(nameof(Values))]
        public void FitnessComesBackEqual(float fitness)
        {
            string json = GenomeFile.ToJson(GenomeFactory.Reference(), "a", 3, 7, fitness);

            GenomeFile.FromJson(json, out float read);

            // "Equal to the float": 0 and -0 are equal, every other pair of equal floats has the same bits.
            Assert.IsTrue(fitness == read,
                fitness.ToString("R", CultureInfo.InvariantCulture) + " -> " +
                read.ToString("R", CultureInfo.InvariantCulture));
        }

        [Test]
        public void FitnessOfManyRandomFloatsComesBackBitForBit()
        {
            var rng = new Rng(5);
            Genome genome = GenomeFactory.Reference();
            for (int i = 0; i < 300; i++)
            {
                float fitness = rng.Range(-20f, 20f);
                GenomeFile.FromJson(GenomeFile.ToJson(genome, "a", 0, 1, fitness), out float read);
                Assert.AreEqual(BitConverter.SingleToInt32Bits(fitness), BitConverter.SingleToInt32Bits(read));
            }
        }

        [Test]
        public void FitnessDoesNotDependOnTheCulture()
        {
            CultureInfo previous = Thread.CurrentThread.CurrentCulture;
            try
            {
                Thread.CurrentThread.CurrentCulture = new CultureInfo("tr-TR");
                string json = GenomeFile.ToJson(GenomeFactory.Reference(), "a", 0, 1, -1.25f);
                GenomeFile.FromJson(json, out float read);
                Assert.AreEqual(-1.25f, read);
            }
            finally
            {
                Thread.CurrentThread.CurrentCulture = previous;
            }
        }

        [Test]
        public void BothFormsReadTheSameGenome()
        {
            foreach (ControllerKind kind in new[] { ControllerKind.Sine, ControllerKind.NeuralNet })
            {
                Genome original = GenomeFactory.Random(kind, kind == ControllerKind.Sine ? 0 : 16, new Rng(11));
                string json = GenomeFile.ToJson(original, "a", 0, 1, 2.5f);

                Genome one = GenomeFile.FromJson(json);
                Genome two = GenomeFile.FromJson(json, out _);

                CollectionAssert.AreEqual(original.GetBodyGenes(), one.GetBodyGenes());
                CollectionAssert.AreEqual(one.GetBodyGenes(), two.GetBodyGenes());
                CollectionAssert.AreEqual(original.GetControllerGenes(), one.GetControllerGenes());
                CollectionAssert.AreEqual(one.GetControllerGenes(), two.GetControllerGenes());
            }
        }

        [Test]
        public void BothFormsRejectABrokenFile()
        {
            string json = GenomeFile.ToJson(GenomeFactory.Reference(), "a", 0, 1, 2.5f)
                .Replace("\"NegY\"", "\"Sideways\"");

            Assert.Catch(() => GenomeFile.FromJson(json));
            Assert.Catch(() => GenomeFile.FromJson(json, out _));
        }
    }
}
