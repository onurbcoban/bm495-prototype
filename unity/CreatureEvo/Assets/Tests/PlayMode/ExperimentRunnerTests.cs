using System;
using System.Globalization;
using System.IO;
using System.Linq;
using Evo.Core;
using Evo.Core.Config;
using Evo.Core.Fitness;
using Evo.Core.GA;
using Evo.Core.Genomes;
using Evo.Core.IO;
using Evo.Runner;
using NUnit.Framework;

namespace Evo.Sim.Tests
{
    public class ExperimentRunnerTests : PhysicsTestBase
    {
        private const int Population = 6;

        private string _root;

        [SetUp]
        public void SetUp() => _root = Path.Combine(Path.GetTempPath(), "evo_runner_" + Guid.NewGuid().ToString("N"));

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(_root))
                Directory.Delete(_root, true);
        }

        private static string Config(int generations = 3, int seed = 1, string extra = "") =>
            "{\n  \"id\": \"small\", \"seed\": " + seed + ", \"generations\": " + generations +
            ", \"population_size\": " + Population + ",\n  \"fitness\": { \"duration\": 1, \"warmup\": 0.2 }, " +
            "\"early_stop\": { \"enabled\": false }" + extra + "\n}";

        private string Run(string json) => ExperimentRunner.Run(json, _root);

        private static string[] Rows(string directory, string file) =>
            File.ReadAllLines(Path.Combine(directory, file)).Skip(1).ToArray();

        private static string[] BestFiles(string directory) =>
            Directory.GetFiles(Path.Combine(directory, "best"), "*.json")
                .Select(Path.GetFileName).OrderBy(name => name, StringComparer.Ordinal).ToArray();

        private static Genome Best(string directory, string file) =>
            GenomeFile.FromJson(File.ReadAllText(Path.Combine(directory, "best", file)));

        [Test]
        public void Writes_the_result_files()
        {
            string json = Config();

            string directory = Run(json);

            Assert.AreEqual(Path.GetFullPath(_root), Path.GetDirectoryName(Path.GetFullPath(directory)));
            Assert.AreEqual(json, File.ReadAllText(Path.Combine(directory, "config.json")));
            Assert.AreEqual(1 + 3, File.ReadAllLines(Path.Combine(directory, "generations.csv")).Length);
            Assert.AreEqual(1 + 3 * Population, File.ReadAllLines(Path.Combine(directory, "individuals.csv")).Length);
            CollectionAssert.AreEqual(
                new[] { "gen_0000.json", "gen_0001.json", "gen_0002.json" }, BestFiles(directory));
        }

        [Test]
        public void Fitness_column_is_the_formula_of_the_other_columns()
        {
            string json = Config().Replace("\"warmup\": 0.2", "\"warmup\": 0.2, \"w_slip\": 0.5");
            FitnessSettings settings = ConfigLoader.Parse(json).Fitness;
            Assert.AreEqual(0.5f, (float)settings.SlipWeight);
            string directory = Run(json);
            string[] names = File.ReadLines(Path.Combine(directory, "individuals.csv")).First().Split(',');
            bool slipped = false;

            foreach (string row in Rows(directory, "individuals.csv"))
            {
                string[] cells = row.Split(',');
                double Cell(string name) => double.Parse(cells[Array.IndexOf(names, name)], CultureInfo.InvariantCulture);
                var measurement = new Measurement
                {
                    Dx = Cell("dx"),
                    FallenSeconds = Cell("t_fallen"),
                    AirborneSeconds = Cell("t_airborne"),
                    TorsoSeconds = Cell("t_torso"),
                    Slip = Cell("slip"),
                    Invalid = Cell("invalid") != 0
                };

                Assert.AreEqual(WalkingFitness.Of(measurement, settings), (float)Cell("fitness"), row);
                slipped |= measurement.Slip > 0;
            }

            Assert.IsTrue(slipped, "no individual slipped");
        }

        [Test]
        public void Matches_a_hand_written_loop()
        {
            string json = Config();
            string[] rows = Rows(Run(json), "individuals.csv");

            ExperimentConfig config = ConfigLoader.Parse(json);
            Genome[] population = GeneticAlgorithm.CreatePopulation(
                config.Ga, config.Controller, config.NnHidden, new Rng(Seeds.Derive(config.Seed, 0)));
            using (var evaluator = new Evaluator(config.Sim, config.Fitness))
            {
                for (int g = 0; g < config.Generations; g++)
                {
                    Measurement[] measurements = evaluator.Evaluate(population);
                    float[] fitness = measurements.Select(m => WalkingFitness.Of(m, config.Fitness)).ToArray();
                    for (int i = 0; i < Population; i++)
                    {
                        string[] cells = rows[g * Population + i].Split(',');
                        Assert.AreEqual(fitness[i], float.Parse(cells[2], CultureInfo.InvariantCulture), $"{g},{i}");
                        Assert.AreEqual(measurements[i].Dx, double.Parse(cells[3], CultureInfo.InvariantCulture), $"{g},{i}");
                    }

                    population = GeneticAlgorithm.NextGeneration(
                        population, fitness, config.Ga, new Rng(Seeds.Derive(config.Seed, (ulong)(g + 1))));
                }
            }
        }

        [Test]
        public void Same_config_gives_the_same_results_and_another_seed_does_not()
        {
            string first = Run(Config());
            string second = Run(Config());
            string other = Run(Config(seed: 2));

            Assert.AreNotEqual(first, second);
            CollectionAssert.AreEqual(
                File.ReadAllBytes(Path.Combine(first, "individuals.csv")),
                File.ReadAllBytes(Path.Combine(second, "individuals.csv")));
            CollectionAssert.AreEqual(BestFiles(first), BestFiles(second));
            foreach (string name in BestFiles(first))
                CollectionAssert.AreEqual(
                    File.ReadAllBytes(Path.Combine(first, "best", name)),
                    File.ReadAllBytes(Path.Combine(second, "best", name)), name);
            // The last column is eval_seconds.
            CollectionAssert.AreEqual(
                Rows(first, "generations.csv").Select(row => row.Substring(0, row.LastIndexOf(','))),
                Rows(second, "generations.csv").Select(row => row.Substring(0, row.LastIndexOf(','))));
            CollectionAssert.AreNotEqual(Rows(first, "individuals.csv"), Rows(other, "individuals.csv"));
        }

        [Test]
        public void Eval_seconds_is_positive()
        {
            string[] rows = Rows(Run(Config()), "generations.csv");

            Assert.AreEqual(3, rows.Length);
            foreach (string row in rows)
                Assert.Greater(double.Parse(row.Split(',').Last(), CultureInfo.InvariantCulture), 0, row);
        }

        [Test]
        public void Best_never_decreases_without_lane_spacing()
        {
            string[] rows = Rows(Run(Config(generations: 5, extra: ", \"sim\": { \"lane_spacing\": 0 }")),
                "generations.csv");

            float[] best = rows.Select(row => float.Parse(row.Split(',')[1], CultureInfo.InvariantCulture)).ToArray();
            Assert.AreEqual(5, best.Length);
            for (int g = 1; g < best.Length; g++)
                Assert.GreaterOrEqual(best[g], best[g - 1], $"generation {g}");
        }

        [Test]
        public void Starts_from_copies_of_the_reference()
        {
            string directory = Run(Config(extra: ", \"start_from_reference\": true"));

            // Everything but the index column.
            string[] first = Rows(directory, "individuals.csv").Take(Population)
                .Select(row => string.Join(",", row.Split(',').Where((_, column) => column != 1))).ToArray();
            Assert.AreEqual(Population, first.Length);
            Assert.AreEqual(1, first.Distinct().Count(), string.Join("\n", first));
            Genome best = Best(directory, "gen_0000.json");
            Genome reference = GenomeFactory.Reference();
            CollectionAssert.AreEqual(reference.GetBodyGenes(), best.GetBodyGenes());
            CollectionAssert.AreEqual(reference.GetControllerGenes(), best.GetControllerGenes());
        }

        [Test]
        public void Runs_a_neural_net_experiment()
        {
            string directory = Run(Config(extra: ", \"controller\": \"nn\", \"nn_hidden\": 4"));

            Assert.AreEqual(3, Rows(directory, "generations.csv").Length);
            Genome best = Best(directory, "gen_0002.json");
            Assert.AreEqual(ControllerKind.NeuralNet, best.Controller.Kind);
            Assert.AreEqual(4, best.Controller.Hidden);
        }

        [Test]
        public void Invalid_config_writes_nothing()
        {
            Assert.Throws<ArgumentException>(() => Run(Config(generations: 0)));

            Assert.IsFalse(Directory.Exists(_root));
        }
    }
}
