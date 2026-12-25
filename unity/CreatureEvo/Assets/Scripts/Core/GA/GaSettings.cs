namespace Evo.Core.GA
{
    public sealed class GaSettings
    {
        public int PopulationSize = 100;
        public int TournamentSize = 3;
        public int EliteCount = 2;
        public bool Crossover = true;
        public bool FreezeBody;
        public MutationSettings Body = new MutationSettings { Rate = 0.05, Sigma = 0.1 };
        public MutationSettings Controller = new MutationSettings { Rate = 0.10, Sigma = 0.2 };
    }
}
