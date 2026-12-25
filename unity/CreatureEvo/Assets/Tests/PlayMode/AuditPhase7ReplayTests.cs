using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using Evo.Core.Config;
using Evo.Core.Fitness;
using Evo.Core.IO;
using Evo.Runner;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;

namespace Evo.Sim.Tests
{
    public class AuditPhase7ReplayTests
    {
        private string _root;

        [SetUp]
        public void SetUp()
        {
            _root = Path.Combine(Path.GetTempPath(), "audit7-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_root);
        }

        [TearDown]
        public void TearDown() => Directory.Delete(_root, true);

        private string Frames => Path.Combine(_root, "frames");

        private static string Config(string sim = "", string fitness = "\"duration\": 1, \"warmup\": 0.2",
            string earlyStop = "\"enabled\": false", int generations = 1) =>
            "{\"id\": \"audit7\", \"seed\": 3, \"generations\": " + generations +
            ", \"population_size\": 6, \"fitness\": {" + fitness + "}, \"early_stop\": {" + earlyStop +
            "}, \"sim\": {" + sim + "}}";

        // Runs the experiment and returns the best genome's file of the last generation.
        private string Best(string config, int generation = 0)
        {
            string run = ExperimentRunner.Run(config, Path.Combine(_root, "out"));
            return File.ReadAllText(Path.Combine(run, "best",
                "gen_" + generation.ToString("0000", CultureInfo.InvariantCulture) + ".json"));
        }

        private string[] Pictures() =>
            Directory.GetFileSystemEntries(Frames).Select(Path.GetFileName).OrderBy(n => n, StringComparer.Ordinal)
                .ToArray();

        private static string[] Names(int count) =>
            Enumerable.Range(0, count).Select(i => "frame_" + i.ToString("0000") + ".png").ToArray();

        private static string WithFitness(string genome, float fitness) =>
            Regex.Replace(genome, "\"fitness\":\\s*[^,]+,",
                "\"fitness\": " + fitness.ToString("R", CultureInfo.InvariantCulture) + ",");

        private static float NextFloat(float value) =>
            BitConverter.Int32BitsToSingle(BitConverter.SingleToInt32Bits(value) + 1);

        [Test]
        public void ReturnsTheRecordedFitnessOfAnEvolvedGenome()
        {
            string config = Config(generations: 3);
            string genome = Best(config, 2);
            GenomeFile.FromJson(genome, out float recorded);

            float fitness = Replay.Run(genome, config, Frames);

            Assert.AreEqual(BitConverter.SingleToInt32Bits(recorded), BitConverter.SingleToInt32Bits(fitness));
        }

        // Every setting here differs from the default, so a replay with other settings gives another fitness.
        [Test]
        public void UsesTheConfigsOwnSettings()
        {
            string config = Config(
                "\"solver_iterations\": 20, \"time_step\": 0.01, \"stiffness\": 600, \"damping\": 60, " +
                "\"force_limit\": 90, \"group_size\": 4, \"placement\": \"scenes\"",
                "\"duration\": 1.5, \"warmup\": 0.3, \"w_fallen\": 0.9, \"w_airborne\": 0.1",
                "\"enabled\": true, \"time\": 1, \"min_distance\": 0.02");
            string genome = Best(config);
            GenomeFile.FromJson(genome, out float recorded);

            Assert.AreEqual(recorded, Replay.Run(genome, config, Frames));
        }

        [Test]
        public void AFitnessOneBitAwayIsRefusedWithBothValues()
        {
            string config = Config();
            string genome = Best(config);
            GenomeFile.FromJson(genome, out float recorded);
            float wrong = NextFloat(recorded);

            CultureInfo previous = Thread.CurrentThread.CurrentCulture;
            InvalidOperationException error;
            try
            {
                Thread.CurrentThread.CurrentCulture = new CultureInfo("tr-TR");
                error = Assert.Throws<InvalidOperationException>(
                    () => Replay.Run(WithFitness(genome, wrong), config, Frames));
            }
            finally
            {
                Thread.CurrentThread.CurrentCulture = previous;
            }

            StringAssert.Contains(recorded.ToString("R", CultureInfo.InvariantCulture), error.Message);
            StringAssert.Contains(wrong.ToString("R", CultureInfo.InvariantCulture), error.Message);
        }

        // 1 s: pictures per second must be 25, the interval is max(1, round(1 / (25 * time_step))).
        [TestCase("0.02", 1.0, 25)]   // every 2nd of 50 steps
        [TestCase("0.01", 0.5, 12)]   // every 4th of 50 steps: 4, 8 ... 48
        [TestCase("0.05", 1.0, 20)]   // round(0.8) = 1: every one of 20 steps
        [TestCase("0.1", 1.0, 10)]    // round(0.4) = 0, at least 1: every one of 10 steps
        [TestCase("0.005", 0.5, 12)]  // every 8th of 100 steps: 8 ... 96
        [TestCase("0.03", 0.9, 30)]   // round(1.33) = 1: every one of 30 steps
        public void WritesAPictureAtEveryIntervalStep(string timeStep, double duration, int expected)
        {
            string config = Config("\"time_step\": " + timeStep,
                "\"duration\": " + duration.ToString(CultureInfo.InvariantCulture) + ", \"warmup\": 0.1");
            string genome = Best(config);

            Replay.Run(genome, config, Frames);

            CollectionAssert.AreEqual(Names(expected), Pictures());
        }

        [Test]
        public void ADefaultLengthReplayGives375Pictures()
        {
            string config = Config(fitness: "");
            string genome = Best(config);

            Replay.Run(genome, config, Frames);

            CollectionAssert.AreEqual(Names(375), Pictures());
        }

        [Test]
        public void PicturesEndWhenTheCreatureStopsEarly()
        {
            string config = Config(fitness: "\"duration\": 3, \"warmup\": 0.2",
                earlyStop: "\"enabled\": true, \"time\": 1, \"min_distance\": 50");
            string genome = Best(config);
            ExperimentConfig parsed = ConfigLoader.Parse(config);
            Measurement measurement;
            using (var evaluator = new Evaluator(parsed.Sim, parsed.Fitness))
                measurement = evaluator.Evaluate(new[] { GenomeFile.FromJson(genome) })[0];
            Assert.IsTrue(measurement.StoppedEarly);
            Assert.Less(measurement.Steps, 150);

            Replay.Run(genome, config, Frames);

            CollectionAssert.AreEqual(Names(measurement.Steps / 2), Pictures());
        }

        // One step of 1 s moves a falling creature 9.8 m, through the ground; it then falls until it is unstable.
        [Test]
        public void AnUnstableGenomeGivesItsRecordedFitness()
        {
            string config = Config("\"time_step\": 1", "\"duration\": 20, \"warmup\": 1");
            string genome = Best(config);
            GenomeFile.FromJson(genome, out float recorded);
            ExperimentConfig parsed = ConfigLoader.Parse(config);
            int reported = 0;
            using (var evaluator = new Evaluator(parsed.Sim, parsed.Fitness))
                Assert.IsTrue(evaluator.Evaluate(new[] { GenomeFile.FromJson(genome) }, (_, n) => reported = n)[0]
                    .Invalid, "the setup needs an unstable creature");

            Assert.AreEqual(recorded, Replay.Run(genome, config, Frames));

            // Every step is a picture, except the one that found the creature unstable.
            Assert.Less(reported, 20);
            CollectionAssert.AreEqual(Names(reported), Pictures());
            AssertNoReplayObject();
        }

        [Test]
        public void AFailureInTheMiddleOfAReplayIsCleanedUp()
        {
            string config = Config();
            string genome = Best(config);
            string before = Settings();
            int renders = 0;
            // The folder disappears after two pictures, so the third cannot be written.
            void Sabotage(Camera camera)
            {
                if (++renders == 3)
                    Directory.Delete(Frames, true);
            }

            Camera.onPostRender += Sabotage;
            try
            {
                Assert.Catch<IOException>(() => Replay.Run(genome, config, Frames));
            }
            finally
            {
                Camera.onPostRender -= Sabotage;
            }

            Assert.AreEqual(3, renders);
            Assert.AreEqual(before, Settings());
            AssertNoReplayObject();
        }

        [Test]
        public void PicturesAre1280By720Png()
        {
            string config = Config(fitness: "\"duration\": 0.2, \"warmup\": 0.1");
            Replay.Run(Best(config), config, Frames);

            foreach (string name in Pictures())
            {
                byte[] bytes = File.ReadAllBytes(Path.Combine(Frames, name));
                CollectionAssert.AreEqual(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A },
                    bytes.Take(8));
                Assert.AreEqual(1280, bytes[16] << 24 | bytes[17] << 16 | bytes[18] << 8 | bytes[19]);
                Assert.AreEqual(720, bytes[20] << 24 | bytes[21] << 16 | bytes[22] << 8 | bytes[23]);
            }
        }

