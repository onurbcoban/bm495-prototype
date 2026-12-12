using System;

namespace Evo.Core.Genomes
{
    public sealed class ControllerGene
    {
        public ControllerKind Kind { get; }
        public int Hidden { get; }
        public float Frequency;
        public float[] Weights { get; }

        public ControllerGene(ControllerKind kind, int hidden)
        {
            if (kind == ControllerKind.NeuralNet ? hidden < 1 : hidden != 0)
                throw new ArgumentException($"Invalid hidden size {hidden} for {kind}.", nameof(hidden));

            Kind = kind;
            Hidden = hidden;
            // Input-to-hidden and hidden-to-output matrices, each with its biases.
            Weights = new float[hidden == 0
                ? 0
                : (QuadrupedTemplate.NetInputCount * hidden + hidden)
                    + (hidden * QuadrupedTemplate.JointCount + QuadrupedTemplate.JointCount)];
        }

        public ControllerGene Clone()
        {
            var clone = new ControllerGene(Kind, Hidden) { Frequency = Frequency };
            Array.Copy(Weights, clone.Weights, Weights.Length);
            return clone;
        }
    }
}
