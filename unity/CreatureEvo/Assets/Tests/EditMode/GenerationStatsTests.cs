using System;
using System.Linq;
using Evo.Core.GA;
using Evo.Core.Genomes;
using NUnit.Framework;

namespace Evo.Core.Tests
{
    public class GenerationStatsTests
    {
        private const float Invalid = -1e6f;

        [Test]
        public void Identical_genomes_have_zero_diversity()
        {
            Genome genome = GenomeFactory.Reference();

            Assert.AreEqual(0, Diversity.Of(new[] { genome, genome.Clone(), genome.Clone() }), 1e-9);
        }

        [Test]
        public void Opposite_corners_have_diversity_one()
        {
            Assert.AreEqual(1, Diversity.Of(new[] { Corner(false), Corner(true) }), 1e-6);
        }

        [Test]
        public void Stats_ignore_invalid_in_mean_and_std()
        {
            GenerationStats stats = GenerationStats.From(new[] { 1f, 3f, Invalid }, Invalid);

            Assert.AreEqual(3, stats.Best);
            Assert.AreEqual(2, stats.Mean);
            Assert.AreEqual(1, stats.Worst);
            Assert.AreEqual(1, stats.Std);
            Assert.AreEqual(1, stats.Invalid);
        }

        [Test]
        public void All_invalid_gives_no_nan()
        {
            GenerationStats stats = GenerationStats.From(new[] { Invalid, Invalid, Invalid }, Invalid);

            Assert.AreEqual(Invalid, stats.Best);
            Assert.AreEqual(Invalid, stats.Mean);
            Assert.AreEqual(Invalid, stats.Worst);
            Assert.AreEqual(0, stats.Std);
            Assert.AreEqual(3, stats.Invalid);
        }

        [Test]
        public void Diversity_averages_over_all_pairs()
        {
            double diversity = Diversity.Of(new[] { Corner(false), Corner(false), Corner(true) });

            Assert.AreEqual(2.0 / 3, diversity, 1e-6);
        }

        [Test]
        public void Single_genome_has_zero_diversity()
        {
            Assert.AreEqual(0, Diversity.Of(new[] { GenomeFactory.Reference() }));
        }

        [Test]
        public void Empty_fitness_is_rejected()
        {
            Assert.Throws<ArgumentException>(() => GenerationStats.From(new float[0], Invalid));
        }

        // Every gene at its lower bound, or every gene at its upper bound.
        private static Genome Corner(bool upper)
        {
            Genome genome = QuadrupedTemplate.CreateEmpty(ControllerKind.Sine, 0);
            genome.SetBodyGenes(GenomeBounds.Body.Select(range => upper ? range.Max : range.Min).ToArray());
            genome.SetControllerGenes(GenomeBounds.Controller(ControllerKind.Sine, 0)
                .Select(range => upper ? range.Max : range.Min).ToArray());
            return genome;
        }
    }
}
