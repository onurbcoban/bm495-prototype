using System;
using System.Collections.Generic;
using T = Evo.Core.Genomes.QuadrupedTemplate;

namespace Evo.Core.Genomes
{
    public static class GenomeBounds
    {
        public static IReadOnlyList<GeneRange> Body { get; } = BuildBody();

        public static IReadOnlyList<GeneRange> Controller(ControllerKind kind, int hidden)
        {
            // Also validates the kind and hidden size.
            int weightCount = new ControllerGene(kind, hidden).Weights.Length;

            var ranges = new List<GeneRange> { T.Frequency };
            if (kind == ControllerKind.Sine)
            {
                for (int joint = 0; joint < T.JointCount; joint++)
                    ranges.AddRange(new[] { T.Amplitude, T.Phase, T.Offset });
            }
            else
            {
                for (int i = 0; i < weightCount; i++)
                    ranges.Add(T.Weight);
            }

            return ranges;
        }

        private static IReadOnlyList<GeneRange> BuildBody()
        {
            var ranges = new List<GeneRange> { T.TorsoX, T.TorsoY, T.TorsoZ };
            for (int leg = 0; leg < T.LegCount; leg++)
                ranges.AddRange(new[]
                {
                    T.Attach, T.Attach, T.LegLength, T.LegLength,
                    T.LegThickness, T.LegThickness, T.JointLimit, T.JointLimit
                });

            return Array.AsReadOnly(ranges.ToArray());
        }
    }
}
