using System.Linq;
using Evo.Core.GA;
using Evo.Core.Genomes;
using NUnit.Framework;

namespace Evo.Core.Tests
{
    public class OperatorsTests
    {
        [Test]
        public void Large_tournament_picks_the_best()
        {
            var fitness = new float[] { 3, 1, 4, 1, 5, 9, 2, 6, 5, 3 };

            Assert.AreEqual(5, Operators.Tournament(fitness, 1000, new Rng(1)));
        }

        [Test]
        public void Crossover_takes_each_gene_from_a_parent()
        {
            var zeros = new float[100];
            float[] ones = Enumerable.Repeat(1f, 100).ToArray();

            float[] child = Operators.Crossover(zeros, ones, new Rng(1));

            CollectionAssert.AreEquivalent(new[] { 0f, 1f }, child.Distinct());
            CollectionAssert.AreEqual(new float[100], zeros);
        }

        [Test]
        public void Mutation_stays_within_bounds()
        {
            var ranges = GenomeBounds.Body.Concat(GenomeBounds.Controller(ControllerKind.Sine, 0)).ToArray();
            var settings = new MutationSettings { Rate = 1, Sigma = 10 };
            float[] genes = ranges.Select(r => r.Min).ToArray();
            var rng = new Rng(1);

            for (int repeat = 0; repeat < 1000; repeat++)
            {
                Operators.Mutate(genes, ranges, settings, rng);
                for (int i = 0; i < genes.Length; i++)
                    Assert.That(genes[i], Is.InRange(ranges[i].Min, ranges[i].Max), $"gene {i}");
            }
        }

        [Test]
        public void Zero_rate_changes_nothing()
        {
            float[] genes = GenomeFactory.Reference().GetBodyGenes();

            Operators.Mutate(genes, GenomeBounds.Body, new MutationSettings { Rate = 0, Sigma = 1 }, new Rng(1));

            CollectionAssert.AreEqual(GenomeFactory.Reference().GetBodyGenes(), genes);
        }

        [Test]
        public void Phase_wraps_instead_of_clamping()
        {
            GeneRange phase = QuadrupedTemplate.Phase;
            var ranges = new[] { phase };
            var settings = new MutationSettings { Rate = 1, Sigma = 0.2 };
            var rng = new Rng(1);
            var results = new float[1000];

            for (int i = 0; i < results.Length; i++)
            {
                var genes = new[] { phase.Max - 0.01f };
                Operators.Mutate(genes, ranges, settings, rng);
                results[i] = genes[0];
            }

            Assert.IsTrue(results.Any(v => v < 1f));
            Assert.IsTrue(results.Any(v => v > 5f));
            Assert.IsFalse(results.Any(v => v == phase.Min || v == phase.Max));
        }

        [Test]
        public void Defaults_match_the_design()
        {
            var settings = new GaSettings();

            Assert.AreEqual(100, settings.PopulationSize);
            Assert.AreEqual(3, settings.TournamentSize);
            Assert.AreEqual(2, settings.EliteCount);
            Assert.IsTrue(settings.Crossover);
            Assert.IsFalse(settings.FreezeBody);
            Assert.AreEqual(0.05, settings.Body.Rate);
            Assert.AreEqual(0.1, settings.Body.Sigma);
            Assert.AreEqual(0.10, settings.Controller.Rate);
            Assert.AreEqual(0.2, settings.Controller.Sigma);
        }
    }
}
