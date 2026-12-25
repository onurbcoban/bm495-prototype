using System;
using System.Linq;
using Evo.Core.GA;
using Evo.Core.Genomes;
using NUnit.Framework;

namespace Evo.Core.Tests
{
    public class GeneticAlgorithmTests
    {
        [Test]
        public void Same_seed_gives_same_generations()
        {
            var settings = new GaSettings();
            Genome[] first = Evolve(settings, 1, 5);
            Genome[] second = Evolve(settings, 1, 5);

            for (int i = 0; i < first.Length; i++)
            {
                CollectionAssert.AreEqual(first[i].GetBodyGenes(), second[i].GetBodyGenes());
                CollectionAssert.AreEqual(first[i].GetControllerGenes(), second[i].GetControllerGenes());
            }
        }

        [Test]
        public void Elites_survive_unchanged()
        {
            var settings = new GaSettings { PopulationSize = 10 };
            Genome[] population = GeneticAlgorithm.CreatePopulation(settings, ControllerKind.Sine, 0, new Rng(1));

            var distinct = new float[10];
            distinct[7] = 2;
            distinct[3] = 1;
            AssertElites(population, distinct, settings, 7, 3);

            var tied = new float[10];
            tied[8] = 1;
            tied[4] = 1;
            AssertElites(population, tied, settings, 4, 8);
        }

        [Test]
        public void Frozen_body_never_changes()
        {
            var settings = new GaSettings { FreezeBody = true };
            float[] reference = GenomeFactory.Reference().GetBodyGenes();

            for (int generations = 0; generations <= 5; generations++)
                foreach (Genome genome in Evolve(settings, 1, generations))
                    CollectionAssert.AreEqual(reference, genome.GetBodyGenes());
        }

        [Test]
        public void All_invalid_generation_still_breeds()
        {
            var settings = new GaSettings();
            Genome[] population = GeneticAlgorithm.CreatePopulation(settings, ControllerKind.Sine, 0, new Rng(1));
            float[] fitness = Enumerable.Repeat(-1e6f, population.Length).ToArray();

            Genome[] next = GeneticAlgorithm.NextGeneration(population, fitness, settings, new Rng(2));

            Assert.AreEqual(settings.PopulationSize, next.Count(genome => genome != null));
        }

        [TestCase(float.NaN)]
        [TestCase(float.PositiveInfinity)]
        [TestCase(float.NegativeInfinity)]
        public void Rejects_bad_fitness(float bad)
        {
            var settings = new GaSettings { PopulationSize = 10 };
            Genome[] population = GeneticAlgorithm.CreatePopulation(settings, ControllerKind.Sine, 0, new Rng(1));
            var fitness = new float[10];
            fitness[5] = bad;

            Assert.Throws<ArgumentException>(
                () => GeneticAlgorithm.NextGeneration(population, fitness, settings, new Rng(2)));
            Assert.Throws<ArgumentException>(
                () => GeneticAlgorithm.NextGeneration(population, new float[9], settings, new Rng(2)));
        }

        [Test]
        public void Converges_on_sphere()
        {
            var settings = new GaSettings();
            Genome[] population = null;
            float firstBest = 0;
            float best = float.NegativeInfinity;

            for (int g = 0; g < 50; g++)
            {
                var rng = new Rng(Seeds.Derive(1, (ulong)g));
                population = g == 0
                    ? GeneticAlgorithm.CreatePopulation(settings, ControllerKind.Sine, 0, rng)
                    : GeneticAlgorithm.NextGeneration(population, population.Select(Sphere).ToArray(), settings, rng);

                float current = population.Max(Sphere);
                Assert.GreaterOrEqual(current, best, $"generation {g}");
                best = current;
                if (g == 0)
                    firstBest = current;
            }

            Assert.Less(-best, 0.3f * -firstBest, $"error ratio {best / firstBest}");
        }

        // Generation 0 is the initial population; each later one is bred with its own derived seed.
        private static Genome[] Evolve(GaSettings settings, ulong seed, int generations)
        {
            Genome[] population = GeneticAlgorithm.CreatePopulation(
                settings, ControllerKind.Sine, 0, new Rng(Seeds.Derive(seed, 0)));

            for (int g = 1; g <= generations; g++)
                population = GeneticAlgorithm.NextGeneration(
                    population, population.Select(Sphere).ToArray(), settings, new Rng(Seeds.Derive(seed, (ulong)g)));

            return population;
        }

        private static float Sphere(Genome genome)
        {
            float[] genes = genome.GetBodyGenes().Concat(genome.GetControllerGenes()).ToArray();
            GeneRange[] ranges = GenomeBounds.Body
                .Concat(GenomeBounds.Controller(genome.Controller.Kind, genome.Controller.Hidden))
                .ToArray();

            return -genes.Select((gene, i) => (gene - ranges[i].Min) / (ranges[i].Max - ranges[i].Min) - 0.5f)
                .Sum(distance => distance * distance);
        }

        private static void AssertElites(
            Genome[] population, float[] fitness, GaSettings settings, params int[] expected)
        {
            Genome[] next = GeneticAlgorithm.NextGeneration(population, fitness, settings, new Rng(2));

            for (int i = 0; i < expected.Length; i++)
            {
                Genome parent = population[expected[i]];
                CollectionAssert.AreEqual(parent.GetBodyGenes(), next[i].GetBodyGenes());
                CollectionAssert.AreEqual(parent.GetControllerGenes(), next[i].GetControllerGenes());
                Assert.AreNotSame(parent, next[i]);
                Assert.AreNotSame(parent.Parts[0], next[i].Parts[0]);
                Assert.AreNotSame(parent.Controller, next[i].Controller);
            }
        }
    }
}
