using System;
using System.Collections.Generic;
using System.Linq;

namespace Evo.Core.Genomes
{
    public sealed class Genome
    {
        private readonly PartGene[] _parts;

        public IReadOnlyList<PartGene> Parts => _parts;
        public ControllerGene Controller { get; }

        public Genome(IReadOnlyList<PartGene> parts, ControllerGene controller)
        {
            if (parts.Count != QuadrupedTemplate.PartCount)
                throw new ArgumentException(
                    $"Expected {QuadrupedTemplate.PartCount} parts, got {parts.Count}.", nameof(parts));

            _parts = parts.ToArray();
            Controller = controller;
        }

        public float[] GetBodyGenes()
        {
            var genes = new float[QuadrupedTemplate.BodyGeneCount];
            TransferBody(genes, write: false);
            return genes;
        }

        public void SetBodyGenes(float[] genes)
        {
            RequireLength(genes, QuadrupedTemplate.BodyGeneCount);
            TransferBody(genes, write: true);
        }

        public float[] GetControllerGenes()
        {
            var genes = new float[ControllerGeneCount];
            TransferController(genes, write: false);
            return genes;
        }

        public void SetControllerGenes(float[] genes)
        {
            RequireLength(genes, ControllerGeneCount);
            TransferController(genes, write: true);
        }

        private int ControllerGeneCount => Controller.Kind == ControllerKind.Sine
            ? 1 + 3 * QuadrupedTemplate.JointCount
            : 1 + Controller.Weights.Length;

        // Reading and writing share these two methods, so the gene order cannot drift apart.
        private void TransferBody(float[] genes, bool write)
        {
            int i = 0;
            PartGene torso = _parts[0];
            Transfer(ref torso.SizeX, genes, ref i, write);
            Transfer(ref torso.SizeY, genes, ref i, write);
            Transfer(ref torso.SizeZ, genes, ref i, write);

            for (int leg = 0; leg < QuadrupedTemplate.LegCount; leg++)
            {
                PartGene upper = _parts[QuadrupedTemplate.UpperPart(leg)];
                PartGene lower = _parts[QuadrupedTemplate.LowerPart(leg)];
                Transfer(ref upper.AnchorU, genes, ref i, write);
                Transfer(ref upper.AnchorV, genes, ref i, write);
                Transfer(ref upper.SizeY, genes, ref i, write);
                Transfer(ref lower.SizeY, genes, ref i, write);
                Transfer(ref upper.SizeX, genes, ref i, write);
                Transfer(ref lower.SizeX, genes, ref i, write);
                Transfer(ref upper.JointLimit, genes, ref i, write);
                Transfer(ref lower.JointLimit, genes, ref i, write);
                if (!write)
                    continue;

                // One thickness gene gives a square cross section.
                upper.SizeZ = upper.SizeX;
                lower.SizeZ = lower.SizeX;
            }
        }

        private void TransferController(float[] genes, bool write)
        {
            int i = 0;
            Transfer(ref Controller.Frequency, genes, ref i, write);

            if (Controller.Kind == ControllerKind.NeuralNet)
            {
                float[] weights = Controller.Weights;
                for (int w = 0; w < weights.Length; w++)
                    Transfer(ref weights[w], genes, ref i, write);
                return;
            }

            for (int part = 1; part < _parts.Length; part++)
            {
                Transfer(ref _parts[part].Amplitude, genes, ref i, write);
                Transfer(ref _parts[part].Phase, genes, ref i, write);
                Transfer(ref _parts[part].Offset, genes, ref i, write);
            }
        }

        private static void Transfer(ref float value, float[] genes, ref int index, bool write)
        {
            if (write)
                value = genes[index++];
            else
                genes[index++] = value;
        }

        private static void RequireLength(float[] genes, int expected)
        {
            if (genes.Length != expected)
                throw new ArgumentException($"Expected {expected} genes, got {genes.Length}.", nameof(genes));
        }

        public Genome Clone()
        {
            return new Genome(_parts.Select(part => part.Clone()).ToArray(), Controller.Clone());
        }
    }
}
