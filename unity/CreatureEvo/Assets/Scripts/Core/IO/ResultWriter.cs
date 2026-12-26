using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Evo.Core.Config;
using Evo.Core.Fitness;
using Evo.Core.GA;
using Evo.Core.Genomes;

namespace Evo.Core.IO
{
    public sealed class ResultWriter : IDisposable
    {
        private readonly ExperimentConfig _config;
        private readonly string _bestDirectory;
        private readonly StreamWriter _generations;
        private readonly StreamWriter _individuals;

        // configJson: the text the experiment was loaded from, stored unchanged.
        public ResultWriter(string directory, ExperimentConfig config, string configJson)
        {
            _config = config;
            _bestDirectory = Path.Combine(directory, "best");

            WriteNew(Path.Combine(directory, "config.json"), configJson);
            try
            {
                _generations = CreateNew(Path.Combine(directory, "generations.csv"));
                _individuals = CreateNew(Path.Combine(directory, "individuals.csv"));
                Directory.CreateDirectory(_bestDirectory);

                _generations.WriteLine("generation,best,mean,worst,std,diversity,invalid,sim_steps,eval_seconds");
                _individuals.WriteLine("generation,index,fitness,dx,horizontal,t_fallen,t_airborne,t_torso,slip,foot_0,foot_1,foot_2,foot_3,invalid,early,steps");
                Flush();
            }
            catch
            {
                Dispose();
                throw;
            }
        }

        public void WriteGeneration(int generation, IReadOnlyList<Genome> population,
            IReadOnlyList<Measurement> measurements, IReadOnlyList<float> fitness, double evalSeconds)
        {
            if (measurements.Count != population.Count || fitness.Count != population.Count)
                throw new ArgumentException("Population, measurements and fitness must have the same length.");

            GenerationStats stats = GenerationStats.From(fitness, _config.Fitness.InvalidFitness);
            double diversity = Diversity.Of(population);
            long steps = measurements.Sum(m => (long)m.Steps);

            int best = 0;
            for (int i = 0; i < population.Count; i++)
            {
                Measurement m = measurements[i];
                _individuals.WriteLine(FormattableString.Invariant(
                    $"{generation},{i},{fitness[i]:R},{m.Dx:R},{m.Horizontal:R},{m.FallenSeconds:R},{m.AirborneSeconds:R},{m.TorsoSeconds:R},{m.Slip:R},{string.Join(",", m.FootSteps)},{(m.Invalid ? 1 : 0)},{(m.StoppedEarly ? 1 : 0)},{m.Steps}"));
                if (fitness[i] > fitness[best])
                    best = i;
            }

            WriteNew(Path.Combine(_bestDirectory, FormattableString.Invariant($"gen_{generation:D4}.json")),
                GenomeFile.ToJson(population[best], _config.Id, generation, _config.Seed, fitness[best]));

            // Last, so that a generation with a row here is complete.
            _generations.WriteLine(FormattableString.Invariant(
                $"{generation},{stats.Best:R},{stats.Mean:R},{stats.Worst:R},{stats.Std:R},{diversity:R},{stats.Invalid},{steps},{evalSeconds:R}"));
            Flush();
        }

        public void Dispose()
        {
            _individuals?.Dispose();
            _generations?.Dispose();
        }

        private void Flush()
        {
            _individuals.Flush();
            _generations.Flush();
        }

        // CreateNew: an earlier run's result is never overwritten.
        private static StreamWriter CreateNew(string path) =>
            new StreamWriter(new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.Read),
                new UTF8Encoding(false)) { NewLine = "\n" };

        private static void WriteNew(string path, string text)
        {
            using (StreamWriter writer = CreateNew(path))
                writer.Write(text);
        }
    }
}