        [Test]
        public void AFolderWithAFileIsRefusedAndLeftAlone()
        {
            string config = Config();
            string genome = Best(config);
            Directory.CreateDirectory(Frames);
            string file = Path.Combine(Frames, "frame_0000.png");
            File.WriteAllText(file, "mine");

            Assert.Throws<IOException>(() => Replay.Run(genome, config, Frames));

            CollectionAssert.AreEqual(new[] { "frame_0000.png" }, Pictures());
            Assert.AreEqual("mine", File.ReadAllText(file));
            AssertNoReplayObject();
        }

        [Test]
        public void AFolderWithOnlyASubfolderIsNotEmpty()
        {
            string config = Config();
            string genome = Best(config);
            Directory.CreateDirectory(Path.Combine(Frames, "sub"));

            Assert.Throws<IOException>(() => Replay.Run(genome, config, Frames));

            CollectionAssert.AreEqual(new[] { "sub" }, Pictures());
        }

        [Test]
        public void AnEmptyFolderAndAMissingNestedFolderAreAccepted()
        {
            string config = Config(fitness: "\"duration\": 0.2, \"warmup\": 0.1");
            string genome = Best(config);
            Directory.CreateDirectory(Frames);

            Replay.Run(genome, config, Frames);
            string nested = Path.Combine(_root, "a", "b");
            Replay.Run(genome, config, nested);

            Assert.AreEqual(5, Pictures().Length);
            Assert.AreEqual(5, Directory.GetFiles(nested).Length);
        }

