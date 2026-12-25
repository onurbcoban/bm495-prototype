using System;
using System.Collections.Generic;
using Evo.Core.Genomes;

namespace Evo.Core.GA
{
    public static class Operators
    {
        // Picks with replacement; returns the winner's index, the lower one on a tie.
        public static int Tournament(IReadOnlyList<float> fitness, int size, Rng rng)
        {
            int best = rng.NextInt(fitness.Count);
            for (int i = 1; i < size; i++)
            {
                int other = rng.NextInt(fitness.Count);
                if (fitness[other] > fitness[best] || (fitness[other] == fitness[best] && other < best))
                    best = other;
            }

            return best;
        }

        public static float[] Crossover(float[] a, float[] b, Rng rng)
        {
            var child = new float[a.Length];
            for (int i = 0; i < child.Length; i++)
                child[i] = rng.NextDouble() < 0.5 ? a[i] : b[i];

            return child;
        }

        public static void Mutate(float[] genes, IReadOnlyList<GeneRange> ranges, MutationSettings settings, Rng rng)
        {
            for (int i = 0; i < genes.Length; i++)
            {
                if (rng.NextDouble() >= settings.Rate)
                    continue;

                GeneRange range = ranges[i];
                double span = (double)range.Max - range.Min;
                double value = genes[i] + rng.NextGaussian() * settings.Sigma * span;
                if (range.Wraps)
                    value -= span * Math.Floor((value - range.Min) / span);

                genes[i] = (float)Math.Max(range.Min, Math.Min(range.Max, value));
            }
        }
    }
}
