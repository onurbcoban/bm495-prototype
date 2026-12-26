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
    public class ResultWriterTests
    {
        private const string ConfigJson = "{\r\n  \"id\": \"d5_sine\", \"note\": \"ş\"\n}";

        private static readonly DateTime Now = new DateTime(2026, 12, 25, 9, 5, 7);

        private const string GenerationsHeader =
            "generation,best,mean,worst,std,diversity,invalid,sim_steps,eval_seconds\n";

        private const string IndividualsHeader =
            "generation,index,fitness,dx,horizontal,t_fallen,t_airborne,t_torso,slip,foot_0,foot_1,foot_2,foot_3,invalid,early,steps\n";

        private string _root;

        [SetUp]
        public void SetUp() => _root = Path.Combine(Path.GetTempPath(), "evo_results_" + Guid.NewGuid().ToString("N"));

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(_root))
                Directory.Delete(_root, true);
        }

        private static ExperimentConfig Config() => new ExperimentConfig { Id = "d5_sine", Seed = 7 };

        private string NewRun() => RunDirectory.Create(_root, "d5_sine", 7UL, Now);

        private static ResultWriter Open(string directory) => new ResultWriter(directory, Config(), ConfigJson);

        // Other writers must be allowed: the ResultWriter still holds the file open for writing.
        private static string ReadShared(string directory, string file)
        {
            var path = Path.Combine(directory, file);
            using (var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
            using (var reader = new StreamReader(stream))
                return reader.ReadToEnd();
        }

        private static Genome Extreme(bool max)
        {
            Genome genome = QuadrupedTemplate.CreateEmpty(ControllerKind.Sine, 0);
            genome.SetBodyGenes(GenomeBounds.Body.Select(r => max ? r.Max : r.Min).ToArray());
            genome.SetControllerGenes(
                GenomeBounds.Controller(ControllerKind.Sine, 0).Select(r => max ? r.Max : r.Min).ToArray());
            return genome;
        }

        // Three identical genomes (diversity 0): a plain one, an invalid one and one stopped early.
        private static void WriteMixed(ResultWriter writer, int generation)
        {
            var population = new[] { GenomeFactory.Reference(), GenomeFactory.Reference(), GenomeFactory.Reference() };
            var measurements = new[]
            {
                new Measurement { Dx = 1.5, Horizontal = 0.25, FallenSeconds = 0.1, AirborneSeconds = 0, TorsoSeconds = 0.75, Slip = 1.25,
                    FootSteps = new[] { 1, 2, 3, 4 }, Steps = 500 },
                new Measurement { Steps = 12, Invalid = true },
                new Measurement { Dx = -0.5, Horizontal = 2, FallenSeconds = 3, AirborneSeconds = 0.5, Steps = 200, StoppedEarly = true }
            };
            writer.WriteGeneration(generation, population, measurements, new[] { 3.5f, -1000000f, 1.5f }, 12.5);
        }

        private static string MixedGeneration(int g) => g + ",3.5,2.5,1.5,1,0,1,712,12.5\n";

        private static string MixedIndividuals(int g) =>
            g + ",0,3.5,1.5,0.25,0.1,0,0.75,1.25,1,2,3,4,0,0,500\n" +
            g + ",1,-1000000,0,0,0,0,0,0,0,0,0,0,1,0,12\n" +
            g + ",2,1.5,-0.5,2,3,0.5,0,0,0,0,0,0,0,1,200\n";

        [Test]
        public void Run_directory_is_named_after_id_seed_and_time()
        {
            string path = NewRun();
            Assert.AreEqual(Path.Combine(_root, "d5_sine_s7_20261225-090507"), path);
            Assert.IsTrue(Directory.Exists(path));
        }

        [Test]
        public void Run_directory_name_ignores_the_current_calendar()
        {
            CultureInfo previous = Thread.CurrentThread.CurrentCulture;
            try
            {
                Thread.CurrentThread.CurrentCulture = new CultureInfo("th-TH");
                Assert.AreEqual("d5_sine_s7_20261225-090507", Path.GetFileName(NewRun()));
            }
            finally
            {
                Thread.CurrentThread.CurrentCulture = previous;
            }
        }

        [Test]
        public void Runs_in_the_same_second_get_suffixes_and_leave_the_first_alone()
        {
            string first = NewRun();
            File.WriteAllText(Path.Combine(first, "kept.txt"), "kept");

            Assert.AreEqual(first + "_2", NewRun());
            Assert.AreEqual(first + "_3", NewRun());
            CollectionAssert.AreEqual(new[] { Path.Combine(first, "kept.txt") }, Directory.GetFileSystemEntries(first));
            Assert.AreEqual("kept", File.ReadAllText(Path.Combine(first, "kept.txt")));
        }

        [Test]
        public void A_file_with_the_run_name_counts_as_taken()
        {
            Directory.CreateDirectory(_root);
            string taken = Path.Combine(_root, "d5_sine_s7_20261225-090507");
            File.WriteAllText(taken, "kept");

            Assert.AreEqual(taken + "_2", NewRun());
            Assert.AreEqual("kept", File.ReadAllText(taken));
        }

        [TestCase("en-US")]
        [TestCase("tr-TR")]
        public void Rows_match_the_expected_text_in_any_culture(string culture)
        {
            string run = NewRun();
            CultureInfo previous = Thread.CurrentThread.CurrentCulture;
            try
            {
                Thread.CurrentThread.CurrentCulture = new CultureInfo(culture);
                using (ResultWriter writer = Open(run))
                    WriteMixed(writer, 0);
            }
            finally
            {
                Thread.CurrentThread.CurrentCulture = previous;
            }

            Assert.AreEqual(GenerationsHeader + MixedGeneration(0), ReadShared(run, "generations.csv"));
            Assert.AreEqual(IndividualsHeader + MixedIndividuals(0), ReadShared(run, "individuals.csv"));
        }

        [Test]
        public void Files_are_readable_while_the_writer_is_open()
        {
            string run = NewRun();
            using (ResultWriter writer = Open(run))
            {
                Assert.AreEqual(GenerationsHeader, ReadShared(run, "generations.csv"));
                Assert.AreEqual(IndividualsHeader, ReadShared(run, "individuals.csv"));

                WriteMixed(writer, 0);
                WriteMixed(writer, 1);

                Assert.AreEqual(GenerationsHeader + MixedGeneration(0) + MixedGeneration(1),
                    ReadShared(run, "generations.csv"));
                Assert.AreEqual(IndividualsHeader + MixedIndividuals(0) + MixedIndividuals(1),
                    ReadShared(run, "individuals.csv"));
            }
        }

        [Test]
        public void Diversity_and_step_sum_are_written()
        {
            string run = NewRun();
            var steps = new Measurement { Steps = int.MaxValue };
            using (ResultWriter writer = Open(run))
                writer.WriteGeneration(4, new[] { Extreme(false), Extreme(true) }, new[] { steps, steps },
                    new[] { 0.1f, 0.1f }, 0.1);

            // Fitness is a float, the statistics are doubles of the widened value.
            Assert.AreEqual(GenerationsHeader +
                "4,0.10000000149011612,0.10000000149011612,0.10000000149011612,0,1,0,4294967294,0.1\n",
                ReadShared(run, "generations.csv"));
            Assert.AreEqual(IndividualsHeader +
                "4,0,0.1,0,0,0,0,0,0,0,0,0,0,0,0,2147483647\n" +
                "4,1,0.1,0,0,0,0,0,0,0,0,0,0,0,0,2147483647\n",
                ReadShared(run, "individuals.csv"));
        }

        [Test]
        public void Config_is_stored_unchanged_without_a_byte_order_mark()
        {
            string run = NewRun();
            using (Open(run))
            {
            }

            CollectionAssert.AreEqual(new UTF8Encoding(false).GetBytes(ConfigJson),
                File.ReadAllBytes(Path.Combine(run, "config.json")));
            Assert.AreEqual((byte)'g', File.ReadAllBytes(Path.Combine(run, "generations.csv"))[0]);
            Assert.IsTrue(Directory.Exists(Path.Combine(run, "best")));
        }

        [Test]
        public void Best_genome_is_the_fittest_with_the_lowest_index_on_a_tie()
        {
            string run = NewRun();
            Genome winner = Extreme(true);
            var population = new[] { GenomeFactory.Reference(), winner, Extreme(false) };
            var measurements = new[] { new Measurement(), new Measurement(), new Measurement() };
            using (ResultWriter writer = Open(run))
                writer.WriteGeneration(3, population, measurements, new[] { 2f, 5f, 5f }, 1);

            string json = File.ReadAllText(Path.Combine(run, "best", "gen_0003.json"));
            Assert.AreEqual(GenomeFile.ToJson(winner, "d5_sine", 3, 7UL, 5f), json);
            Genome read = GenomeFile.FromJson(json);
            CollectionAssert.AreEqual(winner.GetBodyGenes(), read.GetBodyGenes());
            CollectionAssert.AreEqual(winner.GetControllerGenes(), read.GetControllerGenes());
        }

        private static Dictionary<string, string> Snapshot(string directory) =>
            Directory.GetFiles(directory, "*", SearchOption.AllDirectories)
                .ToDictionary(path => path, File.ReadAllText);

        [Test]
        public void A_second_writer_on_the_same_directory_throws_and_changes_nothing()
        {
            string run = NewRun();
            using (ResultWriter writer = Open(run))
                WriteMixed(writer, 0);
            Dictionary<string, string> before = Snapshot(run);

            Assert.Throws<IOException>(() => Open(run));
            CollectionAssert.AreEquivalent(before, Snapshot(run));
        }

        [Test]
        public void A_failing_constructor_closes_the_files_it_opened()
        {
            string run = NewRun();
            string existing = Path.Combine(run, "individuals.csv");
            File.WriteAllText(existing, "old");

            Assert.Throws<IOException>(() => Open(run));
            Assert.AreEqual("old", File.ReadAllText(existing));
            // Windows refuses to delete a file that is still open.
            Assert.DoesNotThrow(() => Directory.Delete(run, true));
        }

        [TestCase(1, 2, 2)]
        [TestCase(2, 1, 2)]
        [TestCase(2, 2, 1)]
        public void Different_list_lengths_are_rejected_and_nothing_is_written(int genomes, int measures, int scores)
        {
            string run = NewRun();
            using (ResultWriter writer = Open(run))
            {
                Assert.Throws<ArgumentException>(() => writer.WriteGeneration(0,
                    Enumerable.Range(0, genomes).Select(_ => GenomeFactory.Reference()).ToArray(),
                    Enumerable.Range(0, measures).Select(_ => new Measurement()).ToArray(),
                    new float[scores], 1));
            }

            Assert.AreEqual(GenerationsHeader, ReadShared(run, "generations.csv"));
            Assert.AreEqual(IndividualsHeader, ReadShared(run, "individuals.csv"));
            CollectionAssert.IsEmpty(Directory.GetFileSystemEntries(Path.Combine(run, "best")));
        }
    }
}
