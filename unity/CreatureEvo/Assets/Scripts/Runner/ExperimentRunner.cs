using System;
using System.Diagnostics;
using System.Linq;
using Evo.Core;
using Evo.Core.Config;
using Evo.Core.Fitness;
using Evo.Core.GA;
using Evo.Core.Genomes;
using Evo.Core.IO;
using Evo.Sim;

namespace Evo.Runner
{
    public static class ExperimentRunner
    {
        // Play mode or a player only, like Evaluator. Returns the run's directory, created under outputRoot.
        public static string Run(string configJson, string outputRoot)
        {
            ExperimentConfig config = ConfigLoader.Parse(configJson);
            string directory = RunDirectory.Create(outputRoot, config.Id, config.Seed, DateTime.Now);

            using (var writer = new ResultWriter(directory, config, configJson))
            using (var evaluator = new Evaluator(config.Sim, config.Fitness))
            {
                Genome[] population = config.StartFromReference
                    ? Enumerable.Range(0, config.Ga.PopulationSize).Select(_ => GenomeFactory.Reference()).ToArray()
                    : GeneticAlgorithm.CreatePopulation(
                        config.Ga, config.Controller, config.NnHidden, new Rng(Seeds.Derive(config.Seed, 0)));

                for (int g = 0; g < config.Generations; g++)
                {
                    var watch = Stopwatch.StartNew();
                    Measurement[] measurements = evaluator.Evaluate(population);
                    watch.Stop();

                    float[] fitness = measurements.Select(m => WalkingFitness.Of(m, config.Fitness)).ToArray();
                    writer.WriteGeneration(g, population, measurements, fitness, watch.Elapsed.TotalSeconds);

                    if (g < config.Generations - 1)
                        population = GeneticAlgorithm.NextGeneration(
                            population, fitness, config.Ga, new Rng(Seeds.Derive(config.Seed, (ulong)(g + 1))));
                }
            }

            return directory;
        }
    }
}
