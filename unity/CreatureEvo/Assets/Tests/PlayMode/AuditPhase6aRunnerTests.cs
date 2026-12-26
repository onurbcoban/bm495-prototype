using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using Evo.Core;
using Evo.Core.Config;
using Evo.Core.Fitness;
using Evo.Core.GA;
using Evo.Core.Genomes;
using Evo.Core.IO;
using Evo.Runner;
using NUnit.Framework;
using UnityEngine;

namespace Evo.Sim.Tests
{
    // Expected values come from the phase 6a specification, section 3, and the output file section of appendix A.
    public class AuditPhase6aRunnerTests
    {
        const string GenerationsHeader = "generation,best,mean,worst,std,diversity,invalid,sim_steps,eval_seconds";
        const string IndividualsHeader =
            "generation,index,fitness,dx,horizontal,t_fallen,t_airborne,t_torso,slip,foot_0,foot_1,foot_2,foot_3,invalid,early,steps";

        SimulationMode _mode;
        string _root;

        [SetUp]
        public void SetUp()
        {
            _mode = Physics.simulationMode;
            Physics.simulationMode = SimulationMode.Script;
            _root = Path.Combine(Path.GetTempPath(), "evo-audit6a-" + Guid.NewGuid().ToString("N"));
        }

        [TearDown]
        public void TearDown()
        {
            Physics.simulationMode = _mode;
            if (Directory.Exists(_root)) Directory.Delete(_root, true);
        }

        static string Config(string id = "aud", string seed = "7", int population = 6, int generations = 3,
            string extra = "", string placement = "lanes", string duration = "1.5") =>
            "{\"id\":\"" + id + "\",\"seed\":" + seed + ",\"population_size\":" + population +
            ",\"generations\":" + generations + extra +
            ",\"fitness\":{\"duration\":" + duration + ",\"warmup\":0.5},\"early_stop\":{\"enabled\":false}," +
            "\"sim\":{\"placement\":\"" + placement + "\",\"group_size\":4}}";

        static string[][] Rows(string dir, string file, string header)
        {
            string[] lines = File.ReadAllLines(Path.Combine(dir, file));
            Assert.That(lines[0], Is.EqualTo(header));
            return lines.Skip(1).Where(l => l.Length > 0).Select(l => l.Split(',')).ToArray();
        }

        // The full header has its own test, so that a header difference does not hide the other checks.
        static string[][] Individuals(string dir)
        {
            string path = Path.Combine(dir, "individuals.csv");
            string header = File.ReadAllLines(path)[0];
            StringAssert.StartsWith("generation,index,fitness,dx,horizontal,", header);
            return Rows(dir, "individuals.csv", header);
        }

        [Test]
        public void IndividualsFileHasTheDocumentedColumns()
        {
            string dir = ExperimentRunner.Run(Config(generations: 1), _root);
            Rows(dir, "individuals.csv", IndividualsHeader);
        }

        static double Num(string s) => double.Parse(s, CultureInfo.InvariantCulture);

        static void AssertSameGenes(Genome expected, Genome actual)
        {
            Assert.That(actual.GetBodyGenes(), Is.EqualTo(expected.GetBodyGenes()).Within(1e-5f));
            Assert.That(actual.GetControllerGenes(), Is.EqualTo(expected.GetControllerGenes()).Within(1e-5f));
        }

        static Genome BestOf(string dir, int generation) => GenomeFile.FromJson(
            File.ReadAllText(Path.Combine(dir, "best", "gen_" + generation.ToString("D4") + ".json")));

        // The loop the specification describes, written out independently of the runner.
        void AssertFollowsTheSpecifiedLoop(string json)
        {
            string dir = ExperimentRunner.Run(json, _root);
            string[][] individuals = Individuals(dir);
            string[][] generations = Rows(dir, "generations.csv", GenerationsHeader);
            ExperimentConfig config = ConfigLoader.Parse(json);
            int size = config.Ga.PopulationSize;
            Assert.That(generations.Length, Is.EqualTo(config.Generations));
            Assert.That(individuals.Length, Is.EqualTo(config.Generations * size));

            Genome[] population = config.StartFromReference
                ? Enumerable.Range(0, size).Select(_ => GenomeFactory.Reference()).ToArray()
                : GeneticAlgorithm.CreatePopulation(config.Ga, config.Controller, config.NnHidden,
                    new Rng(Seeds.Derive(config.Seed, 0)));
            using (var evaluator = new Evaluator(config.Sim, config.Fitness))
            {
                for (int g = 0; g < config.Generations; g++)
                {
                    float[] fitness = evaluator.Evaluate(population)
                        .Select(m => WalkingFitness.Of(m, config.Fitness)).ToArray();
                    for (int i = 0; i < size; i++)
                    {
                        string[] row = individuals[g * size + i];
                        Assert.That(row[0], Is.EqualTo(g.ToString()));
                        Assert.That(row[1], Is.EqualTo(i.ToString()));
                        Assert.That(Num(row[2]), Is.EqualTo(fitness[i]).Within(1e-5), $"generation {g} individual {i}");
                    }
                    Assert.That(generations[g][0], Is.EqualTo(g.ToString()));
                    Assert.That(Num(generations[g][1]), Is.EqualTo(fitness.Max()).Within(1e-5));
                    AssertSameGenes(population[Array.IndexOf(fitness, fitness.Max())], BestOf(dir, g));
                    if (g + 1 < config.Generations)
                        population = GeneticAlgorithm.NextGeneration(population, fitness, config.Ga,
                            new Rng(Seeds.Derive(config.Seed, (ulong)(g + 1))));
                }
            }
        }

