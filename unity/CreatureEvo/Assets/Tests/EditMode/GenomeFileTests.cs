using System;
using System.Globalization;
using System.Linq;
using System.Threading;
using Evo.Core.Genomes;
using Evo.Core.IO;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace Evo.Core.Tests
{
    public class GenomeFileTests
    {
        private const int Hidden = 4;

        private static string Write(Genome genome) => GenomeFile.ToJson(genome, "d5_sine", 12, 1UL, 3.25f);

        private static Genome Net(ulong seed) => GenomeFactory.Random(ControllerKind.NeuralNet, Hidden, new Rng(seed));

        private static void AssertSame(Genome expected, Genome actual)
        {
            Assert.AreEqual(expected.Controller.Kind, actual.Controller.Kind);
            Assert.AreEqual(expected.Controller.Hidden, actual.Controller.Hidden);
            CollectionAssert.AreEqual(expected.GetBodyGenes(), actual.GetBodyGenes());
            CollectionAssert.AreEqual(expected.GetControllerGenes(), actual.GetControllerGenes());
            // The body genes hold one thickness per leg part; SizeZ is its copy.
            CollectionAssert.AreEqual(expected.Parts.Select(p => p.SizeZ), actual.Parts.Select(p => p.SizeZ));
        }

        private static void AssertRoundTrip(Genome genome) => AssertSame(genome, GenomeFile.FromJson(Write(genome)));

        private static Genome Extreme(ControllerKind kind, int hidden, bool max)
        {
            Genome genome = QuadrupedTemplate.CreateEmpty(kind, hidden);
            genome.SetBodyGenes(GenomeBounds.Body.Select(r => max ? r.Max : r.Min).ToArray());
            genome.SetControllerGenes(GenomeBounds.Controller(kind, hidden).Select(r => max ? r.Max : r.Min).ToArray());
            return genome;
        }

        [TestCase(0f)]
        [TestCase(-6.5f)]
        [TestCase(5.6812344f)]
        [TestCase(1e-7f)]
        [TestCase(-1e6f)]
        public void Reading_returns_the_recorded_fitness(float fitness)
        {
            string json = GenomeFile.ToJson(GenomeFactory.Reference(), "d5_sine", 12, 1UL, fitness);

            GenomeFile.FromJson(json, out float read);

            Assert.IsTrue(read == fitness, $"{read:R} != {fitness:R}");
        }

        [Test]
        public void Reference_genome_survives_a_round_trip() => AssertRoundTrip(GenomeFactory.Reference());

        [Test]
        public void Random_sine_genomes_survive_a_round_trip()
        {
            var rng = new Rng(1);
            for (int i = 0; i < 100; i++)
                AssertRoundTrip(GenomeFactory.Random(ControllerKind.Sine, 0, rng));
        }

        [Test]
        public void Random_net_genomes_survive_a_round_trip()
        {
            for (ulong seed = 1; seed <= 5; seed++)
                AssertRoundTrip(Net(seed));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void Genomes_on_the_bounds_are_accepted(bool max)
        {
            AssertRoundTrip(Extreme(ControllerKind.Sine, 0, max));
            AssertRoundTrip(Extreme(ControllerKind.NeuralNet, Hidden, max));
        }

        [Test]
        public void Turkish_culture_gives_the_same_text_and_genome()
        {
            Genome genome = GenomeFactory.Reference();
            string invariant = Write(genome);
            CultureInfo previous = Thread.CurrentThread.CurrentCulture;
            try
            {
                Thread.CurrentThread.CurrentCulture = new CultureInfo("tr-TR");
                Assert.AreEqual(invariant, Write(genome));
                AssertSame(genome, GenomeFile.FromJson(invariant));
            }
            finally
            {
                Thread.CurrentThread.CurrentCulture = previous;
            }
        }

        [Test]
        public void Rewriting_a_read_genome_gives_the_same_text()
        {
            foreach (Genome genome in new[] { GenomeFactory.Reference(), Net(3) })
            {
                string text = Write(genome);
                Assert.AreEqual(text, Write(GenomeFile.FromJson(text)));
            }
        }

        [Test]
        public void Written_text_follows_the_format()
        {
            JObject sine = JObject.Parse(Write(GenomeFactory.Reference()));
            Assert.AreEqual(1, (int)sine["format_version"]);
            Assert.AreEqual("d5_sine", (string)sine["experiment"]);
            Assert.AreEqual(12, (int)sine["generation"]);
            Assert.AreEqual(1, (int)sine["seed"]);
            Assert.AreEqual(3.25f, (float)sine["fitness"]);
            Assert.AreEqual("sine", (string)sine["controller"]["type"]);
            Assert.AreEqual("None", (string)sine["parts"][0]["face"]);
            Assert.IsNull(sine["parts"][0]["anchor"]);
            Assert.IsNull(sine["parts"][0]["joint"]);
            Assert.IsNull(sine["parts"][0]["sine"]);
            Assert.AreEqual("NegY", (string)sine["parts"][1]["face"]);
            Assert.AreEqual("Z", (string)sine["parts"][1]["joint"]["axis"]);
            CollectionAssert.AreEqual(new[] { 0f, 0f }, sine["parts"][2]["anchor"].Select(t => (float)t));
            Assert.IsNotNull(sine["parts"][1]["sine"]);
            StringAssert.Contains("\n  ", Write(GenomeFactory.Reference()));
            StringAssert.DoesNotContain("\r", Write(GenomeFactory.Reference()));

            JObject net = JObject.Parse(Write(Net(1)));
            Assert.AreEqual("nn", (string)net["controller"]["type"]);
            Assert.AreEqual(Hidden, (int)net["controller"]["hidden"]);
            Assert.AreEqual(Net(1).Controller.Weights.Length, ((JArray)net["controller"]["weights"]).Count);
            Assert.IsNull(net["parts"][1]["sine"]);
        }

        private static string Rejected(Action<JObject> change, bool net = false)
        {
            JObject file = JObject.Parse(Write(net ? Net(1) : GenomeFactory.Reference()));
            change(file);
            return Assert.Throws<ArgumentException>(() => GenomeFile.FromJson(file.ToString())).Message;
        }

        private static void Set(JObject file, string path, object value) =>
            file.SelectToken(path, true).Replace(JToken.FromObject(value));

        [TestCase("parts[0].id", 1)]
        [TestCase("parts[3].id", 4)]
        [TestCase("parts[2].parent", 0)]
        [TestCase("parts[0].face", "NegY")]
        [TestCase("parts[1].face", "PosY")]
        [TestCase("parts[1].joint.axis", "X")]
        [TestCase("parts[0].size[0]", 0.19f)]
        [TestCase("parts[0].size[1]", 0.31f)]
        [TestCase("parts[0].size[2]", 0.61f)]
        [TestCase("parts[1].size[0]", 0.13f)]
        [TestCase("parts[1].size[1]", 0.36f)]
        [TestCase("parts[1].size[2]", 0.09f)]
        [TestCase("parts[1].anchor[0]", 0.46f)]
        [TestCase("parts[1].anchor[1]", -0.46f)]
        [TestCase("parts[2].anchor[0]", 0.1f)]
        [TestCase("parts[2].anchor[1]", -0.1f)]
        [TestCase("parts[1].joint.min", -0.5f)]
        [TestCase("parts[1].sine.amplitude", 1.1f)]
        [TestCase("parts[1].sine.phase", -0.1f)]
        [TestCase("parts[8].sine.offset", -1.1f)]
        [TestCase("controller.frequency", 3.1f)]
        [TestCase("controller.type", "cpg")]
        [TestCase("parts[1].size[0]", "wide")]
        [TestCase("parts[1].size[0]", double.NaN)]
        [TestCase("parts[1].sine.offset", double.PositiveInfinity)]
        [TestCase("fitness", 1e300)]
        [TestCase("experiment", 5)]
        [TestCase("generation", 1.5)]
        [TestCase("seed", -1)]
        public void A_wrong_value_is_rejected_with_its_path(string path, object value)
        {
            StringAssert.Contains(path + ":", Rejected(file => Set(file, path, value)));
        }

        [TestCase(0.16f)]
        [TestCase(1.58f)]
        public void A_joint_limit_outside_its_range_is_rejected(float limit)
        {
            string message = Rejected(file =>
            {
                Set(file, "parts[1].joint.min", -limit);
                Set(file, "parts[1].joint.max", limit);
            });

            StringAssert.Contains("parts[1].joint.max:", message);
        }

        [TestCase("controller.weights[5]", 3.1f)]
        [TestCase("controller.weights[0]", double.NaN)]
        [TestCase("controller.hidden", 0)]
        [TestCase("controller.hidden", 2000000000)]
        public void A_wrong_net_value_is_rejected_with_its_path(string path, object value)
        {
            StringAssert.Contains(path + ":", Rejected(file => Set(file, path, value), net: true));
        }

        [Test]
        public void A_wrong_weight_count_is_rejected()
        {
            string message = Rejected(file => file["controller"]["weights"].Last.Remove(), net: true);

            StringAssert.Contains("controller.weights:", message);
        }

        [TestCase("parts[1].size", 2)]
        [TestCase("parts[1].anchor", 3)]
        public void A_wrong_array_length_is_rejected(string path, int length)
        {
            StringAssert.Contains(path + ":", Rejected(file => Set(file, path, new float[length])));
        }

        [Test]
        public void A_wrong_format_version_is_the_only_error()
        {
            string message = Rejected(file =>
            {
                file["format_version"] = 2;
                file["extra"] = 1;
                file.Remove("parts");
            });

            StringAssert.StartsWith("format_version:", message);
            Assert.AreEqual(1, message.Split('\n').Length);
        }

        [Test]
        public void A_wrong_part_count_stops_before_the_parts()
        {
            string message = Rejected(file =>
            {
                file["parts"][1]["id"] = 7;
                file["parts"].Last.Remove();
            });

            StringAssert.Contains("parts:", message);
            StringAssert.DoesNotContain("parts[", message);
        }

        [Test]
        public void A_part_that_is_not_an_object_is_rejected()
        {
            StringAssert.Contains("parts[4]:", Rejected(file => file["parts"][4] = 3));
        }

        [Test]
        public void All_errors_are_reported_together()
        {
            string message = Rejected(file =>
            {
                Set(file, "parts[3].size[0]", 9f);
                Set(file, "parts[5].id", 0);
                file.Remove("seed");
            });

            StringAssert.Contains("parts[3].size[0]:", message);
            StringAssert.Contains("parts[5].id:", message);
            StringAssert.Contains("seed: missing", message);
        }

        [TestCase("experiment")]
        [TestCase("generation")]
        [TestCase("seed")]
        [TestCase("fitness")]
        [TestCase("controller")]
        [TestCase("parts")]
        [TestCase("format_version")]
        [TestCase("parts[1].sine")]
        [TestCase("parts[2].joint.max")]
        public void A_missing_field_is_rejected(string path)
        {
            StringAssert.Contains(path + ": missing", Rejected(file => file.SelectToken(path, true).Parent.Remove()));
        }

        [Test]
        public void Unknown_fields_are_rejected()
        {
            string message = Rejected(file =>
            {
                file["extra"] = 1;
                file["controller"]["hidden"] = 4;
                file["parts"][0]["anchor"] = new JArray(0, 0);
                file["parts"][1]["joint"]["extra"] = 1;
            });

            StringAssert.Contains("extra: unknown field", message);
            StringAssert.Contains("controller.hidden: unknown field", message);
            StringAssert.Contains("parts[0].anchor: unknown field", message);
            StringAssert.Contains("parts[1].joint.extra: unknown field", message);
        }

        [Test]
        public void A_net_file_with_sine_genes_is_rejected()
        {
            string message = Rejected(file => file["parts"][1]["sine"] = new JObject(), net: true);

            StringAssert.Contains("parts[1].sine: unknown field", message);
        }

        [TestCase("")]
        [TestCase("{")]
        [TestCase("[]")]
        [TestCase("{\"format_version\":1}x")]
        public void Broken_json_is_rejected(string json)
        {
            var error = Assert.Throws<ArgumentException>(() => GenomeFile.FromJson(json));
            StringAssert.StartsWith("Invalid JSON", error.Message);
        }
    }
}
