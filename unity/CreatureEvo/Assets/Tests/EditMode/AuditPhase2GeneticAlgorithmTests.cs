using System;
using System.Collections.Generic;
using Evo.Core.GA;
using Evo.Core.Genomes;
using NUnit.Framework;

namespace Evo.Core.Tests
{
    // Black-box audit. Statistical tolerances are at least 4.5 standard errors; seeds are fixed.
    public class AuditPhase2GeneticAlgorithmTests
    {
        static MutationSettings Mutation(double rate, double sigma) => new MutationSettings { Rate = rate, Sigma = sigma };

        static GaSettings Settings(int population, int elites, bool crossover, double bodyRate, double controllerRate)
        {
            return new GaSettings
            {
                PopulationSize = population,
                EliteCount = elites,
                Crossover = crossover,
                Body = Mutation(bodyRate, 0.1),
                Controller = Mutation(controllerRate, 0.2),
            };
        }

        static IReadOnlyList<GeneRange> ControllerRanges(Genome genome) =>
            GenomeBounds.Controller(genome.Controller.Kind, genome.Controller.Hidden);

        static float[] AtFraction(IReadOnlyList<GeneRange> ranges, float fraction)
        {
            var genes = new float[ranges.Count];
            for (int i = 0; i < genes.Length; i++) genes[i] = ranges[i].Min + fraction * (ranges[i].Max - ranges[i].Min);
            return genes;
        }

        // Every gene sits at the same fraction of its range, so a gene's origin can be read back.
        static Genome Uniform(ControllerKind kind, int hidden, float fraction)
        {
            var genome = QuadrupedTemplate.CreateEmpty(kind, hidden);
            genome.SetBodyGenes(AtFraction(GenomeBounds.Body, fraction));
            genome.SetControllerGenes(AtFraction(ControllerRanges(genome), fraction));
            return genome;
        }

        static Genome[] UniformPopulation(ControllerKind kind, int hidden, int count)
        {
            var population = new Genome[count];
            for (int i = 0; i < count; i++) population[i] = Uniform(kind, hidden, (i + 1f) / (count + 1f));
            return population;
        }

        static List<float[]> Genes(IEnumerable<Genome> population)
        {
            var result = new List<float[]>();
            foreach (var genome in population)
            {
                result.Add(genome.GetBodyGenes());
                result.Add(genome.GetControllerGenes());
            }
            return result;
        }

        static bool Same(float[] a, float[] b)
        {
            if (a.Length != b.Length) return false;
            for (int i = 0; i < a.Length; i++) if (a[i] != b[i]) return false;
            return true;
        }

        static int IndexOfBody(Genome[] population, Genome child) =>
            Array.FindIndex(population, p => Same(p.GetBodyGenes(), child.GetBodyGenes()));

        static int IndexOfController(Genome[] population, Genome child) =>
            Array.FindIndex(population, p => Same(p.GetControllerGenes(), child.GetControllerGenes()));

        static void AssertInBounds(Genome genome)
        {
            AssertInBounds(genome.GetBodyGenes(), GenomeBounds.Body);
            AssertInBounds(genome.GetControllerGenes(), ControllerRanges(genome));
        }

        static void AssertInBounds(float[] genes, IReadOnlyList<GeneRange> ranges)
        {
            Assert.That(genes.Length, Is.EqualTo(ranges.Count));
            for (int i = 0; i < genes.Length; i++) Assert.That(genes[i], Is.InRange(ranges[i].Min, ranges[i].Max), "gene " + i);
        }

        // --- CreatePopulation -------------------------------------------------------------------

        [TestCase(ControllerKind.Sine, 0, 25)]
        [TestCase(ControllerKind.NeuralNet, 16, 473)]
        public void Create_GivesDistinctGenomesInsideTheBounds(ControllerKind kind, int hidden, int controllerGenes)
        {
            var population = GeneticAlgorithm.CreatePopulation(new GaSettings(), kind, hidden, new Rng(1));
            Assert.That(population.Length, Is.EqualTo(100));
            for (int i = 0; i < population.Length; i++)
            {
                Assert.That(population[i].Controller.Kind, Is.EqualTo(kind));
                Assert.That(population[i].GetBodyGenes().Length, Is.EqualTo(35));
                Assert.That(population[i].GetControllerGenes().Length, Is.EqualTo(controllerGenes));
                AssertInBounds(population[i]);
                Assert.That(IndexOfBody(population, population[i]), Is.EqualTo(i));
                Assert.That(IndexOfController(population, population[i]), Is.EqualTo(i));
            }
        }