        [Test]
        public void SineExperimentFollowsTheSpecifiedLoop() => AssertFollowsTheSpecifiedLoop(Config(generations: 4));

        [Test]
        public void SceneExperimentFollowsTheSpecifiedLoop() =>
            AssertFollowsTheSpecifiedLoop(Config(placement: "scenes", seed: "8"));

        [Test]
        public void NeuralExperimentFollowsTheSpecifiedLoop() =>
            AssertFollowsTheSpecifiedLoop(Config(extra: ",\"controller\":\"nn\",\"nn_hidden\":5"));

        [Test]
        public void ReferenceExperimentFollowsTheSpecifiedLoop() =>
            AssertFollowsTheSpecifiedLoop(Config(extra: ",\"start_from_reference\":true"));

        [Test]
        public void GenerationZeroCanBeCopiesOfTheReference()
        {
            string dir = ExperimentRunner.Run(
                Config(population: 5, generations: 1, extra: ",\"start_from_reference\":true", placement: "scenes"), _root);
            AssertSameGenes(GenomeFactory.Reference(), BestOf(dir, 0));
            string[][] rows = Individuals(dir);
            Assert.That(rows.Length, Is.EqualTo(5));
            foreach (string[] row in rows) Assert.That(row.Skip(2), Is.EqualTo(rows[0].Skip(2)));
            Assert.That(Num(Rows(dir, "generations.csv", GenerationsHeader)[0][5]), Is.EqualTo(0.0).Within(1e-9));
        }

        [Test]
        public void UnmutatedCopiesScoreTheSameInEveryGeneration()
        {
            string dir = ExperimentRunner.Run(Config(population: 5, placement: "scenes", extra:
                ",\"start_from_reference\":true,\"mutation\":{\"body\":{\"rate\":0,\"sigma\":0.1},\"controller\":{\"rate\":0,\"sigma\":0.2}}"),
                _root);
            string[][] rows = Individuals(dir);
            Assert.That(rows.Length, Is.EqualTo(15));
            foreach (string[] row in rows) Assert.That(row.Skip(2), Is.EqualTo(rows[0].Skip(2)));
        }

        [Test]
        public void ASingleReferenceWithoutElitesRuns()
        {
            string dir = ExperimentRunner.Run(Config(population: 1, generations: 1,
                extra: ",\"start_from_reference\":true,\"elite_count\":0"), _root);
            Assert.That(Individuals(dir).Length, Is.EqualTo(1));
        }

        [Test]
        public void ReturnsTheRunDirectoryWithTheDocumentedNameAndFiles()
        {
            string nested = Path.Combine(_root, "a", "b");
            string dir = ExperimentRunner.Run(Config(id: "name-x", seed: "42", generations: 2), nested);
            Assert.That(Directory.Exists(dir));
            Assert.That(Path.GetFullPath(Path.GetDirectoryName(dir)), Is.EqualTo(Path.GetFullPath(nested)));
            StringAssert.IsMatch(@"^name-x_s42_\d{8}-\d{6}$", Path.GetFileName(dir));
            Assert.That(Directory.GetDirectories(nested).Length, Is.EqualTo(1));
            Assert.That(Directory.GetFiles(Path.Combine(dir, "best")).Select(Path.GetFileName).OrderBy(n => n),
                Is.EqualTo(new[] { "gen_0000.json", "gen_0001.json" }));
            Assert.That(Rows(dir, "generations.csv", GenerationsHeader).Length, Is.EqualTo(2));
        }

        [Test]
        public void BestFileNamesItsExperimentGenerationSeedAndFitness()
        {
            string dir = ExperimentRunner.Run(Config(id: "meta", seed: "42", generations: 2), _root);
            string json = File.ReadAllText(Path.Combine(dir, "best", "gen_0001.json"));
            StringAssert.IsMatch("\"experiment\"\\s*:\\s*\"meta\"", json);
            StringAssert.IsMatch("\"generation\"\\s*:\\s*1\\b", json);
            StringAssert.IsMatch("\"seed\"\\s*:\\s*42\\b", json);
            string fitness = Regex.Match(json, "\"fitness\"\\s*:\\s*([-+0-9.eE]+)").Groups[1].Value;
            Assert.That(Num(fitness), Is.EqualTo(Num(Rows(dir, "generations.csv", GenerationsHeader)[1][1])).Within(1e-5));
        }

