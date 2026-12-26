using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using Evo.Core.Config;
using Evo.Core.Fitness;
using Evo.Core.Genomes;
using Evo.Core.IO;
using NUnit.Framework;

namespace Evo.Core.Tests
{
    public class AuditPhase3ResultFilesTests
    {
        const string GenerationsHeader = "generation,best,mean,worst,std,diversity,invalid,sim_steps,eval_seconds\n";
        const string IndividualsHeader = "generation,index,fitness,dx,horizontal,t_fallen,t_airborne,t_torso,slip,foot_0,foot_1,foot_2,foot_3,invalid,early,steps\n";
        static readonly DateTime Now = new DateTime(2026, 12, 25, 9, 8, 7);

        string root;

        [SetUp]
        public void SetUp() => root = Path.Combine(Path.GetTempPath(), "evo-audit3-" + Guid.NewGuid().ToString("N"));

        [TearDown]
        public void TearDown() { if (Directory.Exists(root)) Directory.Delete(root, true); }

        static ExperimentConfig Config() => ConfigLoader.Parse("{\"id\":\"exp\",\"seed\":42}");

        static string ReadShared(string path)
        {
            using (var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
            using (var copy = new MemoryStream()) { stream.CopyTo(copy); return new UTF8Encoding(false).GetString(copy.ToArray()); }
        }

        string NewDirectory() => RunDirectory.Create(root, "exp", 42, Now);

        static Genome[] Same(int count) => Enumerable.Range(0, count).Select(_ => GenomeFactory.Reference()).ToArray();

        static Measurement[] Walks(params int[] steps) => steps.Select(s => new Measurement { Steps = s }).ToArray();

        static void InCulture(string name, Action action)
        {
            var old = Thread.CurrentThread.CurrentCulture;
            Thread.CurrentThread.CurrentCulture = new CultureInfo(name);
            try { action(); } finally { Thread.CurrentThread.CurrentCulture = old; }
        }

        [TestCase("en-US")]
        [TestCase("tr-TR")]
        [TestCase("th-TH")] // Buddhist calendar: a culture-aware format would write 2569
        [TestCase("ar-SA")] // Hijri calendar
        public void DirectoryNameIsExactInEveryCulture(string culture) => InCulture(culture, () =>
        {
            string path = RunDirectory.Create(Path.Combine(root, "deep", "er"), "d5_nn", ulong.MaxValue, Now);
            Assert.That(Path.GetFileName(path), Is.EqualTo("d5_nn_s18446744073709551615_20261225-090807"));
            Assert.That(Directory.Exists(path), Is.True);
            Assert.That(Path.GetFullPath(Path.GetDirectoryName(path)), Is.EqualTo(Path.GetFullPath(Path.Combine(root, "deep", "er"))));
        });

        [Test]
        public void TakenNamesAreSkippedWhetherFileOrDirectory()
        {
            string first = NewDirectory();
            File.WriteAllText(Path.Combine(first, "keep.txt"), "x");
            File.WriteAllText(Path.Combine(root, "exp_s42_20261225-090807_2"), "file");
            string third = NewDirectory();
            string fourth = NewDirectory();
            Assert.That(Path.GetFileName(third), Is.EqualTo("exp_s42_20261225-090807_3"));
            Assert.That(Path.GetFileName(fourth), Is.EqualTo("exp_s42_20261225-090807_4"));
            Assert.That(Directory.GetFileSystemEntries(first).Select(Path.GetFileName), Is.EqualTo(new[] { "keep.txt" }));
            Assert.That(File.ReadAllText(Path.Combine(root, "exp_s42_20261225-090807_2")), Is.EqualTo("file"));
        }

        [Test]
        public void ConstructorCreatesEverythingAndStoresTheConfigTextUnchanged()
        {
            string dir = NewDirectory();
            string text = "{\r\n\t\"id\": \"exp\", // \u015f\u0131\n \"seed\": 42 }  \r\n";
            new ResultWriter(dir, Config(), text).Dispose();
            Assert.That(Directory.GetFileSystemEntries(dir).Select(Path.GetFileName),
                Is.EquivalentTo(new[] { "config.json", "generations.csv", "individuals.csv", "best" }));
            Assert.That(File.ReadAllBytes(Path.Combine(dir, "config.json")), Is.EqualTo(new UTF8Encoding(false).GetBytes(text)));
            Assert.That(File.ReadAllBytes(Path.Combine(dir, "generations.csv")), Is.EqualTo(Encoding.ASCII.GetBytes(GenerationsHeader)));
            Assert.That(File.ReadAllBytes(Path.Combine(dir, "individuals.csv")), Is.EqualTo(Encoding.ASCII.GetBytes(IndividualsHeader)));
            Assert.That(Directory.GetFileSystemEntries(Path.Combine(dir, "best")), Is.Empty);
        }

        [TestCase("en-US")]
        [TestCase("tr-TR")]
        public void RowsAreExactAndReadableWhileOpen(string culture) => InCulture(culture, () =>
        {
            string dir = NewDirectory();
            var population = Same(2);
            var measurements = new[]
            {
                new Measurement { Dx = 1.5, Horizontal = 2.25, FallenSeconds = 0.5, AirborneSeconds = 0.25, Steps = 750 },
                new Measurement { Dx = -0.125, Horizontal = 3, FallenSeconds = 10.02, StoppedEarly = true, Steps = 250 },
            };
            using (var writer = new ResultWriter(dir, Config(), "{}"))
            {
                writer.WriteGeneration(3, population, measurements, new[] { 2.5f, 2.5f }, 1.75);
                Assert.That(ReadShared(Path.Combine(dir, "individuals.csv")), Is.EqualTo(IndividualsHeader +
                    "3,0,2.5,1.5,2.25,0.5,0.25,0,0,0,0,0,0,0,0,750\n" + "3,1,2.5,-0.125,3,10.02,0,0,0,0,0,0,0,0,1,250\n"));
                // Equal fitness and identical genomes: std 0, diversity 0.
                Assert.That(ReadShared(Path.Combine(dir, "generations.csv")), Is.EqualTo(GenerationsHeader +
                    "3,2.5,2.5,2.5,0,0,0,1000,1.75\n"));
                Assert.That(ReadShared(Path.Combine(dir, "best", "gen_0003.json")),
                    Is.EqualTo(GenomeFile.ToJson(population[0], "exp", 3, 42, 2.5f)));
            }
        });

        [Test]
        public void InvalidIndividualIsWrittenAsOneAndCounted()
        {
            string dir = NewDirectory();
            var measurements = new[] { new Measurement { Invalid = true, Steps = 12 }, new Measurement { Dx = 1, Horizontal = 1, Steps = 750 } };
            using (var writer = new ResultWriter(dir, Config(), "{}"))
                writer.WriteGeneration(0, Same(2), measurements, new[] { -1e6f, 1f }, 2);
            Assert.That(ReadShared(Path.Combine(dir, "individuals.csv")), Is.EqualTo(IndividualsHeader +
                "0,0,-1000000,0,0,0,0,0,0,0,0,0,0,1,0,12\n" + "0,1,1,1,1,0,0,0,0,0,0,0,0,0,0,750\n"));
            string[] row = ReadShared(Path.Combine(dir, "generations.csv")).Split('\n')[1].Split(',');
            Assert.That(row[1], Is.EqualTo("1"));
            Assert.That(row[6], Is.EqualTo("1"));
            Assert.That(row[7], Is.EqualTo("762"));
        }

        [Test]
        public void SimStepsDoNotOverflow()
        {
            string dir = NewDirectory();
            using (var writer = new ResultWriter(dir, Config(), "{}"))
                writer.WriteGeneration(0, Same(2), Walks(int.MaxValue, int.MaxValue), new[] { 1f, 1f }, 0);
            Assert.That(ReadShared(Path.Combine(dir, "generations.csv")).Split('\n')[1].Split(',')[7], Is.EqualTo("4294967294"));
        }

        [Test]
        public void NumbersKeepFullPrecision()
        {
            string dir = NewDirectory();
            double dx = 1.0 / 3, horizontal = 0.1 + 0.2, seconds = Math.PI * 1e-9;
            float fitness = 1f / 3f;
            using (var writer = new ResultWriter(dir, Config(), "{}"))
                writer.WriteGeneration(0, Same(1), new[] { new Measurement { Dx = dx, Horizontal = horizontal } }, new[] { fitness }, seconds);
            string[] row = ReadShared(Path.Combine(dir, "individuals.csv")).Split('\n')[1].Split(',');
            Assert.That(float.Parse(row[2], CultureInfo.InvariantCulture), Is.EqualTo(fitness));
            Assert.That(double.Parse(row[3], CultureInfo.InvariantCulture), Is.EqualTo(dx));
            Assert.That(double.Parse(row[4], CultureInfo.InvariantCulture), Is.EqualTo(horizontal));
            string[] generation = ReadShared(Path.Combine(dir, "generations.csv")).Split('\n')[1].Split(',');
            Assert.That(double.Parse(generation[8], CultureInfo.InvariantCulture), Is.EqualTo(seconds));
        }

        [Test]
        public void DiversityOfOneFullRangeGene()
        {
            // One of 60 genes differs by its whole range: 1 / sqrt(60).
            var population = Same(2);
            float[] a = population[0].GetBodyGenes(), b = population[1].GetBodyGenes();
            a[0] = GenomeBounds.Body[0].Min;
            b[0] = GenomeBounds.Body[0].Max;
            population[0].SetBodyGenes(a);
            population[1].SetBodyGenes(b);
            string dir = NewDirectory();
            using (var writer = new ResultWriter(dir, Config(), "{}"))
                writer.WriteGeneration(0, population, Walks(1, 1), new[] { 1f, 3f }, 0);
            string[] row = ReadShared(Path.Combine(dir, "generations.csv")).Split('\n')[1].Split(',');
            Assert.That(double.Parse(row[5], CultureInfo.InvariantCulture), Is.EqualTo(1 / Math.Sqrt(60)).Within(1e-6));
            Assert.That(new[] { row[1], row[2], row[3] }, Is.EqualTo(new[] { "3", "2", "1" }));
        }

        [TestCase(0, "gen_0000.json")]
        [TestCase(9999, "gen_9999.json")]
        [TestCase(12345, "gen_12345.json")]
        public void BestFileName(int generation, string name)
        {
            string dir = NewDirectory();
            using (var writer = new ResultWriter(dir, Config(), "{}"))
                writer.WriteGeneration(generation, Same(1), Walks(1), new[] { 1f }, 0);
            Assert.That(Directory.GetFiles(Path.Combine(dir, "best")).Select(Path.GetFileName), Is.EqualTo(new[] { name }));
        }

        [Test]
        public void BestIsTheHighestFitnessWithTheSmallestIndex()
        {
            var population = Enumerable.Range(0, 5).Select(i => GenomeFactory.Random(ControllerKind.Sine, 0, new Rng((ulong)i))).ToArray();
            string dir = NewDirectory();
            using (var writer = new ResultWriter(dir, Config(), "{}"))
            {
                writer.WriteGeneration(0, population, Walks(1, 1, 1, 1, 1), new[] { -3f, -1f, -2f, -1f, -1e6f }, 0);
                writer.WriteGeneration(1, population, Walks(1, 1, 1, 1, 1), new[] { 0f, 1f, 2f, 3f, 4f }, 0);
            }
            string first = File.ReadAllText(Path.Combine(dir, "best", "gen_0000.json"));
            Assert.That(first, Is.EqualTo(GenomeFile.ToJson(population[1], "exp", 0, 42, -1f)));
            Assert.That(GenomeFile.FromJson(File.ReadAllText(Path.Combine(dir, "best", "gen_0001.json"))).GetBodyGenes(),
                Is.EqualTo(population[4].GetBodyGenes()));
        }

        [Test]
        public void GenerationWithOnlyInvalidIndividualsHasNoNaN()
        {
            string dir = NewDirectory();
            using (var writer = new ResultWriter(dir, Config(), "{}"))
                writer.WriteGeneration(0, Same(2), new[] { new Measurement { Invalid = true }, new Measurement { Invalid = true } },
                    new[] { -1e6f, -1e6f }, 0);
            string text = ReadShared(Path.Combine(dir, "generations.csv"));
            Assert.That(text, Does.Not.Contain("NaN").IgnoreCase);
            Assert.That(text.Split('\n')[1].Split(',')[6], Is.EqualTo("2"));
        }

        [TestCase(1, 2, 2)]
        [TestCase(2, 1, 2)]
        [TestCase(2, 2, 1)]
        [TestCase(2, 3, 3)]
        public void LengthMismatchWritesNothing(int genomes, int measurements, int fitness)
        {
            string dir = NewDirectory();
            using (var writer = new ResultWriter(dir, Config(), "{}"))
                Assert.Throws<ArgumentException>(() => writer.WriteGeneration(0, Same(genomes),
                    Walks(new int[measurements]), new float[fitness], 0));
            Assert.That(File.ReadAllText(Path.Combine(dir, "generations.csv")), Is.EqualTo(GenerationsHeader));
            Assert.That(File.ReadAllText(Path.Combine(dir, "individuals.csv")), Is.EqualTo(IndividualsHeader));
            Assert.That(Directory.GetFileSystemEntries(Path.Combine(dir, "best")), Is.Empty);
        }

        [TestCase("config.json")]
        [TestCase("generations.csv")]
        [TestCase("individuals.csv")]
        public void ExistingFileIsNeverOverwrittenAndNoHandleLeaks(string existing)
        {
            string dir = NewDirectory();
            string path = Path.Combine(dir, existing);
            File.WriteAllText(path, "old");
            Assert.Throws<IOException>(() => new ResultWriter(dir, Config(), "{}"));
            Assert.That(File.ReadAllText(path), Is.EqualTo("old"));
            foreach (string file in Directory.GetFiles(dir))
                using (new FileStream(file, FileMode.Open, FileAccess.ReadWrite, FileShare.None)) { }
        }

        [Test]
        public void ExistingBestFileIsKeptAndTheGenerationStaysIncomplete()
        {
            string dir = NewDirectory();
            Directory.CreateDirectory(Path.Combine(dir, "best"));
            string best = Path.Combine(dir, "best", "gen_0000.json");
            File.WriteAllText(best, "old");
            try
            {
                using (var writer = new ResultWriter(dir, Config(), "{}"))
                    writer.WriteGeneration(0, Same(1), Walks(1), new[] { 1f }, 0);
                Assert.Fail("expected IOException");
            }
            catch (IOException) { }
            Assert.That(File.ReadAllText(best), Is.EqualTo("old"));
            string generations = Path.Combine(dir, "generations.csv");
            if (File.Exists(generations)) Assert.That(File.ReadAllText(generations), Is.EqualTo(GenerationsHeader));
        }

        [Test]
        public void SecondDisposeIsHarmless()
        {
            var writer = new ResultWriter(NewDirectory(), Config(), "{}");
            writer.Dispose();
            Assert.DoesNotThrow(writer.Dispose);
        }

        [Test]
        public void SameRunsGiveIdenticalFiles()
        {
            var population = Enumerable.Range(0, 6).Select(i => GenomeFactory.Random(ControllerKind.NeuralNet, 4, new Rng((ulong)i))).ToArray();
            var fitness = new[] { 0.1f, 0.7f, -0.3f, 0.7f, 1f / 3f, -1e6f };
            var contents = new List<string>();
            for (int run = 0; run < 2; run++)
            {
                string dir = NewDirectory();
                using (var writer = new ResultWriter(dir, Config(), "{}"))
                    writer.WriteGeneration(0, population, Walks(1, 2, 3, 4, 5, 6), fitness, 0.5);
                contents.Add(File.ReadAllText(Path.Combine(dir, "generations.csv")) + File.ReadAllText(Path.Combine(dir, "individuals.csv")) +
                    File.ReadAllText(Path.Combine(dir, "best", "gen_0000.json")));
            }
            Assert.That(contents[1], Is.EqualTo(contents[0]));
        }
    }
}