        [TestCase(ControllerKind.Sine, 0)]
        [TestCase(ControllerKind.NeuralNet, 16)]
        public void Create_FreezeBody_GivesReferenceBodiesAndRandomControllers(ControllerKind kind, int hidden)
        {
            var settings = new GaSettings { PopulationSize = 20, FreezeBody = true };
            var population = GeneticAlgorithm.CreatePopulation(settings, kind, hidden, new Rng(1));
            var body = GenomeFactory.Reference().GetBodyGenes();
            for (int i = 0; i < population.Length; i++)
            {
                Assert.That(population[i].GetBodyGenes(), Is.EqualTo(body));
                Assert.That(population[i].Controller.Kind, Is.EqualTo(kind));
                AssertInBounds(population[i]);
                Assert.That(IndexOfController(population, population[i]), Is.EqualTo(i));
            }
            AssertNoSharing(population, Array.Empty<Genome>());
        }

        [Test]
        public void Create_IsDeterministic()
        {
            var settings = new GaSettings { PopulationSize = 10 };
            var one = Genes(GeneticAlgorithm.CreatePopulation(settings, ControllerKind.Sine, 0, new Rng(Seeds.Derive(1, 0))));
            var two = Genes(GeneticAlgorithm.CreatePopulation(settings, ControllerKind.Sine, 0, new Rng(Seeds.Derive(1, 0))));
            var other = Genes(GeneticAlgorithm.CreatePopulation(settings, ControllerKind.Sine, 0, new Rng(Seeds.Derive(2, 0))));
            Assert.That(one, Is.EqualTo(two));
            Assert.That(one, Is.Not.EqualTo(other));
        }

        // --- Elitism ----------------------------------------------------------------------------

        [Test]
        public void Next_CopiesElitesInFitnessOrder_TiesBySmallerIndex()
        {
            var population = UniformPopulation(ControllerKind.Sine, 0, 6);
            var fitness = new[] { 1f, 9f, 5f, 9f, -1e6f, 5f };
            var next = GeneticAlgorithm.NextGeneration(population, fitness, Settings(6, 4, true, 1, 1), new Rng(3));
            int[] expected = { 1, 3, 2, 5 };
            for (int i = 0; i < expected.Length; i++)
            {
                Assert.That(IndexOfBody(population, next[i]), Is.EqualTo(expected[i]));
                Assert.That(IndexOfController(population, next[i]), Is.EqualTo(expected[i]));
            }
            Assert.That(IndexOfBody(population, next[4]), Is.EqualTo(-1), "non-elites mutate");
            Assert.That(IndexOfBody(population, next[5]), Is.EqualTo(-1), "non-elites mutate");
        }

        // Large enough for an unstable sort to reorder equal keys.
        [Test]
        public void Next_AllTied_KeepsElitesInIndexOrder()
        {
            var population = UniformPopulation(ControllerKind.Sine, 0, 100);
            var next = GeneticAlgorithm.NextGeneration(population, new float[100], Settings(100, 100, true, 1, 1), new Rng(3));
            for (int i = 0; i < 100; i++) Assert.That(IndexOfBody(population, next[i]), Is.EqualTo(i));
        }

        [Test]
        public void Next_WithoutElites_MutatesEveryone()
        {
            var population = UniformPopulation(ControllerKind.Sine, 0, 5);
            var next = GeneticAlgorithm.NextGeneration(population, new[] { 1f, 2f, 3f, 4f, 5f }, Settings(5, 0, false, 1, 1), new Rng(3));
            Assert.That(next.Length, Is.EqualTo(5));
            foreach (var child in next) Assert.That(IndexOfBody(population, child), Is.EqualTo(-1));
        }

        // --- Offspring --------------------------------------------------------------------------

        [Test]
        public void Next_WithoutCrossover_CopiesTournamentWinners()
        {
            var population = UniformPopulation(ControllerKind.Sine, 0, 4);
            var next = GeneticAlgorithm.NextGeneration(population, new[] { 2f, 4f, 1f, 3f }, Settings(20000, 0, false, 0, 0), new Rng(6));
            var shares = new double[4];
            foreach (var child in next)
            {
                int parent = IndexOfBody(population, child);
                Assert.That(parent, Is.GreaterThanOrEqualTo(0));
                Assert.That(IndexOfController(population, child), Is.EqualTo(parent));
                shares[parent] += 1.0 / next.Length;
            }
            Assert.That(shares[1], Is.EqualTo(37.0 / 64).Within(0.016));
            Assert.That(shares[3], Is.EqualTo(19.0 / 64).Within(0.015));
            Assert.That(shares[0], Is.EqualTo(7.0 / 64).Within(0.010));
            Assert.That(shares[2], Is.EqualTo(1.0 / 64).Within(0.004));
        }