        static Dictionary<string, string> ResultFiles(string dir)
        {
            var files = new Dictionary<string, string>();
            foreach (string path in Directory.GetFiles(dir, "*", SearchOption.AllDirectories))
            {
                string text = File.ReadAllText(path);
                if (Path.GetFileName(path) == "generations.csv")
                    text = Regex.Replace(text, @",[^,\r\n]*(?=\r?\n|$)", "");
                files[path.Substring(dir.Length)] = text;
            }
            return files;
        }

        [Test]
        public void SameConfigGivesTheSameFilesAndKeepsTheFirstRun()
        {
            string json = Config();
            string first = ExperimentRunner.Run(json, _root);
            Dictionary<string, string> before = Directory.GetFiles(first, "*", SearchOption.AllDirectories)
                .ToDictionary(p => p, File.ReadAllText);
            string second = ExperimentRunner.Run(json, _root);
            Assert.That(second, Is.Not.EqualTo(first));
            Assert.That(Directory.GetDirectories(_root).Length, Is.EqualTo(2));
            foreach (KeyValuePair<string, string> file in before)
                Assert.That(File.ReadAllText(file.Key), Is.EqualTo(file.Value), file.Key);
            Assert.That(ResultFiles(second), Is.EqualTo(ResultFiles(first)));
        }

        [Test]
        public void DifferentSeedsGiveDifferentResults()
        {
            string a = ExperimentRunner.Run(Config(seed: "1", generations: 1), _root);
            string b = ExperimentRunner.Run(Config(seed: "2", generations: 1), _root);
            Assert.That(ResultFiles(a)[Path.DirectorySeparatorChar + "individuals.csv"],
                Is.Not.EqualTo(ResultFiles(b)[Path.DirectorySeparatorChar + "individuals.csv"]));
        }

        [Test]
        public void ResultsDoNotDependOnTheCulture()
        {
            string expected = ExperimentRunner.Run(Config(), _root);
            CultureInfo previous = Thread.CurrentThread.CurrentCulture;
            string actual;
            try
            {
                Thread.CurrentThread.CurrentCulture = new CultureInfo("tr-TR");
                actual = ExperimentRunner.Run(Config(), _root);
            }
            finally
            {
                Thread.CurrentThread.CurrentCulture = previous;
            }
            Assert.That(ResultFiles(actual), Is.EqualTo(ResultFiles(expected)));
        }

        [Test]
        public void EvalSecondsIsPositiveAndWithinTheWallTime()
        {
            var watch = Stopwatch.StartNew();
            string dir = ExperimentRunner.Run(Config(population: 20), _root);
            double wall = watch.Elapsed.TotalSeconds;
            double[] seconds = Rows(dir, "generations.csv", GenerationsHeader).Select(r => Num(r[8])).ToArray();
            Assert.That(seconds, Has.All.GreaterThan(0.0));
            Assert.That(seconds.Sum(), Is.LessThanOrEqualTo(wall + 0.01));
        }

        [TestCase("{\"id\":\"a\",\"population_size\":0}")]
        [TestCase("{\"id\":\"a\",\"bogus\":1}")]
        [TestCase("{\"id\":\"a\",\"controller\":\"nn\",\"start_from_reference\":true}")]
        [TestCase("{\"id\":\"a\",\"sim\":{\"solver_iterations\":256}}")]
        [TestCase("{\"id\":\"a\"")]
        [TestCase("[]")]
        [TestCase("")]
        [TestCase("not json")]
        public void AnInvalidConfigThrowsAndWritesNothing(string json)
        {
            Assert.Throws<ArgumentException>(() => ExperimentRunner.Run(json, _root));
            Assert.That(Directory.Exists(_root), Is.False);
        }

        [Test]
        public void ARunLeavesNoCreaturesOrScenesBehind()
        {
            int scenes = UnityEngine.SceneManagement.SceneManager.sceneCount;
            ExperimentRunner.Run(Config(placement: "scenes"), _root);
            Assert.That(UnityEngine.Object.FindObjectsByType<ArticulationBody>(FindObjectsInactive.Include).Length,
                Is.EqualTo(0));
            Assert.That(UnityEngine.SceneManagement.SceneManager.sceneCount, Is.LessThanOrEqualTo(scenes + 4),
                "scene count " + UnityEngine.SceneManagement.SceneManager.sceneCount);
        }
    }
}
