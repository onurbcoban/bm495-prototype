namespace Evo.Core.Genomes
{
    public readonly struct GeneRange
    {
        public readonly float Min, Max;
        // Circular genes wrap around instead of being clamped.
        public readonly bool Wraps;

        public GeneRange(float min, float max, bool wraps = false)
        {
            Min = min;
            Max = max;
            Wraps = wraps;
        }
    }
}
