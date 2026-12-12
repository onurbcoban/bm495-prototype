using System;
using System.Linq;
using Evo.Core.Genomes;
using NUnit.Framework;

namespace Evo.Core.Tests
{
    public class GenomeGenesTests
    {
        private static float[] Distinct(int count) => Enumerable.Range(0, count).Select(i => i + 1f).ToArray();

        [Test]
        public void Gene_counts_match_spec()
        {
            Genome sine = QuadrupedTemplate.CreateEmpty(ControllerKind.Sine, 0);
            Genome net = QuadrupedTemplate.CreateEmpty(ControllerKind.NeuralNet, 16);

            Assert.AreEqual(35, sine.GetBodyGenes().Length);
            Assert.AreEqual(25, sine.GetControllerGenes().Length);
            Assert.AreEqual(473, net.GetControllerGenes().Length);
            Assert.AreEqual(35, GenomeBounds.Body.Count);
            Assert.AreEqual(25, GenomeBounds.Controller(ControllerKind.Sine, 0).Count);
            Assert.AreEqual(473, GenomeBounds.Controller(ControllerKind.NeuralNet, 16).Count);
        }

        [TestCase(ControllerKind.Sine, 0)]
        [TestCase(ControllerKind.NeuralNet, 16)]
        public void Genes_round_trip_through_tree(ControllerKind kind, int hidden)
        {
            Genome genome = QuadrupedTemplate.CreateEmpty(kind, hidden);
            float[] body = Distinct(35);
            float[] controller = Distinct(genome.GetControllerGenes().Length);

            genome.SetBodyGenes(body);
            genome.SetControllerGenes(controller);

            CollectionAssert.AreEqual(body, genome.GetBodyGenes());
            CollectionAssert.AreEqual(controller, genome.GetControllerGenes());
        }

        [Test]
        public void Body_genes_map_to_parts()
        {
            Genome genome = QuadrupedTemplate.CreateEmpty(ControllerKind.Sine, 0);
            genome.SetBodyGenes(Distinct(35));

            PartGene torso = genome.Parts[0];
            PartGene upper = genome.Parts[3];
            PartGene lower = genome.Parts[4];

            // Leg 1 owns genes 11..18, which hold the values 12..19.
            CollectionAssert.AreEqual(new[] { 1f, 2f, 3f }, new[] { torso.SizeX, torso.SizeY, torso.SizeZ });
            CollectionAssert.AreEqual(new[] { 12f, 13f }, new[] { upper.AnchorU, upper.AnchorV });
            CollectionAssert.AreEqual(new[] { 16f, 14f, 16f }, new[] { upper.SizeX, upper.SizeY, upper.SizeZ });
            CollectionAssert.AreEqual(new[] { 17f, 15f, 17f }, new[] { lower.SizeX, lower.SizeY, lower.SizeZ });
            Assert.AreEqual(18f, upper.JointLimit);
            Assert.AreEqual(19f, lower.JointLimit);
        }

        [Test]
        public void Wrong_gene_count_is_rejected()
        {
            Genome genome = QuadrupedTemplate.CreateEmpty(ControllerKind.Sine, 0);

            Assert.Throws<ArgumentException>(() => genome.SetBodyGenes(new float[34]));
            Assert.Throws<ArgumentException>(() => genome.SetControllerGenes(new float[24]));
        }

        [Test]
        public void Bounds_match_spec()
        {
            var body = GenomeBounds.Body;
            AssertRange(body[0], 0.2f, 0.6f);
            AssertRange(body[1], 0.1f, 0.3f);
            AssertRange(body[2], 0.2f, 0.6f);
            foreach (int start in new[] { 3, 27 })
            {
                AssertRange(body[start], -0.45f, 0.45f);
                AssertRange(body[start + 1], -0.45f, 0.45f);
                AssertRange(body[start + 2], 0.1f, 0.35f);
                AssertRange(body[start + 3], 0.1f, 0.35f);
                AssertRange(body[start + 4], 0.04f, 0.12f);
                AssertRange(body[start + 5], 0.04f, 0.12f);
                AssertRange(body[start + 6], 0.17f, 1.57f);
                AssertRange(body[start + 7], 0.17f, 1.57f);
            }

            var sine = GenomeBounds.Controller(ControllerKind.Sine, 0);
            AssertRange(sine[0], 0.3f, 3f);
            foreach (int start in new[] { 1, 22 })
            {
                AssertRange(sine[start], 0f, 1f);
                AssertRange(sine[start + 1], 0f, (float)(2 * Math.PI));
                AssertRange(sine[start + 2], -1f, 1f);
            }

            var net = GenomeBounds.Controller(ControllerKind.NeuralNet, 16);
            AssertRange(net[0], 0.3f, 3f);
            AssertRange(net[1], -3f, 3f);
            AssertRange(net[472], -3f, 3f);
        }

        [Test]
        public void Max_height_is_one_meter()
        {
            var body = GenomeBounds.Body;

            Assert.LessOrEqual(body[1].Max + body[5].Max + body[6].Max, 1f + 1e-5f);
        }

        private static void AssertRange(GeneRange range, float min, float max)
        {
            Assert.AreEqual(min, range.Min, 1e-6f);
            Assert.AreEqual(max, range.Max, 1e-6f);
        }
    }
}
