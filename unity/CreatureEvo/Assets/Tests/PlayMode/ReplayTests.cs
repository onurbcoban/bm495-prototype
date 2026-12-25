using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using Evo.Core.IO;
using Evo.Runner;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Evo.Sim.Tests
{
    public class ReplayTests : PhysicsTestBase
    {
        private const string Config =
            "{ \"id\": \"small\", \"seed\": 1, \"generations\": 2, \"population_size\": 6, " +
            "\"fitness\": { \"duration\": 1, \"warmup\": 0.2 }, \"early_stop\": { \"enabled\": false } }";

        private string _temp;
        private string _frames;

        [SetUp]
        public void SetUp()
        {
            _temp = Path.Combine(Path.GetTempPath(), "evo_replay_" + Guid.NewGuid().ToString("N"));
            _frames = Path.Combine(_temp, "frames");
        }

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(_temp))
                Directory.Delete(_temp, true);
        }

        private string[] BestGenomes(string config)
        {
            string run = ExperimentRunner.Run(config, Path.Combine(_temp, "out"));
            return Directory.GetFiles(Path.Combine(run, "best"), "*.json").Select(File.ReadAllText).ToArray();
        }

        private static float Recorded(string genomeJson)
        {
            GenomeFile.FromJson(genomeJson, out float fitness);
            return fitness;
        }

        private static Color32[] Pixels(string file)
        {
            var texture = new Texture2D(2, 2);
            try
            {
                Assert.IsTrue(texture.LoadImage(File.ReadAllBytes(file)), file);
                Assert.AreEqual(1280, texture.width);
                Assert.AreEqual(720, texture.height);
                return texture.GetPixels32();
            }
            finally
            {
                Object.DestroyImmediate(texture);
            }
        }

        [TestCase("")]
        [TestCase(", \"controller\": \"nn\"")]
        public void Every_best_genome_replays_to_its_recorded_fitness(string controller)
        {
            string config = Config.Insert(Config.Length - 2, controller);
            string[] genomes = BestGenomes(config);

            Assert.AreEqual(2, genomes.Length);
            for (int i = 0; i < genomes.Length; i++)
            {
                float fitness = Replay.Run(genomes[i], config, _frames + i);

                Assert.IsTrue(Recorded(genomes[i]) == fitness, $"genome {i}: {Recorded(genomes[i]):R} != {fitness:R}");
            }
        }

        [Test]
        public void Writes_one_picture_every_second_step()
        {
            Replay.Run(BestGenomes(Config)[0], Config, _frames);

            IEnumerable<string> expected = Enumerable.Range(0, 25).Select(i => $"frame_{i:0000}.png");
            string[] files = Directory.GetFiles(_frames).OrderBy(f => f, StringComparer.Ordinal).ToArray();
            CollectionAssert.AreEqual(expected, files.Select(Path.GetFileName));

            Color32[][] frames = files.Select(Pixels).ToArray();
            foreach (Color32[] frame in frames)
                Assert.IsTrue(frame.Any(p => !p.Equals(frame[0])), "single colour frame");
            CollectionAssert.AreNotEqual(frames[0], frames[24]);
            Assert.IsNull(GameObject.Find("Replay"));
        }

        [Test]
        public void Rejects_a_changed_fitness_and_names_both_values()
        {
            string genome = BestGenomes(Config)[0];
            float real = Recorded(genome);
            float changed = real + 1f;
            string tampered = genome.Replace(
                real.ToString("R", CultureInfo.InvariantCulture), changed.ToString("R", CultureInfo.InvariantCulture));
            Assert.IsTrue(Recorded(tampered) == changed, "the file was not changed as intended");

            var error = Assert.Throws<InvalidOperationException>(() => Replay.Run(tampered, Config, _frames));

            StringAssert.Contains(real.ToString("R", CultureInfo.InvariantCulture), error.Message);
            StringAssert.Contains(changed.ToString("R", CultureInfo.InvariantCulture), error.Message);
            Assert.IsNull(GameObject.Find("Replay"));
        }

        [Test]
        public void Rejects_a_folder_that_is_not_empty_and_leaves_it_alone()
        {
            string genome = BestGenomes(Config)[0];
            Directory.CreateDirectory(_frames);
            string kept = Path.Combine(_frames, "kept.txt");
            File.WriteAllText(kept, "keep");

            Assert.Throws<IOException>(() => Replay.Run(genome, Config, _frames));

            CollectionAssert.AreEqual(new[] { kept }, Directory.GetFileSystemEntries(_frames));
            Assert.AreEqual("keep", File.ReadAllText(kept));
        }
    }
}