        // Size-1 tournaments over two parents: both picks differ half of the time, and only then genes mix.
        [Test]
        public void Next_WithCrossover_MixesTwoIndependentWinners([Values(ControllerKind.Sine, ControllerKind.NeuralNet)] ControllerKind kind)
        {
            var population = UniformPopulation(kind, kind == ControllerKind.Sine ? 0 : 2, 2);
            var settings = Settings(4000, 0, true, 0, 0);
            settings.TournamentSize = 1;
            var next = GeneticAlgorithm.NextGeneration(population, new[] { 0f, 1f }, settings, new Rng(6));
            int mixedBodies = 0, mixedControllers = 0;
            double bodyFromFirst = 0, controllerFromFirst = 0;
            foreach (var child in next)
            {
                double body = ShareFrom(population[0].GetBodyGenes(), population[1].GetBodyGenes(), child.GetBodyGenes());
                double controller = ShareFrom(population[0].GetControllerGenes(), population[1].GetControllerGenes(), child.GetControllerGenes());
                bodyFromFirst += body / next.Length;
                controllerFromFirst += controller / next.Length;
                if (body > 0 && body < 1) mixedBodies++;
                if (controller > 0 && controller < 1) mixedControllers++;
            }
            Assert.That(mixedBodies / 4000.0, Is.EqualTo(0.5).Within(0.036));
            Assert.That(mixedControllers / 4000.0, Is.EqualTo(0.5).Within(0.036));
            Assert.That(bodyFromFirst, Is.EqualTo(0.5).Within(0.03));
            Assert.That(controllerFromFirst, Is.EqualTo(0.5).Within(0.03));
        }

        static double ShareFrom(float[] first, float[] second, float[] child)
        {
            int count = 0;
            for (int i = 0; i < child.Length; i++)
            {
                Assert.That(child[i] == first[i] || child[i] == second[i], Is.True, "gene " + i + " comes from no parent");
                if (child[i] == first[i]) count++;
            }
            return count / (double)child.Length;
        }

        [Test]
        public void Next_AppliesSeparateRates()
        {
            var parent = new[] { Uniform(ControllerKind.Sine, 0, 0.5f) };
            var settings = new GaSettings { PopulationSize = 1000, EliteCount = 0 };
            var next = GeneticAlgorithm.NextGeneration(parent, new[] { 1f }, settings, new Rng(12));
            double body = 0, controller = 0;
            foreach (var child in next)
            {
                body += Changed(parent[0].GetBodyGenes(), child.GetBodyGenes());
                controller += Changed(parent[0].GetControllerGenes(), child.GetControllerGenes());
            }
            Assert.That(body / (1000 * 35), Is.EqualTo(0.05).Within(0.0055));
            Assert.That(controller / (1000 * 25), Is.EqualTo(0.10).Within(0.009));
        }

        static int Changed(float[] before, float[] after)
        {
            int count = 0;
            for (int i = 0; i < before.Length; i++) if (before[i] != after[i]) count++;
            return count;
        }

        [Test]
        public void Next_AppliesSeparateSigmas()
        {
            var parent = new[] { Uniform(ControllerKind.Sine, 0, 0.5f) };
            var settings = new GaSettings { PopulationSize = 1000, EliteCount = 0, Body = Mutation(1, 0.01), Controller = Mutation(1, 0.04) };
            var next = GeneticAlgorithm.NextGeneration(parent, new[] { 1f }, settings, new Rng(12));
            double body = 0, controller = 0;
            foreach (var child in next)
            {
                body += SquaredSteps(GenomeBounds.Body, parent[0].GetBodyGenes(), child.GetBodyGenes());
                controller += SquaredSteps(ControllerRanges(child), parent[0].GetControllerGenes(), child.GetControllerGenes());
            }
            Assert.That(Math.Sqrt(body / (1000 * 35)), Is.EqualTo(0.01).Within(0.0002));
            Assert.That(Math.Sqrt(controller / (1000 * 25)), Is.EqualTo(0.04).Within(0.0009));
        }