        [Test]
        public void ABrokenConfigOrGenomeWritesNothing()
        {
            string config = Config();
            string genome = Best(config);

            Assert.Catch(() => Replay.Run(genome, config.Replace("\"seed\": 3", "\"seeds\": 3"), Frames));
            Assert.Catch(() => Replay.Run(genome, "{", Frames));
            Assert.Catch(() => Replay.Run("{", config, Frames));
            Assert.Catch(() => Replay.Run(genome.Replace("\"NegY\"", "\"Up\""), config, Frames));
            Assert.Catch(() => Replay.Run(
                Regex.Replace(genome, "\"fitness\":\\s*[^,]+,", ""), config, Frames), "a file without fitness");

            Assert.IsFalse(Directory.Exists(Frames));
            AssertNoReplayObject();
        }

        [Test]
        public void SettingsAndSceneAreAsBeforeAfterSuccessAndFailure()
        {
            string config = Config(fitness: "\"duration\": 0.2, \"warmup\": 0.1");
            string genome = Best(config);
            string wrong = WithFitness(genome, 12345f);

            string original = Settings();
            AmbientMode mode = RenderSettings.ambientMode;
            Color light = RenderSettings.ambientLight, fogColor = RenderSettings.fogColor;
            bool fog = RenderSettings.fog;
            float shadows = QualitySettings.shadowDistance;
            int antiAliasing = QualitySettings.antiAliasing;
            int objects = UnityEngine.SceneManagement.SceneManager.GetActiveScene().rootCount;
            try
            {
                // Unusual values: a replay that resets to defaults instead of restoring is caught.
                RenderSettings.ambientMode = AmbientMode.Trilight;
                RenderSettings.ambientLight = new Color(0.11f, 0.22f, 0.33f);
                RenderSettings.fog = true;
                RenderSettings.fogColor = new Color(0.3f, 0.1f, 0.2f);
                QualitySettings.shadowDistance = 17.5f;
                QualitySettings.antiAliasing = 4;
                string before = Settings();

                Replay.Run(genome, config, Frames);
                Assert.AreEqual(before, Settings(), "after success");
                AssertNoReplayObject();

                Assert.Throws<InvalidOperationException>(
                    () => Replay.Run(wrong, config, Path.Combine(_root, "second")));
                Assert.AreEqual(before, Settings(), "after a failed check");
                AssertNoReplayObject();

                Assert.Throws<IOException>(() => Replay.Run(genome, config, Frames));
                Assert.AreEqual(before, Settings(), "after a refused folder");
                AssertNoReplayObject();
                Assert.AreEqual(objects,
                    UnityEngine.SceneManagement.SceneManager.GetActiveScene().rootCount);
            }
            finally
            {
                RenderSettings.ambientMode = mode;
                RenderSettings.ambientLight = light;
                RenderSettings.fog = fog;
                RenderSettings.fogColor = fogColor;
                QualitySettings.shadowDistance = shadows;
                QualitySettings.antiAliasing = antiAliasing;
            }
            Assert.AreEqual(original, Settings());
        }

        private static void AssertNoReplayObject() =>
            Assert.IsFalse(Resources.FindObjectsOfTypeAll<GameObject>().Any(o => o.name == "Replay"),
                "a GameObject named Replay remains");

        private static string Settings() => string.Join("; ", new object[]
        {
            RenderSettings.ambientMode, RenderSettings.ambientLight, RenderSettings.ambientSkyColor,
            RenderSettings.ambientEquatorColor, RenderSettings.ambientGroundColor,
            RenderSettings.ambientIntensity, RenderSettings.fog, RenderSettings.fogColor,
            RenderSettings.fogDensity, RenderSettings.fogMode, RenderSettings.fogStartDistance,
            RenderSettings.fogEndDistance, RenderSettings.skybox ? RenderSettings.skybox.name : "-",
            RenderSettings.sun ? RenderSettings.sun.name : "-", RenderSettings.reflectionIntensity,
            RenderSettings.defaultReflectionMode, RenderSettings.subtractiveShadowColor,
            QualitySettings.GetQualityLevel(), QualitySettings.shadows, QualitySettings.shadowDistance,
            QualitySettings.shadowResolution, QualitySettings.shadowProjection, QualitySettings.shadowCascades,
            QualitySettings.antiAliasing, QualitySettings.pixelLightCount, QualitySettings.vSyncCount,
            RenderTexture.active ? RenderTexture.active.name : "-", Physics.simulationMode, Physics.gravity,
            Physics.defaultSolverIterations, Time.timeScale, Time.captureFramerate, Application.targetFrameRate,
            Application.runInBackground,
        }.Select(v => Convert.ToString(v, CultureInfo.InvariantCulture)));
    }
}
