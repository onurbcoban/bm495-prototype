using System;
using System.Collections.Generic;
using Evo.Core.GA;
using Evo.Core.Genomes;
using NUnit.Framework;

namespace Evo.Core.Tests
{
    // Black-box audit of GenerationStats and Diversity.
    public class AuditPhase2StatisticsTests
    {
        const float Invalid = -1e6f;

        static void AssertStats(GenerationStats stats, double best, double mean, double worst, double std, int invalid)
        {
            Assert.That(stats.Best, Is.EqualTo(best).Within(1e-9), "best");
            Assert.That(stats.Mean, Is.EqualTo(mean).Within(1e-9), "mean");
            Assert.That(stats.Worst, Is.EqualTo(worst).Within(1e-9), "worst");
            Assert.That(stats.Std, Is.EqualTo(std).Within(1e-9), "std");
            Assert.That(stats.Invalid, Is.EqualTo(invalid), "invalid");
        }

        // Squared deviations 9+1+1+1+0+0+4+16 = 32, population variance 32 / 8 = 4.
        [Test]
        public void Stats_UsePopulationStandardDeviation()
        {
            AssertStats(GenerationStats.From(new[] { 2f, 4f, 4f, 4f, 5f, 5f, 7f, 9f }, Invalid), 9, 5, 2, 2, 0);
        }

        [Test]
        public void Stats_LeaveInvalidIndividualsOut()
        {
            AssertStats(GenerationStats.From(new[] { Invalid, 2f, Invalid, 4f, Invalid }, Invalid), 4, 3, 2, 1, 3);
        }

        [Test]
        public void Stats_AllNegative()
        {
            AssertStats(GenerationStats.From(new[] { -3f, -1f, Invalid }, Invalid), -1, -2, -3, 1, 1);
        }

        [Test]
        public void Stats_SingleValid_HasZeroStd()
        {
            AssertStats(GenerationStats.From(new[] { Invalid, 7f }, Invalid), 7, 7, 7, 0, 1);
            AssertStats(GenerationStats.From(new[] { 7f }, Invalid), 7, 7, 7, 0, 0);
        }

        // -999999.9375 is the float next to -1e6; -2e6 lies below the marker. Both are ordinary results.
        [Test]
        public void Stats_OnlyExactMatchesAreInvalid()
        {
            AssertStats(GenerationStats.From(new[] { -999999.9375f, Invalid }, Invalid), -999999.9375, -999999.9375, -999999.9375, 0, 1);
            AssertStats(GenerationStats.From(new[] { -2e6f, 0f }, Invalid), 0, -1e6, -2e6, 1e6, 0);
        }

        [Test]
        public void Stats_UseTheGivenMarker()
        {
            AssertStats(GenerationStats.From(new[] { 0f, 5f, 3f }, 0f), 5, 4, 3, 1, 1);
        }

        // In float arithmetic 2^24 + 1 == 2^24, so a float sum would return 4194304.
        [Test]
        public void Stats_SumInDouble()
        {
            Assert.That(GenerationStats.From(new[] { 16777216f, 1f, 1f, 1f }, Invalid).Mean, Is.EqualTo(4194304.75));
        }

        // --- Diversity --------------------------------------------------------------------------

        static float[] Edge(IReadOnlyList<GeneRange> ranges, bool max)
        {
            var genes = new float[ranges.Count];
            for (int i = 0; i < genes.Length; i++) genes[i] = max ? ranges[i].Max : ranges[i].Min;
            return genes;
        }

        static Genome AtEdge(ControllerKind kind, int hidden, bool max)
        {
            var genome = QuadrupedTemplate.CreateEmpty(kind, hidden);
            genome.SetBodyGenes(Edge(GenomeBounds.Body, max));
            genome.SetControllerGenes(Edge(GenomeBounds.Controller(kind, hidden), max));
            return genome;
        }

        [Test]
        public void Diversity_FewerThanTwo_IsZero()
        {
            Assert.That(Diversity.Of(new Genome[0]), Is.EqualTo(0));
            Assert.That(Diversity.Of(new[] { GenomeFactory.Reference() }), Is.EqualTo(0));
        }

        [TestCase(ControllerKind.Sine, 0)]
        [TestCase(ControllerKind.NeuralNet, 16)]
        public void Diversity_OppositeCorners_IsOne(ControllerKind kind, int hidden)
        {
            Assert.That(Diversity.Of(new[] { AtEdge(kind, hidden, false), AtEdge(kind, hidden, true) }), Is.EqualTo(1).Within(1e-6));
        }

        // One gene across its full range: 1 / sqrt(gene count); 60 genes for sine, 508 for the 16-neuron net.
        [Test]
        public void Diversity_EveryGeneCountsEqually_IncludingPhase([Values(ControllerKind.Sine, ControllerKind.NeuralNet)] ControllerKind kind)
        {
            int hidden = kind == ControllerKind.Sine ? 0 : 16;
            double expected = kind == ControllerKind.Sine ? 0.12909944 : 0.04436783;
            for (int gene = 0; gene < 35; gene++)
            {
                var other = AtEdge(kind, hidden, false);
                var genes = other.GetBodyGenes();
                genes[gene] = GenomeBounds.Body[gene].Max;
                other.SetBodyGenes(genes);
                Assert.That(Diversity.Of(new[] { AtEdge(kind, hidden, false), other }), Is.EqualTo(expected).Within(1e-6), "body gene " + gene);
            }
            var ranges = GenomeBounds.Controller(kind, hidden);
            for (int gene = 0; gene < ranges.Count; gene++)
            {
                var other = AtEdge(kind, hidden, false);
                var genes = other.GetControllerGenes();
                genes[gene] = ranges[gene].Max;
                other.SetControllerGenes(genes);
                Assert.That(Diversity.Of(new[] { AtEdge(kind, hidden, false), other }), Is.EqualTo(expected).Within(1e-6), "controller gene " + gene);
            }
        }

        [Test]
        public void Diversity_MatchesTheDefinition_ForARandomPopulation()
        {
            var population = GeneticAlgorithm.CreatePopulation(new GaSettings { PopulationSize = 7 }, ControllerKind.Sine, 0, new Rng(5));
            double sum = 0;
            for (int a = 0; a < 7; a++)
                for (int b = a + 1; b < 7; b++)
                    sum += Math.Sqrt(Squared(GenomeBounds.Body, population[a].GetBodyGenes(), population[b].GetBodyGenes())
                        + Squared(GenomeBounds.Controller(ControllerKind.Sine, 0), population[a].GetControllerGenes(), population[b].GetControllerGenes()));
            Assert.That(Diversity.Of(population), Is.EqualTo(sum / 21 / Math.Sqrt(60)).Within(1e-6));
        }

        static double Squared(IReadOnlyList<GeneRange> ranges, float[] a, float[] b)
        {
            double sum = 0;
            for (int i = 0; i < a.Length; i++)
            {
                double step = ((double)a[i] - b[i]) / ((double)ranges[i].Max - ranges[i].Min);
                sum += step * step;
            }
            return sum;
        }
    }
}
