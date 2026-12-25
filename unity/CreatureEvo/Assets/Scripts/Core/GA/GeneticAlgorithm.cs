using System;
using System.Collections.Generic;
using System.Linq;
using Evo.Core.Genomes;

namespace Evo.Core.GA
{
    public static class GeneticAlgorithm
    {
        public static Genome[] CreatePopulation(GaSettings settings, ControllerKind kind, int hidden, Rng rng)
        {
            var population = new Genome[settings.PopulationSize];
            for (int i = 0; i < population.Length; i++)
            {
                population[i] = GenomeFactory.Random(kind, hidden, rng);
                if (settings.FreezeBody)
                    population[i].SetBodyGenes(GenomeFactory.Reference().GetBodyGenes());
            }

            return population;
        }

        public static Genome[] NextGeneration(
            IReadOnlyList<Genome> population, IReadOnlyList<float> fitness, GaSettings settings, Rng rng)
        {
            if (fitness.Count != population.Count)
                throw new ArgumentException(
                    $"Expected {population.Count} fitness values, got {fitness.Count}.", nameof(fitness));
            if (fitness.Any(value => float.IsNaN(value) || float.IsInfinity(value)))
                throw new ArgumentException("Fitness must be finite.", nameof(fitness));

            ControllerGene controller = population[0].Controller;
            IReadOnlyList<GeneRange> controllerRanges = GenomeBounds.Controller(controller.Kind, controller.Hidden);

            // OrderByDescending is stable, so the lower index wins a tie as in the tournament.
            var next = Enumerable.Range(0, population.Count)
                .OrderByDescending(i => fitness[i])
                .Take(Math.Min(settings.EliteCount, settings.PopulationSize))
                .Select(i => population[i].Clone())
                .ToList();

            while (next.Count < settings.PopulationSize)
            {
                Genome first = population[Operators.Tournament(fitness, settings.TournamentSize, rng)];
                Genome second = population[Operators.Tournament(fitness, settings.TournamentSize, rng)];
                Genome child = first.Clone();

                if (!settings.FreezeBody)
                    child.SetBodyGenes(Breed(
                        first.GetBodyGenes(), second.GetBodyGenes(),
                        GenomeBounds.Body, settings.Body, settings.Crossover, rng));
                child.SetControllerGenes(Breed(
                    first.GetControllerGenes(), second.GetControllerGenes(),
                    controllerRanges, settings.Controller, settings.Crossover, rng));

                next.Add(child);
            }

            return next.ToArray();
        }

        // Without crossover the first parent's gene array is mutated; it is already a copy.
        private static float[] Breed(
            float[] first, float[] second, IReadOnlyList<GeneRange> ranges,
            MutationSettings mutation, bool crossover, Rng rng)
        {
            float[] genes = crossover ? Operators.Crossover(first, second, rng) : first;
            Operators.Mutate(genes, ranges, mutation, rng);
            return genes;
        }
    }
}
