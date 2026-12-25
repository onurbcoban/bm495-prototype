using System;
using System.Collections.Generic;
using Evo.Core.GA;
using Evo.Core.Genomes;
using NUnit.Framework;

namespace Evo.Core.Tests
{
    // Black-box audit. Statistical tolerances are at least 4.5 standard errors; seeds are fixed.
    public class AuditPhase2OperatorsTests
    {
        static double[] WinnerShares(float[] fitness, int size, int draws)
        {
            var rng = new Rng(11);
            var shares = new double[fitness.Length];
            for (int i = 0; i < draws; i++) shares[Operators.Tournament(fitness, size, rng)] += 1.0 / draws;
            return shares;
        }

        // With replacement, n = 4, size = 3: P(rank r) = ((5 - r)^3 - (4 - r)^3) / 64.
        [Test]
        public void Tournament_DrawsWithReplacement()
        {
            var shares = WinnerShares(new[] { 2f, 4f, 1f, 3f }, 3, 40000);
            Assert.That(shares[1], Is.EqualTo(37.0 / 64).Within(0.012));
            Assert.That(shares[3], Is.EqualTo(19.0 / 64).Within(0.012));
            Assert.That(shares[0], Is.EqualTo(7.0 / 64).Within(0.008));
            Assert.That(shares[2], Is.EqualTo(1.0 / 64).Within(0.004));
        }

        [Test]
        public void Tournament_OfOne_IsUniform()
        {
            foreach (double share in WinnerShares(new[] { 2f, 4f, 1f, 3f }, 1, 40000))
                Assert.That(share, Is.EqualTo(0.25).Within(0.01));
        }

        // Equal fitness, n = 2, size = 2: index 0 loses only when it is never drawn (1/4).
        [Test]
        public void Tournament_Tie_GoesToTheSmallerIndex()
        {
            Assert.That(WinnerShares(new[] { 5f, 5f }, 2, 40000)[0], Is.EqualTo(0.75).Within(0.01));
            var rng = new Rng(5);
            for (int i = 0; i < 50; i++)
                Assert.That(Operators.Tournament(new[] { 1f, 7f, 7f, 7f }, 200, rng), Is.EqualTo(1));
        }

        [Test]
        public void Tournament_AllInvalid_ReturnsAValidIndex()
        {
            var fitness = new[] { -1e6f, -1e6f, -1e6f };
            var rng = new Rng(8);
            for (int i = 0; i < 200; i++)
                Assert.That(Operators.Tournament(fitness, 3, rng), Is.InRange(0, 2));
        }

        [Test]
        public void Crossover_TakesEachGeneFromEitherParent_WithEqualChance()
        {
            const int length = 6, runs = 10000;
            var a = new[] { 1f, 2f, 3f, 4f, 5f, 6f };
            var b = new[] { -1f, -2f, -3f, -4f, -5f, -6f };
            var rng = new Rng(21);
            var fromA = new int[length];
            int switches = 0;
            for (int run = 0; run < runs; run++)
            {
                var child = Operators.Crossover(a, b, rng);
                Assert.That(child.Length, Is.EqualTo(length));
                for (int i = 0; i < length; i++)
                {
                    Assert.That(child[i] == a[i] || child[i] == b[i], Is.True);
                    if (child[i] > 0) fromA[i]++;
                    if (i > 0 && (child[i] > 0) != (child[i - 1] > 0)) switches++;
                }
            }
            for (int i = 0; i < length; i++)
                Assert.That(fromA[i] / (double)runs, Is.EqualTo(0.5).Within(0.025), "gene " + i);
            // Independent genes switch parent half of the time; one-point crossover would give 1/6.
            Assert.That(switches / (double)(runs * (length - 1)), Is.EqualTo(0.5).Within(0.012));
        }

        [Test]
        public void Crossover_LeavesParentsAlone()
        {
            var a = new[] { 1f, 2f, 3f };
            var b = new[] { 4f, 5f, 6f };
            var child = Operators.Crossover(a, b, new Rng(1));
            child[0] = child[1] = child[2] = 99f;
            Assert.That(a, Is.EqualTo(new[] { 1f, 2f, 3f }));
            Assert.That(b, Is.EqualTo(new[] { 4f, 5f, 6f }));
        }

        static GeneRange[] Ranges(int count, float min, float max, bool wraps)
        {
            var ranges = new GeneRange[count];
            for (int i = 0; i < count; i++) ranges[i] = new GeneRange(min, max, wraps);
            return ranges;
        }

        static float[] Filled(int count, float value)
        {
            var genes = new float[count];
            for (int i = 0; i < count; i++) genes[i] = value;
            return genes;
        }

        [Test]
        public void Mutate_ChangesTheExpectedShareOfGenes()
        {
            var genes = Filled(40000, 5f);
            Operators.Mutate(genes, Ranges(40000, 0f, 10f, false), new MutationSettings { Rate = 0.3, Sigma = 0.01 }, new Rng(2));
            Assert.That(Array.FindAll(genes, g => g != 5f).Length / 40000.0, Is.EqualTo(0.3).Within(0.0115));
        }

