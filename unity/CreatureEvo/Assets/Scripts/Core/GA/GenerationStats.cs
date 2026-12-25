using System;
using System.Collections.Generic;
using System.Linq;

namespace Evo.Core.GA
{
    public sealed class GenerationStats
    {
        public double Best, Mean, Worst, Std;
        public int Invalid;

        public static GenerationStats From(IReadOnlyList<float> fitness, float invalidFitness)
        {
            if (fitness.Count == 0)
                throw new ArgumentException("Fitness is empty.", nameof(fitness));

            double[] valid = fitness.Where(value => value != invalidFitness).Select(value => (double)value).ToArray();
            var stats = new GenerationStats { Invalid = fitness.Count - valid.Length };
            if (valid.Length == 0)
            {
                stats.Best = stats.Mean = stats.Worst = invalidFitness;
                return stats;
            }

            double mean = valid.Average();
            stats.Best = valid.Max();
            stats.Mean = mean;
            stats.Worst = valid.Min();
            stats.Std = Math.Sqrt(valid.Average(value => (value - mean) * (value - mean)));
            return stats;
        }
    }
}
