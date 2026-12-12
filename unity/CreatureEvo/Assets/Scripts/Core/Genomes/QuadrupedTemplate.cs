namespace Evo.Core.Genomes
{
    public static class QuadrupedTemplate
    {
        public const int LegCount = 4;
        public const int JointCount = 2 * LegCount;
        public const int PartCount = JointCount + 1;
        public const int NetInputCount = 20;

        public static int UpperPart(int leg) => 1 + 2 * leg;

        public static int LowerPart(int leg) => 2 + 2 * leg;

        public static Genome CreateEmpty(ControllerKind kind, int hidden)
        {
            var parts = new PartGene[PartCount];
            parts[0] = new PartGene(0, -1, Face.None, Axis.Z);
            for (int leg = 0; leg < LegCount; leg++)
            {
                int upper = UpperPart(leg);
                int lower = LowerPart(leg);
                parts[upper] = new PartGene(upper, 0, Face.NegY, Axis.Z);
                parts[lower] = new PartGene(lower, upper, Face.NegY, Axis.Z);
            }

            return new Genome(parts, new ControllerGene(kind, hidden));
        }
    }
}