        // Range width 10, sigma 0.01: the step has mean 0 and standard deviation 0.1.
        [Test]
        public void Mutate_StepScalesWithTheRangeWidth()
        {
            const int count = 40000;
            var genes = Filled(count, 7f);
            Operators.Mutate(genes, Ranges(count, 2f, 12f, false), new MutationSettings { Rate = 1, Sigma = 0.01 }, new Rng(3));
            double sum = 0, squares = 0;
            foreach (float gene in genes)
            {
                sum += gene - 7.0;
                squares += (gene - 7.0) * (gene - 7.0);
            }
            Assert.That(sum / count, Is.EqualTo(0).Within(0.0025));
            Assert.That(Math.Sqrt(squares / count), Is.EqualTo(0.1).Within(0.0018));
        }

        // Replays the documented draw order: NextDouble < Rate for every gene, NextGaussian only on a hit.
        [Test]
        public void Mutate_FollowsTheDocumentedDrawOrder_ClampsAndWraps()
        {
            const int count = 2000;
            var ranges = new List<GeneRange>();
            var genes = new float[count];
            for (int i = 0; i < count; i++)
            {
                ranges.Add(i % 2 == 0 ? new GeneRange(1f, 3f, true) : new GeneRange(-3f, 2f));
                genes[i] = i % 2 == 0 ? 2.9f : -2.5f;
            }
            var replay = new Rng(77);
            var expected = new double[count];
            int clamped = 0, wrapped = 0;
            for (int i = 0; i < count; i++)
            {
                double value = genes[i];
                double min = ranges[i].Min, max = ranges[i].Max;
                if (replay.NextDouble() < 0.6) value += replay.NextGaussian() * 0.8 * (max - min);
                if (value < min || value > max)
                {
                    if (ranges[i].Wraps)
                    {
                        value -= (max - min) * Math.Floor((value - min) / (max - min));
                        wrapped++;
                    }
                    else
                    {
                        value = value < min ? min : max;
                        clamped++;
                    }
                }
                expected[i] = value;
            }

            var rng = new Rng(77);
            Operators.Mutate(genes, ranges, new MutationSettings { Rate = 0.6, Sigma = 0.8 }, rng);

            Assert.That(clamped, Is.GreaterThan(100));
            Assert.That(wrapped, Is.GreaterThan(100));
            for (int i = 0; i < count; i++)
                Assert.That(genes[i], Is.EqualTo(expected[i]).Within(1e-5), "gene " + i);
            Assert.That(rng.NextULong(), Is.EqualTo(replay.NextULong()), "generator state");
        }

        [Test]
        public void Mutate_HugeSteps_StayInsideTheRange([Values(true, false)] bool wraps)
        {
            var range = QuadrupedTemplate.Phase;
            var genes = Filled(5000, range.Max);
            Operators.Mutate(genes, Ranges(5000, range.Min, range.Max, wraps), new MutationSettings { Rate = 1, Sigma = 50 }, new Rng(4));
            int atEdge = 0;
            foreach (float gene in genes)
            {
                Assert.That(gene, Is.InRange(range.Min, range.Max));
                if (gene == range.Min || gene == range.Max) atEdge++;
            }
            // Clamping piles values up at the ends; wrapping must not.
            if (wraps) Assert.That(atEdge, Is.LessThan(10));
            else Assert.That(atEdge, Is.GreaterThan(4800));
        }

        [Test]
        public void OnlyThePhaseRangeWraps()
        {
            Assert.That(QuadrupedTemplate.Phase.Wraps, Is.True);
            foreach (var range in GenomeBounds.Body) Assert.That(range.Wraps, Is.False);
            int wrapping = 0;
            foreach (var range in GenomeBounds.Controller(ControllerKind.Sine, 0)) if (range.Wraps) wrapping++;
            Assert.That(wrapping, Is.EqualTo(8));
            foreach (var range in GenomeBounds.Controller(ControllerKind.NeuralNet, 16)) Assert.That(range.Wraps, Is.False);
        }

        [Test]
        public void SameSeed_GivesTheSameResults()
        {
            for (int pass = 0; pass < 2; pass++)
            {
                var one = new Rng(9);
                var two = new Rng(9);
                var fitness = new[] { 3f, 1f, 2f, 5f, 4f };
                for (int i = 0; i < 100; i++)
                    Assert.That(Operators.Tournament(fitness, 2, one), Is.EqualTo(Operators.Tournament(fitness, 2, two)));
                Assert.That(Operators.Crossover(Filled(50, 0f), Filled(50, 1f), one),
                    Is.EqualTo(Operators.Crossover(Filled(50, 0f), Filled(50, 1f), two)));
            }
        }
    }
}
