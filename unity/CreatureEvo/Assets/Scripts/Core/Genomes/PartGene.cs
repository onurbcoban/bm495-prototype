namespace Evo.Core.Genomes
{
    public sealed class PartGene
    {
        public int Id { get; }
        public int Parent { get; }
        public Face Face { get; }
        public Axis JointAxis { get; }

        // Anchor is relative to the parent face's edge lengths; sizes are metres, angles radians.
        public float AnchorU, AnchorV;
        public float SizeX, SizeY, SizeZ;
        public float JointLimit;
        public float Amplitude, Phase, Offset;

        public PartGene(int id, int parent, Face face, Axis jointAxis)
        {
            Id = id;
            Parent = parent;
            Face = face;
            JointAxis = jointAxis;
        }

        public PartGene Clone()
        {
            return (PartGene)MemberwiseClone();
        }
    }
}
