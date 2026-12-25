using Evo.Core.Fitness;
using Evo.Core.GA;
using Evo.Core.Genomes;

namespace Evo.Core.Config
{
    public sealed class ExperimentConfig
    {
        public string Id;
        public ulong Seed = 1;
        public int Generations = 100;
        public ControllerKind Controller = ControllerKind.Sine;
        public int NnHidden;    // 0 for the sine controller
        public bool StartFromReference;     // generation 0 is population_size copies of the reference creature
        public GaSettings Ga = new GaSettings();
        public FitnessSettings Fitness = new FitnessSettings();
        public SimSettings Sim = new SimSettings();
    }
}
