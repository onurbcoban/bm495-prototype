using System;
using Evo.Core.Genomes;

namespace Evo.Core.Controllers
{
    public sealed class SineController : IController
    {
        private readonly Genome _genome;

        public SineController(Genome genome)
        {
            _genome = genome;
        }

        public void ComputeTargets(double time, float[] sensors, float[] targets)
        {
            double cycle = 2 * Math.PI * _genome.Controller.Frequency * time;
            for (int joint = 0; joint < QuadrupedTemplate.JointCount; joint++)
            {
                // Joint j belongs to part j + 1; part 0 is the torso.
                PartGene part = _genome.Parts[joint + 1];
                double wave = part.Amplitude * Math.Sin(cycle + part.Phase) + part.Offset;
                targets[joint] = (float)(part.JointLimit * Math.Max(-1.0, Math.Min(1.0, wave)));
            }
        }
    }
}
