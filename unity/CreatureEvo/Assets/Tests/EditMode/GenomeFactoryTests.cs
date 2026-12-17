using System;
using System.Linq;
using Evo.Core;
using Evo.Core.Genomes;
using NUnit.Framework;

namespace Evo.Core.Tests
{
    public class GenomeFactoryTests
    {
        private const float Tolerance = 1e-5f;

        [TestCase(ControllerKind.Sine, 0)]
        [TestCase(ControllerKind.NeuralNet, 16)]
        public void Same_seed_gives_same_genome(ControllerKind kind, int hidden)
        {
            Genome a = GenomeFactory.Random(kind, hidden, new Rng(42));
            Genome b = GenomeFactory.Random(kind, hidden, new Rng(42));

            CollectionAssert.AreEqual(a.GetBodyGenes(), b.GetBodyGenes());
            CollectionAssert.AreEqual(a.GetControllerGenes(), b.GetControllerGenes());
        }

        [Test]
        public void Different_seeds_give_different_genomes()
        {
            Genome a = GenomeFactory.Random(ControllerKind.Sine, 0, new Rng(1));
            Genome b = GenomeFactory.Random(ControllerKind.Sine, 0, new Rng(2));

            CollectionAssert.AreNotEqual(a.GetBodyGenes(), b.GetBodyGenes());
        }

        [TestCase(ControllerKind.Sine, 0)]
        [TestCase(ControllerKind.NeuralNet, 16)]
        public void Random_genes_stay_within_bounds(ControllerKind kind, int hidden)
        {
            var rng = new Rng(7);
            for (int i = 0; i < 1000; i++)
                AssertWithinBounds(GenomeFactory.Random(kind, hidden, rng));
        }

        [Test]
        public void Reference_is_within_bounds()
        {
            AssertWithinBounds(GenomeFactory.Reference());
        }

        [Test]
        public void Reference_matches_spec()
        {
            Genome genome = GenomeFactory.Reference();
            var anchors = new[] { (0.4f, 0.4f), (0.4f, -0.4f), (-0.4f, 0.4f), (-0.4f, -0.4f) };
            var hipPhases = new[] { 0f, (float)Math.PI, (float)Math.PI, 0f };

            var expected = new[] { 0.4f, 0.15f, 0.3f }.ToList();
            foreach ((float u, float v) in anchors)
                expected.AddRange(new[] { u, v, 0.25f, 0.25f, 0.08f, 0.06f, 0.785f, 0.785f });
            CollectionAssert.AreEqual(expected, genome.GetBodyGenes());

            var controller = new[] { 1f }.ToList();
            foreach (float phase in hipPhases)
                controller.AddRange(new[] { 0.6f, phase, 0f, 0.4f, phase + (float)(Math.PI / 2), 0f });
            float[] actual = genome.GetControllerGenes();
            Assert.AreEqual(controller.Count, actual.Length);
            for (int i = 0; i < actual.Length; i++)
                Assert.AreEqual(controller[i], actual[i], Tolerance, $"gene {i}");

            Assert.AreNotSame(genome, GenomeFactory.Reference());
        }

        private static void AssertWithinBounds(Genome genome)
        {
            var ranges = GenomeBounds.Body
                .Concat(GenomeBounds.Controller(genome.Controller.Kind, genome.Controller.Hidden))
                .ToArray();
            float[] genes = genome.GetBodyGenes().Concat(genome.GetControllerGenes()).ToArray();

            Assert.AreEqual(ranges.Length, genes.Length);
            for (int i = 0; i < genes.Length; i++)
                Assert.That(genes[i], Is.InRange(ranges[i].Min, ranges[i].Max), $"gene {i}");
        }
    }
}
