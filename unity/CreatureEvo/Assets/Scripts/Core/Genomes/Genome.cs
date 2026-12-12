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

        public Genome Clone()
        {
            return new Genome(_parts.Select(part => part.Clone()).ToArray(), Controller.Clone());
        }
    }
}