        static double SquaredSteps(IReadOnlyList<GeneRange> ranges, float[] before, float[] after)
        {
            double sum = 0;
            for (int i = 0; i < before.Length; i++)
            {
                double step = ((double)after[i] - before[i]) / ((double)ranges[i].Max - ranges[i].Min);
                sum += step * step;
            }
            return sum;
        }

        [TestCase(ControllerKind.Sine, 0)]
        [TestCase(ControllerKind.NeuralNet, 16)]
        public void Next_StaysInsideTheBounds_AndKeepsTheControllerShape(ControllerKind kind, int hidden)
        {
            var settings = new GaSettings { PopulationSize = 30, Body = Mutation(1, 3), Controller = Mutation(1, 3) };
            var population = GeneticAlgorithm.CreatePopulation(settings, kind, hidden, new Rng(1));
            var fitness = new float[30];
            for (int g = 1; g <= 5; g++)
            {
                population = GeneticAlgorithm.NextGeneration(population, fitness, settings, new Rng(Seeds.Derive(1, (ulong)g)));
                foreach (var genome in population)
                {
                    Assert.That(genome.Controller.Kind, Is.EqualTo(kind));
                    Assert.That(genome.Controller.Hidden, Is.EqualTo(hidden));
                    AssertInBounds(genome);
                }
            }
        }

        // --- FreezeBody -------------------------------------------------------------------------

        [Test]
        public void Next_FreezeBody_NeverChangesTheReferenceBody()
        {
            var settings = Settings(20, 2, true, 1, 1);
            settings.FreezeBody = true;
            var population = GeneticAlgorithm.CreatePopulation(settings, ControllerKind.NeuralNet, 4, new Rng(1));
            var body = GenomeFactory.Reference().GetBodyGenes();
            var fitness = new float[20];
            for (int i = 0; i < 20; i++) fitness[i] = i;
            for (int g = 1; g <= 5; g++)
            {
                var next = GeneticAlgorithm.NextGeneration(population, fitness, settings, new Rng((ulong)g));
                foreach (var genome in next) Assert.That(genome.GetBodyGenes(), Is.EqualTo(body));
                for (int i = 2; i < next.Length; i++) Assert.That(IndexOfController(population, next[i]), Is.EqualTo(-1));
                population = next;
            }
        }

        // Different bodies expose a hidden crossover that identical reference bodies would mask.
        [Test]
        public void Next_FreezeBody_DoesNotCrossBodies()
        {
            var population = UniformPopulation(ControllerKind.Sine, 0, 4);
            var settings = Settings(200, 0, true, 1, 0);
            settings.FreezeBody = true;
            settings.TournamentSize = 1;
            var next = GeneticAlgorithm.NextGeneration(population, new float[4], settings, new Rng(2));
            int mixedControllers = 0;
            foreach (var child in next)
            {
                Assert.That(IndexOfBody(population, child), Is.GreaterThanOrEqualTo(0));
                if (IndexOfController(population, child) < 0) mixedControllers++;
            }
            Assert.That(mixedControllers, Is.GreaterThan(100), "controllers must still be crossed (expected 150)");
        }

        // --- Contracts --------------------------------------------------------------------------

        [TestCase(3)]
        [TestCase(25)]
        public void Next_ReturnsTheConfiguredSize(int size)
        {
            var population = UniformPopulation(ControllerKind.Sine, 0, 10);
            var next = GeneticAlgorithm.NextGeneration(population, new float[10], Settings(size, 2, true, 0.1, 0.1), new Rng(2));
            Assert.That(next.Length, Is.EqualTo(size));
            Assert.That(next, Has.None.Null);
        }

        [Test]
        public void Next_LeavesTheInputAlone_AndSharesNothing([Values(true, false)] bool crossover, [Values(true, false)] bool freeze)
        {
            var settings = Settings(12, 3, crossover, 1, 1);
            settings.FreezeBody = freeze;
            var population = GeneticAlgorithm.CreatePopulation(settings, ControllerKind.NeuralNet, 3, new Rng(4));
            var before = Genes(population);
            var fitness = new float[] { 5, 4, 3, 2, 1, 0, 6, 7, 8, 9, 10, 11 };
            var fitnessBefore = (float[])fitness.Clone();
            var next = GeneticAlgorithm.NextGeneration(population, fitness, settings, new Rng(5));
            Assert.That(Genes(population), Is.EqualTo(before));
            Assert.That(fitness, Is.EqualTo(fitnessBefore));
            AssertNoSharing(next, population);
        }

