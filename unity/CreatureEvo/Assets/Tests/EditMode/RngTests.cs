using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace Evo.Core.Tests
{
    public class RngTests
    {
        private const int Samples = 100000;

        [Test]
        public void SplitMix64_matches_reference()
        {
            var rng = new Rng(0);

            Assert.AreEqual(0xE220A8397B1DCDAFUL, rng.NextULong());
            Assert.AreEqual(0x6E789E6AA1B965F4UL, rng.NextULong());
            Assert.AreEqual(0x06C45D188009454FUL, rng.NextULong());
        }

        [Test]
        public void NextDouble_stays_in_unit_interval()
        {
            var rng = new Rng(1);
            for (int i = 0; i < Samples; i++)
            {
                double x = rng.NextDouble();
                Assert.IsTrue(x >= 0.0 && x < 1.0, $"out of range: {x}");
            }
        }

        [Test]
        public void NextInt_covers_range()
        {
            var rng = new Rng(1);
            var seen = new HashSet<int>();
            for (int i = 0; i < 1000; i++)
                seen.Add(rng.NextInt(5));

            CollectionAssert.AreEquivalent(new[] { 0, 1, 2, 3, 4 }, seen);
        }

        [Test]
        public void NextInt_rejects_non_positive()
        {
            var rng = new Rng(1);

            Assert.Throws<ArgumentOutOfRangeException>(() => rng.NextInt(0));
            Assert.Throws<ArgumentOutOfRangeException>(() => rng.NextInt(-1));
        }

        [Test]
        public void Range_stays_within_bounds()
        {
            var rng = new Rng(1);
            for (int i = 0; i < Samples; i++)
            {
                float x = rng.Range(0.17f, 1.57f);
                Assert.IsTrue(x >= 0.17f && x <= 1.57f, $"out of range: {x}");
            }
        }

        [Test]
        public void Gaussian_has_unit_moments()
        {
            var rng = new Rng(1);
            double sum = 0, sumSquares = 0;
            for (int i = 0; i < Samples; i++)
            {
                double x = rng.NextGaussian();
                sum += x;
                sumSquares += x * x;
            }

            double mean = sum / Samples;
            double variance = sumSquares / Samples - mean * mean;
            Assert.AreEqual(0.0, mean, 0.02);
            Assert.AreEqual(1.0, variance, 0.03);
        }

        [Test]
        public void Derive_separates_seeds_and_streams()
        {
            Assert.AreEqual(Seeds.Derive(1, 2), Seeds.Derive(1, 2));

            var seen = new HashSet<ulong>();
            for (ulong seed = 1; seed <= 3; seed++)
                for (ulong stream = 0; stream < 1000; stream++)
                    seen.Add(Seeds.Derive(seed, stream));

            Assert.AreEqual(3000, seen.Count);
        }
    }
}
