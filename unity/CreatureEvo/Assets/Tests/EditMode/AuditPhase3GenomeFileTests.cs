using System;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using Evo.Core.Genomes;
using Evo.Core.IO;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace Evo.Core.Tests
{
    public class AuditPhase3GenomeFileTests
    {
        static string Write(Genome g) => GenomeFile.ToJson(g, "d5_sine", 12, 1, 3.25f);
        static JObject Sine() => JObject.Parse(Write(GenomeFactory.Reference()));
        static JObject Neural(int hidden = 2) =>
            JObject.Parse(Write(GenomeFactory.Random(ControllerKind.NeuralNet, hidden, new Rng(5))));

        static string Reject(string json) => Assert.Throws<ArgumentException>(() => GenomeFile.FromJson(json)).Message;

        static string[] ErrorPaths(string message) => message.Split('\n').Select(l => l.Trim())
            .Where(l => Regex.IsMatch(l, @"^[^\s:]+: ")).Select(l => l.Substring(0, l.IndexOf(": ", StringComparison.Ordinal)))
            .ToArray();

        static void RejectsOnly(JObject o, params string[] paths) =>
            Assert.That(ErrorPaths(Reject(o.ToString())), Is.EquivalentTo(paths));

        static int[] Bits(float[] genes) => genes.Select(g => BitConverter.ToInt32(BitConverter.GetBytes(g), 0)).ToArray();

        static void AssertRoundTrip(Genome g)
        {
            string text = Write(g);
            var back = GenomeFile.FromJson(text);
            Assert.That(back.Controller.Kind, Is.EqualTo(g.Controller.Kind));
            Assert.That(back.Controller.Hidden, Is.EqualTo(g.Controller.Hidden));
            Assert.That(Bits(back.GetBodyGenes()), Is.EqualTo(Bits(g.GetBodyGenes())));
            Assert.That(Bits(back.GetControllerGenes()), Is.EqualTo(Bits(g.GetControllerGenes())));
            Assert.That(Write(back), Is.EqualTo(text));
        }

        static void InCulture(string name, Action action)
        {
            var old = Thread.CurrentThread.CurrentCulture;
            Thread.CurrentThread.CurrentCulture = new CultureInfo(name);
            try { action(); } finally { Thread.CurrentThread.CurrentCulture = old; }
        }

        [Test]
        public void HeaderAndBodyFollowTheDocumentedShape()
        {
            var o = Sine();
            Assert.That(o.Properties().Select(p => p.Name), Is.EquivalentTo(
                new[] { "format_version", "experiment", "generation", "seed", "fitness", "controller", "parts" }));
            Assert.That((int)o["format_version"], Is.EqualTo(1));
            Assert.That((string)o["experiment"], Is.EqualTo("d5_sine"));
            Assert.That((int)o["generation"], Is.EqualTo(12));
            Assert.That((int)o["seed"], Is.EqualTo(1));
            Assert.That((double)o["fitness"], Is.EqualTo(3.25));
            var controller = (JObject)o["controller"];
            Assert.That(controller.Properties().Select(p => p.Name), Is.EquivalentTo(new[] { "type", "frequency" }));
            Assert.That((string)controller["type"], Is.EqualTo("sine"));
            Assert.That((double)controller["frequency"], Is.EqualTo(1));
            var body = (JObject)o["parts"][0];
            Assert.That(body.Properties().Select(p => p.Name), Is.EquivalentTo(new[] { "id", "parent", "face", "size" }));
            Assert.That((int)body["parent"], Is.EqualTo(-1));
            Assert.That((string)body["face"], Is.EqualTo("None"));
            Assert.That(body["size"].Select(v => (double)v), Is.EqualTo(new[] { 0.4, 0.15, 0.3 }).Within(1e-6));
        }

        [Test]
        public void ReferenceLegsMatchAppendixA()
        {
            var parts = (JArray)Sine()["parts"];
            Assert.That(parts.Count, Is.EqualTo(9));
            int upper = 0, lower = 0;
            for (int i = 1; i < 9; i++)
            {
                var p = (JObject)parts[i];
                bool isUpper = (int)p["parent"] == 0;
                Assert.That((int)p["id"], Is.EqualTo(i));
                Assert.That((string)p["face"], Is.EqualTo("NegY"));
                Assert.That((string)p["joint"]["axis"], Is.EqualTo("Z"));
                Assert.That((double)p["joint"]["max"], Is.EqualTo(0.785).Within(1e-6));
                Assert.That((double)p["joint"]["min"], Is.EqualTo(-0.785).Within(1e-6));
                Assert.That((double)p["sine"]["amplitude"], Is.EqualTo(isUpper ? 0.6 : 0.4).Within(1e-6));
                Assert.That((double)p["sine"]["offset"], Is.EqualTo(0));
                double thick = isUpper ? 0.08 : 0.06;
                Assert.That(p["size"].Select(v => (double)v), Is.EqualTo(new[] { thick, 0.25, thick }).Within(1e-6));
                var anchor = p["anchor"].Select(v => (double)v).ToArray();
                if (isUpper) { upper++; Assert.That(anchor.Select(Math.Abs), Is.EqualTo(new[] { 0.4, 0.4 }).Within(1e-6)); }
                else { lower++; Assert.That(anchor, Is.EqualTo(new[] { 0.0, 0.0 })); }
            }
            Assert.That(upper, Is.EqualTo(4));
            Assert.That(lower, Is.EqualTo(4));
        }

        [Test]
        public void NeuralFileHasFlatWeightsAndNoSine()
        {
            var g = GenomeFactory.Random(ControllerKind.NeuralNet, 2, new Rng(5));
            var o = JObject.Parse(Write(g));
            Assert.That(((JObject)o["controller"]).Properties().Select(p => p.Name),
                Is.EquivalentTo(new[] { "type", "frequency", "hidden", "weights" }));
            Assert.That((string)o["controller"]["type"], Is.EqualTo("nn"));
            Assert.That((int)o["controller"]["hidden"], Is.EqualTo(2));
            // 20*2 + 2 + 2*8 + 8
            Assert.That(o["controller"]["weights"].Count(), Is.EqualTo(66));
            Assert.That(o["controller"]["weights"].Select(w => (float)w), Is.EqualTo(g.Controller.Weights));
            Assert.That(o["parts"].All(p => p["sine"] == null), Is.True);
        }

        [Test]
        public void TextIsIndentedWithLineFeedsOnly()
        {
            string text = Write(GenomeFactory.Reference());
            Assert.That(text, Does.Not.Contain("\r"));
            Assert.That(text, Does.Contain("\n  \""));
        }

        [Test]
        public void RoundTripIsBitExact([Values("en-US", "tr-TR")] string culture)
        {
            InCulture(culture, () =>
            {
                AssertRoundTrip(GenomeFactory.Reference());
                for (ulong s = 1000; s < 1050; s++) AssertRoundTrip(GenomeFactory.Random(ControllerKind.Sine, 0, new Rng(s)));
                AssertRoundTrip(GenomeFactory.Random(ControllerKind.NeuralNet, 1, new Rng(1)));
                AssertRoundTrip(GenomeFactory.Random(ControllerKind.NeuralNet, 16, new Rng(2)));
            });
        }

        [Test]
        public void RoundTripAtBothBounds([Values(ControllerKind.Sine, ControllerKind.NeuralNet)] ControllerKind kind, [Values] bool max)
        {
            int hidden = kind == ControllerKind.Sine ? 0 : 3;
            var g = GenomeFactory.Random(kind, hidden, new Rng(3));
            g.SetBodyGenes(GenomeBounds.Body.Select(r => max ? r.Max : r.Min).ToArray());
            g.SetControllerGenes(GenomeBounds.Controller(kind, hidden).Select(r => max ? r.Max : r.Min).ToArray());
            AssertRoundTrip(g);
        }

        [Test]
        public void RoundTripKeepsTinyGenes()
        {
            var g = GenomeFactory.Random(ControllerKind.NeuralNet, 1, new Rng(3));
            var genes = g.GetControllerGenes();
            genes[2] = float.Epsilon;
            genes[3] = 1e-20f;
            genes[4] = 0.1f + 0.2f;
            g.SetControllerGenes(genes);
            AssertRoundTrip(g);
        }

        // Equal by value: the sign of zero changes no controller output and is not kept.
        [Test]
        public void NegativeZeroGeneIsReadAsZero()
        {
            var g = GenomeFactory.Random(ControllerKind.NeuralNet, 1, new Rng(3));
            var genes = g.GetControllerGenes();
            genes[1] = -0f;
            g.SetControllerGenes(genes);
            float read = GenomeFile.FromJson(GenomeFile.ToJson(g, "a", 0, 1, 0)).GetControllerGenes()[1];
            Assert.That(read == 0f, Is.True);
        }

        [Test]
        public void MetadataExtremesStayReadable()
        {
            string text = GenomeFile.ToJson(GenomeFactory.Reference(), "a", 0, ulong.MaxValue, -1e6f);
            Assert.That(text, Does.Contain("18446744073709551615"));
            GenomeFile.FromJson(text);
        }

        [Test]
        public void DecimalTextOfABoundIsAccepted()
        {
            // 0.35 and 0.17 lie outside the bound as doubles but equal it as floats.
            var o = Sine();
            o["parts"][1]["size"][1] = new JRaw("0.35");
            o["parts"][1]["joint"]["min"] = new JRaw("-0.17");
            o["parts"][1]["joint"]["max"] = new JRaw("0.17");
            o["parts"][2]["joint"]["min"] = new JRaw("-1.57");
            o["parts"][2]["joint"]["max"] = new JRaw("1.57");
            var g = GenomeFile.FromJson(o.ToString());
            Assert.That(g.Parts[1].SizeY, Is.EqualTo(0.35f));
            Assert.That(g.Parts[1].JointLimit, Is.EqualTo(0.17f));
            Assert.That(g.Parts[2].JointLimit, Is.EqualTo(1.57f));
        }

        [Test]
        public void IntegersAreAcceptedInDecimalFields()
        {
            var o = Sine();
            o["controller"]["frequency"] = 2;
            o["parts"][1]["sine"]["amplitude"] = 1;
            var g = GenomeFile.FromJson(o.ToString());
            Assert.That(g.Controller.Frequency, Is.EqualTo(2f));
            Assert.That(g.Parts[1].Amplitude, Is.EqualTo(1f));
        }

        // JSON path in the document, raw replacement text, expected error path.
        [TestCase("controller.frequency", "0.29", "controller.frequency")]
        [TestCase("controller.frequency", "3.01", "controller.frequency")]
        [TestCase("controller.frequency", "NaN", "controller.frequency")]
        [TestCase("controller.frequency", "Infinity", "controller.frequency")]
        [TestCase("controller.frequency", "1e39", "controller.frequency")]
        [TestCase("controller.frequency", "1e400", "controller.frequency")]
        [TestCase("controller.frequency", "\"1\"", "controller.frequency")]
        [TestCase("controller.type", "\"Sine\"", "controller.type")]
        [TestCase("controller.type", "\"rl\"", "controller.type")]
        [TestCase("parts[0].id", "1", "parts[0].id")]
        [TestCase("parts[3].id", "4", "parts[3].id")]
        [TestCase("parts[3].id", "3.0", "parts[3].id")]
        [TestCase("parts[0].parent", "0", "parts[0].parent")]
        [TestCase("parts[1].parent", "2", "parts[1].parent")]
        [TestCase("parts[0].face", "\"NegY\"", "parts[0].face")]
        [TestCase("parts[1].face", "\"PosY\"", "parts[1].face")]
        [TestCase("parts[1].face", "\"negy\"", "parts[1].face")]
        [TestCase("parts[1].face", "4", "parts[1].face")]
        [TestCase("parts[1].joint.axis", "\"X\"", "parts[1].joint.axis")]
        [TestCase("parts[1].joint.axis", "\"z\"", "parts[1].joint.axis")]
        [TestCase("parts[1].joint.axis", "null", "parts[1].joint.axis")]
        [TestCase("parts[0].size[0]", "0.61", "parts[0].size[0]")]
        [TestCase("parts[0].size[1]", "0.09", "parts[0].size[1]")]
        [TestCase("parts[0].size[2]", "0.19", "parts[0].size[2]")]
        [TestCase("parts[3].size[1]", "0.36", "parts[3].size[1]")]
        [TestCase("parts[1].anchor[0]", "0.46", "parts[1].anchor[0]")]
        [TestCase("parts[1].anchor[1]", "-0.46", "parts[1].anchor[1]")]
        [TestCase("parts[1].anchor[1]", "null", "parts[1].anchor[1]")]
        [TestCase("parts[1].sine.amplitude", "1.01", "parts[1].sine.amplitude")]
        [TestCase("parts[1].sine.amplitude", "-0.01", "parts[1].sine.amplitude")]
        [TestCase("parts[1].sine.phase", "6.2832", "parts[1].sine.phase")]
        [TestCase("parts[1].sine.phase", "-0.1", "parts[1].sine.phase")]
        [TestCase("parts[1].sine.offset", "-1.01", "parts[1].sine.offset")]
        [TestCase("parts[1].sine", "5", "parts[1].sine")]
        [TestCase("parts[1].joint", "[]", "parts[1].joint")]
        [TestCase("parts[4]", "null", "parts[4]")]
        [TestCase("experiment", "5", "experiment")]
        [TestCase("experiment", "null", "experiment")]
        [TestCase("generation", "1.0", "generation")]
        [TestCase("generation", "\"12\"", "generation")]
        [TestCase("seed", "-1", "seed")]
        [TestCase("seed", "18446744073709551616", "seed")]
        [TestCase("fitness", "\"1\"", "fitness")]
        [TestCase("fitness", "NaN", "fitness")]
        [TestCase("format_version", "2", "format_version")]
        [TestCase("format_version", "0", "format_version")]
        [TestCase("format_version", "1.0", "format_version")]
        [TestCase("format_version", "\"1\"", "format_version")]
        [TestCase("format_version", "null", "format_version")]
        public void BadValueIsReportedAtItsPath(string where, string raw, string path)
        {
            var o = Sine();
            o.SelectToken(where, true).Replace(new JRaw(raw));
            RejectsOnly(o, path);
        }

        // The spec does not say which of the two fields carries these errors, only the part.
        [TestCase("parts[1].joint.max", "0.5", "parts[1]")]   // min != -max
        [TestCase("parts[1].joint.min", "0.785", "parts[1]")]
        [TestCase("parts[1].size[2]", "0.1", "parts[1]")]     // section not square
        [TestCase("parts[2].anchor[0]", "0.1", "parts[2]")]   // lower leg anchor is fixed
        [TestCase("parts[2].anchor[1]", "0.0001", "parts[2]")]
        [TestCase("parts[1].size", "[0.08, 0.25]", "parts[1]")]
        [TestCase("parts[1].size", "[0.08, 0.25, 0.08, 0.08]", "parts[1]")]
        [TestCase("parts[1].size", "0.08", "parts[1]")]
        [TestCase("parts[1].anchor", "[0.1]", "parts[1]")]
        [TestCase("parts[1].anchor", "{}", "parts[1]")]
        public void StructuralPartErrorsNameThePart(string where, string raw, string prefix)
        {
            var o = Sine();
            o.SelectToken(where, true).Replace(new JRaw(raw));
            var paths = ErrorPaths(Reject(o.ToString()));
            Assert.That(paths, Is.Not.Empty);
            Assert.That(paths, Has.All.StartsWith(prefix));
        }

        [TestCase("1.5700002")]
        [TestCase("0.1699999")]
        public void JointLimitJustOutsideIsRejected(string limit)
        {
            var o = Sine();
            o["parts"][1]["joint"]["min"] = new JRaw("-" + limit);
            o["parts"][1]["joint"]["max"] = new JRaw(limit);
            Assert.That(ErrorPaths(Reject(o.ToString())), Has.All.StartsWith("parts[1].joint"));
        }

        [TestCase("format_version")]
        [TestCase("experiment")]
        [TestCase("generation")]
        [TestCase("seed")]
        [TestCase("fitness")]
        [TestCase("controller")]
        [TestCase("parts")]
        [TestCase("controller.type")]
        [TestCase("controller.frequency")]
        [TestCase("parts[0].size")]
        [TestCase("parts[1].id")]
        [TestCase("parts[1].parent")]
        [TestCase("parts[1].face")]
        [TestCase("parts[1].anchor")]
        [TestCase("parts[1].joint")]
        [TestCase("parts[1].sine")]
        [TestCase("parts[1].joint.axis")]
        [TestCase("parts[1].joint.min")]
        [TestCase("parts[1].joint.max")]
        [TestCase("parts[1].sine.phase")]
        public void MissingFieldIsReportedAtItsPath(string where)
        {
            var o = Sine();
            o.SelectToken(where, true).Parent.Remove();
            RejectsOnly(o, where);
        }

        [Test]
        public void UnknownFieldsAreReported()
        {
            var o = Sine();
            o["note"] = 1;
            o["controller"]["hidden"] = 2;
            o["controller"]["weights"] = new JArray();
            o["parts"][0]["anchor"] = new JArray(0, 0);
            o["parts"][0]["joint"] = new JObject();
            o["parts"][0]["sine"] = new JObject();
            o["parts"][2]["joint"]["limit"] = 1;
            RejectsOnly(o, "note", "controller.hidden", "controller.weights", "parts[0].anchor", "parts[0].joint",
                "parts[0].sine", "parts[2].joint.limit");
        }

        [Test]
        public void SinePartsAreUnknownInANeuralFile()
        {
            var o = Neural();
            o["parts"][1]["sine"] = new JObject();
            RejectsOnly(o, "parts[1].sine");
        }

        [Test]
        public void WrongVersionHidesEveryOtherError()
        {
            var o = Sine();
            o["format_version"] = 2;
            o["note"] = 1;
            o["seed"] = -1;
            ((JArray)o["parts"]).RemoveAt(0);
            RejectsOnly(o, "format_version");
        }

        [TestCase(8)]
        [TestCase(10)]
        [TestCase(0)]
        public void WrongPartCountSkipsPartsButKeepsOtherErrors(int count)
        {
            var o = Sine();
            var parts = (JArray)o["parts"];
            while (parts.Count > count) parts.RemoveAt(parts.Count - 1);
            while (parts.Count < count) parts.Add(parts[1].DeepClone());
            if (count > 0) parts[0]["id"] = 77;
            o["seed"] = -1;
            RejectsOnly(o, "parts", "seed");
        }

        [TestCase(0)]
        [TestCase(-1)]
        [TestCase(67)]             // more than the 66 weights
        [TestCase(1)]              // needs 37 weights
        [TestCase(3)]              // needs 95 weights
        [TestCase(int.MaxValue)]
        [TestCase(74051161)]       // 29 * hidden + 8 overflows int to a small number
        public void HiddenMustMatchTheWeights(int hidden)
        {
            var o = Neural();
            o["controller"]["hidden"] = hidden;
            var paths = ErrorPaths(Reject(o.ToString()));
            Assert.That(paths, Is.Not.Empty);
            Assert.That(paths, Has.All.StartsWith("controller."));
        }

        [Test]
        public void BadWeightsAreReportedByIndex()
        {
            var o = Neural();
            o["controller"]["weights"][0] = 3.001;
            o["controller"]["weights"][5] = "x";
            o["controller"]["weights"][65] = new JRaw("NaN");
            RejectsOnly(o, "controller.weights[0]", "controller.weights[5]", "controller.weights[65]");
        }

        [Test]
        public void EmptyWeightsAreRejected()
        {
            var o = Neural();
            o["controller"]["weights"] = new JArray();
            Assert.That(ErrorPaths(Reject(o.ToString())), Has.All.StartsWith("controller."));
        }

        [Test]
        public void ErrorsAcrossPartsAreCollected()
        {
            var o = Sine();
            o["fitness"] = "x";
            o["parts"][3]["size"][1] = 9;
            o["parts"][8]["face"] = "PosX";
            RejectsOnly(o, "fitness", "parts[3].size[1]", "parts[8].face");
        }

        [TestCase("")]
        [TestCase("{")]
        [TestCase("[]")]
        [TestCase("null")]
        [TestCase("{\"format_version\":1,\"format_version\":1}")]
        public void MalformedText(string json) => Reject(json);

        [Test]
        public void TrailingTextIsMalformed() => Reject(Write(GenomeFactory.Reference()) + " x");
    }
}
