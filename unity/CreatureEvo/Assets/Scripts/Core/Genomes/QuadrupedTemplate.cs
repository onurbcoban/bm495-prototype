namespace Evo.Core.Genomes
{
    public static class QuadrupedTemplate
    {
        public const int LegCount = 4;
        public const int JointCount = 2 * LegCount;
        public const int PartCount = JointCount + 1;
        public const int NetInputCount = 20;
        // The last two network inputs are the clock, which the controller derives itself.
        public const int SensorCount = NetInputCount - 2;
        public const int BodyGeneCount = 3 + 8 * LegCount;

        public const float Density = 1000f;
        public const float SpawnClearance = 0.01f;
        // A part whose lowest point is below this height touches the ground.
        public const float ContactHeight = 0.02f;
        // ContactHeight is lenient: a foot swinging low counts as touching. This one means resting or scraping.
        public const float GroundedHeight = 0.005f;
        // A foot must rise this far for the move to count as a step.
        public const float StepHeight = 0.01f;

        public static readonly GeneRange TorsoX = new GeneRange(0.2f, 0.6f);
        public static readonly GeneRange TorsoY = new GeneRange(0.1f, 0.3f);
        public static readonly GeneRange TorsoZ = new GeneRange(0.2f, 0.6f);
        public static readonly GeneRange Attach = new GeneRange(-0.45f, 0.45f);
        public static readonly GeneRange LegLength = new GeneRange(0.1f, 0.35f);
        public static readonly GeneRange LegThickness = new GeneRange(0.04f, 0.12f);
        public static readonly GeneRange JointLimit = new GeneRange(0.17f, 1.57f);

        public static readonly GeneRange Frequency = new GeneRange(0.3f, 3f);
        public static readonly GeneRange Amplitude = new GeneRange(0f, 1f);
        public static readonly GeneRange Phase = new GeneRange(0f, (float)(2 * System.Math.PI), wraps: true);
        public static readonly GeneRange Offset = new GeneRange(-1f, 1f);
        public static readonly GeneRange Weight = new GeneRange(-3f, 3f);

        // Hand-tuned reference creature.
        public const float ReferenceTorsoX = 0.4f;
        public const float ReferenceTorsoY = 0.15f;
        public const float ReferenceTorsoZ = 0.3f;
        public const float ReferenceAttach = 0.4f;
        public const float ReferenceLegLength = 0.25f;
        public const float ReferenceUpperThickness = 0.08f;
        public const float ReferenceLowerThickness = 0.06f;
        public const float ReferenceJointLimit = 0.785f;
        public const float ReferenceFrequency = 1f;
        public const float ReferenceHipAmplitude = 0.6f;
        public const float ReferenceKneeAmplitude = 0.4f;
        public const float ReferenceKneeLag = (float)(System.Math.PI / 2);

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
