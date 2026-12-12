namespace Evo.Core.Genomes
{
    public readonly struct GeneRange
    {
        public readonly float Min, Max;

        public GeneRange(float min, float max)
        {
            Min = min;
            Max = max;
        }
    }
}
