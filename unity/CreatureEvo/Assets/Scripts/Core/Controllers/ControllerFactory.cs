using Evo.Core.Genomes;

namespace Evo.Core.Controllers
{
    public static class ControllerFactory
    {
        public static IController Create(Genome genome)
        {
            return genome.Controller.Kind == ControllerKind.Sine
                ? (IController)new SineController(genome)
                : new NeuralController(genome);
        }
    }
}
