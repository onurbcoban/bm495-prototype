using System;
using System.Linq;
using Evo.Core.Genomes;
using NUnit.Framework;

namespace Evo.Core.Tests
{
    public class GenomeTests
    {
        [Test]
        public void Template_builds_the_quadruped_tree()
        {
            Genome genome = QuadrupedTemplate.CreateEmpty(ControllerKind.Sine, 0);

            CollectionAssert.AreEqual(Enumerable.Range(0, 9), genome.Parts.Select(p => p.Id));
            CollectionAssert.AreEqual(new[] { -1, 0, 1, 0, 3, 0, 5, 0, 7 }, genome.Parts.Select(p => p.Parent));
            Assert.AreEqual(Face.None, genome.Parts[0].Face);
            foreach (PartGene part in genome.Parts.Skip(1))
            {
                Assert.AreEqual(Face.NegY, part.Face, $"part {part.Id}");
                Assert.AreEqual(Axis.Z, part.JointAxis, $"part {part.Id}");
            }
        }

        [Test]
        public void Weight_count_matches_spec()
        {
            Assert.AreEqual(472, new ControllerGene(ControllerKind.NeuralNet, 16).Weights.Length);
            Assert.AreEqual(0, new ControllerGene(ControllerKind.Sine, 0).Weights.Length);
        }

        [Test]
        public void Invalid_hidden_size_is_rejected()
        {
            Assert.Throws<ArgumentException>(() => new ControllerGene(ControllerKind.NeuralNet, 0));
            Assert.Throws<ArgumentException>(() => new ControllerGene(ControllerKind.Sine, 16));
        }

        [Test]
        public void Wrong_part_count_is_rejected()
        {
            Genome genome = QuadrupedTemplate.CreateEmpty(ControllerKind.Sine, 0);

            Assert.Throws<ArgumentException>(() => new Genome(genome.Parts.Take(8).ToArray(), genome.Controller));
        }

        [Test]
        public void Clone_is_independent()
        {
            Genome original = QuadrupedTemplate.CreateEmpty(ControllerKind.NeuralNet, 16);
            Genome clone = original.Clone();

            clone.Parts[1].SizeY = 1f;
            clone.Controller.Frequency = 1f;
            clone.Controller.Weights[0] = 1f;

            Assert.AreEqual(0f, original.Parts[1].SizeY);
            Assert.AreEqual(0f, original.Controller.Frequency);
            Assert.AreEqual(0f, original.Controller.Weights[0]);
        }
    }
}
