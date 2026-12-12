namespace Evo.Core
{
    public static class Seeds
    {
        public static ulong Derive(ulong seed, ulong stream)
        {
            return new Rng(new Rng(seed).NextULong() ^ stream).NextULong();
        }
    }
}