        static void AssertNoSharing(Genome[] next, Genome[] input)
        {
            var seen = new HashSet<object>();
            foreach (var genome in input) AddObjects(genome, seen, false);
            foreach (var genome in next) AddObjects(genome, seen, true);
        }

        // None of these types override Equals, so the set compares by reference.
        static void AddObjects(Genome genome, HashSet<object> seen, bool mustBeNew)
        {
            var objects = new List<object> { genome, genome.Parts, genome.Controller };
            objects.AddRange(genome.Parts);
            if (genome.Controller.Kind == ControllerKind.NeuralNet) objects.Add(genome.Controller.Weights);
            foreach (var item in objects)
            {
                bool added = seen.Add(item);
                if (mustBeNew) Assert.That(added, Is.True, item.GetType().Name + " is shared");
            }
        }

        [Test]
        public void Next_NonFiniteFitness_Throws(
            [Values(float.NaN, float.PositiveInfinity, float.NegativeInfinity)] float bad, [Values(0, 2, 4)] int position)
        {
            var population = UniformPopulation(ControllerKind.Sine, 0, 5);
            var fitness = new[] { 1f, 2f, 3f, 4f, 5f };
            fitness[position] = bad;
            Assert.Catch<ArgumentException>(() =>
                GeneticAlgorithm.NextGeneration(population, fitness, Settings(5, 1, true, 0.1, 0.1), new Rng(1)));
        }

        [TestCase(0)]
        [TestCase(4)]
        [TestCase(6)]
        public void Next_FitnessCountMismatch_Throws(int count)
        {
            var population = UniformPopulation(ControllerKind.Sine, 0, 5);
            Assert.Catch<ArgumentException>(() =>
                GeneticAlgorithm.NextGeneration(population, new float[count], Settings(5, 1, true, 0.1, 0.1), new Rng(1)));
        }

        [Test]
        public void Next_AllInvalid_StillProducesAGeneration()
        {
            var settings = new GaSettings();
            var population = GeneticAlgorithm.CreatePopulation(settings, ControllerKind.Sine, 0, new Rng(1));
            var fitness = new float[100];
            for (int i = 0; i < 100; i++) fitness[i] = -1e6f;
            var next = GeneticAlgorithm.NextGeneration(population, fitness, settings, new Rng(2));
            Assert.That(next.Length, Is.EqualTo(100));
            foreach (var genome in next) AssertInBounds(genome);
            Assert.That(IndexOfBody(population, next[0]), Is.EqualTo(0));
            Assert.That(IndexOfBody(population, next[1]), Is.EqualTo(1));
        }

        [Test]
        public void Run_IsReproducible_AndElitismNeverLosesTheBest()
        {
            var one = Evolve(1, out var bestOne);
            var two = Evolve(1, out _);
            var other = Evolve(2, out _);
            Assert.That(Genes(one), Is.EqualTo(Genes(two)));
            Assert.That(Genes(one), Is.Not.EqualTo(Genes(other)));
            for (int g = 1; g < bestOne.Count; g++) Assert.That(bestOne[g], Is.GreaterThanOrEqualTo(bestOne[g - 1]));
            Assert.That(bestOne[bestOne.Count - 1], Is.GreaterThan(bestOne[0]));
        }

        // Fitness is the sum of the normalised genes, so it depends on the genome only.
        static Genome[] Evolve(ulong seed, out List<float> best)
        {
            var settings = new GaSettings { PopulationSize = 30 };
            var population = GeneticAlgorithm.CreatePopulation(settings, ControllerKind.Sine, 0, new Rng(Seeds.Derive(seed, 0)));
            best = new List<float>();
            for (int g = 1; ; g++)
            {
                var fitness = new float[30];
                for (int i = 0; i < 30; i++)
                {
                    fitness[i] = Sum(GenomeBounds.Body, population[i].GetBodyGenes())
                        + Sum(ControllerRanges(population[i]), population[i].GetControllerGenes());
                }
                var sorted = (float[])fitness.Clone();
                Array.Sort(sorted);
                best.Add(sorted[29]);
                if (g > 20) return population;
                population = GeneticAlgorithm.NextGeneration(population, fitness, settings, new Rng(Seeds.Derive(seed, (ulong)g)));
            }
        }

        static float Sum(IReadOnlyList<GeneRange> ranges, float[] genes)
        {
            float sum = 0;
            for (int i = 0; i < genes.Length; i++) sum += (genes[i] - ranges[i].Min) / (ranges[i].Max - ranges[i].Min);
            return sum;
        }
    }
}
