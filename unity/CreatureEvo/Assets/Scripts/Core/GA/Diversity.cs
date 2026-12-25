using System;
using System.Collections.Generic;
using System.Linq;
using Evo.Core.Genomes;

namespace Evo.Core.GA
{
    public static class Diversity
    {
        // Mean pairwise Euclidean distance of range-normalized genes, divided by sqrt(gene count).
        public static double Of(IReadOnlyList<Genome> population)
        {
            if (population.Count < 2)
                return 0;

            ControllerGene controller = population[0].Controller;
            GeneRange[] ranges = GenomeBounds.Body
                .Concat(GenomeBounds.Controller(controller.Kind, controller.Hidden))
                .ToArray();
            double[][] genes = population.Select(genome => Normalize(genome, ranges)).ToArray();

            double sum = 0;
            for (int a = 0; a < genes.Length; a++)
                for (int b = a + 1; b < genes.Length; b++)
                    sum += Distance(genes[a], genes[b]);

            double pairs = genes.Length * (genes.Length - 1) / 2.0;
            return sum / pairs / Math.Sqrt(ranges.Length);
        }

        private static double[] Normalize(Genome genome, GeneRange[] ranges)
        {
            return genome.GetBodyGenes()
                .Concat(genome.GetControllerGenes())
                .Select((gene, i) => ((double)gene - ranges[i].Min) / ((double)ranges[i].Max - ranges[i].Min))
                .ToArray();
        }

        private static double Distance(double[] first, double[] second)
        {
            double squared = 0;
            for (int i = 0; i < first.Length; i++)
                squared += (first[i] - second[i]) * (first[i] - second[i]);

            return Math.Sqrt(squared);
        }
    }
}
