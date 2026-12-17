using System;
using System.Collections.Generic;
using System.Linq;
using T = Evo.Core.Genomes.QuadrupedTemplate;

namespace Evo.Core.Genomes
{
    public static class GenomeFactory
    {
        // Body before controller, in gene order: changing this changes the genome a seed produces.
        public static Genome Random(ControllerKind kind, int hidden, Rng rng)
        {
            Genome genome = T.CreateEmpty(kind, hidden);
            genome.SetBodyGenes(Draw(GenomeBounds.Body, rng));
            genome.SetControllerGenes(Draw(GenomeBounds.Controller(kind, hidden), rng));
            return genome;
        }

        public static Genome Reference()
        {
            var body = new List<float> { T.ReferenceTorsoX, T.ReferenceTorsoY, T.ReferenceTorsoZ };
            var controller = new List<float> { T.ReferenceFrequency };
            for (int leg = 0; leg < T.LegCount; leg++)
            {
                float u = leg < 2 ? T.ReferenceAttach : -T.ReferenceAttach;
                float v = leg % 2 == 0 ? T.ReferenceAttach : -T.ReferenceAttach;
                body.AddRange(new[]
                {
                    u, v, T.ReferenceLegLength, T.ReferenceLegLength,
                    T.ReferenceUpperThickness, T.ReferenceLowerThickness,
                    T.ReferenceJointLimit, T.ReferenceJointLimit
                });

                // Trot: diagonal legs (0 and 3, 1 and 2) move together.
                float hipPhase = leg == 1 || leg == 2 ? (float)Math.PI : 0f;
                controller.AddRange(new[]
                {
                    T.ReferenceHipAmplitude, hipPhase, 0f,
                    T.ReferenceKneeAmplitude, hipPhase + T.ReferenceKneeLag, 0f
                });
            }

            Genome genome = T.CreateEmpty(ControllerKind.Sine, 0);
            genome.SetBodyGenes(body.ToArray());
            genome.SetControllerGenes(controller.ToArray());
            return genome;
        }

        private static float[] Draw(IReadOnlyList<GeneRange> ranges, Rng rng)
        {
            return ranges.Select(range => rng.Range(range.Min, range.Max)).ToArray();
        }
    }
}
