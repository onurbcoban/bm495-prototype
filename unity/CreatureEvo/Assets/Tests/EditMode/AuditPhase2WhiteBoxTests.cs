using Evo.Core.GA;
using Evo.Core.Genomes;
using NUnit.Framework;

namespace Evo.Core.Tests
{
    // Written after reading the implementation, to confirm or refute suspected defects.
    public class AuditPhase2WhiteBoxTests
    {
        // Plan step 4: the returned array has settings.PopulationSize elements.
        [TestCase(1, 2)]
        [TestCase(3, 5)]
        [TestCase(3, 3)]
        public void Next_ReturnsTheConfiguredSize_WhenElitesFillIt(int size, int elites)
        {
            var population = GeneticAlgorithm.CreatePopulation(new GaSettings { PopulationSize = 10 }, ControllerKind.Sine, 0, new Rng(1));
            var settings = new GaSettings { PopulationSize = size, EliteCount = elites };
            Assert.That(GeneticAlgorithm.NextGeneration(population, new float[10], settings, new Rng(2)).Length, Is.EqualTo(size));
        }

        // Plan step 4: the input population is not modified. SizeZ is not a leg gene of its own, but it is public state.
        [Test]
        public void Next_DoesNotWriteToInputParts()
        {
            var population = new[] { GenomeFactory.Reference(), GenomeFactory.Reference() };
            population[0].Parts[1].SizeZ = 0.05f;
            GeneticAlgorithm.NextGeneration(population, new float[2], new GaSettings { PopulationSize = 10 }, new Rng(1));
            Assert.That(population[0].Parts[1].SizeZ, Is.EqualTo(0.05f));
        }

        [Test]
        public void GetBodyGenes_DoesNotWriteToTheGenome()
        {
            var genome = GenomeFactory.Reference();
            genome.Parts[1].SizeZ = 0.05f;
            genome.GetBodyGenes();
            Assert.That(genome.Parts[1].SizeZ, Is.EqualTo(0.05f));
        }
    }
}
