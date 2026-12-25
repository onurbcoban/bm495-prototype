using System;
using System.Collections.Generic;
using System.Globalization;
using Evo.Core.Genomes;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using T = Evo.Core.Genomes.QuadrupedTemplate;

namespace Evo.Core.IO
{
    public static class GenomeFile
    {
        private const int FormatVersion = 1;

        public static string ToJson(Genome genome, string experiment, int generation, ulong seed, float fitness)
        {
            ControllerGene gene = genome.Controller;
            bool net = gene.Kind == ControllerKind.NeuralNet;

            var controller = new JObject { ["type"] = net ? "nn" : "sine", ["frequency"] = gene.Frequency };
            if (net)
            {
                controller["hidden"] = gene.Hidden;
                controller["weights"] = new JArray(gene.Weights);
            }

            var parts = new JArray();
            foreach (PartGene part in genome.Parts)
            {
                var item = new JObject { ["id"] = part.Id, ["parent"] = part.Parent, ["face"] = part.Face.ToString() };
                if (part.Parent >= 0)
                    item["anchor"] = new JArray(part.AnchorU, part.AnchorV);
                item["size"] = new JArray(part.SizeX, part.SizeY, part.SizeZ);
                if (part.Parent >= 0)
                {
                    item["joint"] = new JObject
                    {
                        ["axis"] = part.JointAxis.ToString(), ["min"] = -part.JointLimit, ["max"] = part.JointLimit
                    };
                    if (!net)
                        item["sine"] = new JObject
                        {
                            ["amplitude"] = part.Amplitude, ["phase"] = part.Phase, ["offset"] = part.Offset
                        };
                }

                parts.Add(item);
            }

            // Json.NET uses the platform's line ending; the file must not depend on the machine.
            return new JObject
            {
                ["format_version"] = FormatVersion,
                ["experiment"] = experiment,
                ["generation"] = generation,
                ["seed"] = seed,
                ["fitness"] = fitness,
                ["controller"] = controller,
                ["parts"] = parts
            }.ToString(Formatting.Indented).Replace("\r\n", "\n");
        }

        public static Genome FromJson(string json) => FromJson(json, out _);

        // fitness: the value recorded when the genome was written.
        public static Genome FromJson(string json, out float fitness)
        {
            var errors = new List<string>();
            var root = new JsonFields(JsonFields.ParseObject(json), "", errors, required: true);

            // Another version may have another layout, so nothing else is worth reporting.
            int version = FormatVersion;
            root.Read("format_version", ref version, v => v == FormatVersion, "must be " + FormatVersion);
            ThrowIfAny(errors);

            string experiment = null;
            int generation = 0;
            ulong seed = 0;
            fitness = 0;
            root.Read("experiment", ref experiment);
            root.Read("generation", ref generation);
            root.Read("seed", ref seed);
            root.Read("fitness", ref fitness);

            JsonFields controller = root.Object("controller");
            string type = null;
            controller.Read("type", ref type, v => v == "sine" || v == "nn", "must be \"sine\" or \"nn\"");
            // Without a usable type the weights tell which fields to expect, so the rest is still checked.
            bool net = type == null ? controller.Has("weights") : type == "nn";
            Genome genome = ReadController(controller, net);

            JsonFields[] parts = root.Objects("parts", T.PartCount);
            if (parts != null)
                for (int i = 0; i < parts.Length; i++)
                    ReadPart(parts[i], genome.Parts[i], genome.Controller.Kind);

            root.ReportUnknown();
            ThrowIfAny(errors);
            return genome;
        }

        // Returns the template genome with the controller genes filled in.
        private static Genome ReadController(JsonFields fields, bool net)
        {
            float frequency = float.NaN;
            fields.Read("frequency", ref frequency);
            Check(fields, "frequency", frequency, T.Frequency);

            // A placeholder keeps the parts checkable when the file's hidden size is unusable.
            int hidden = net ? 1 : 0;
            float[] weights = null;
            bool hiddenOk = false;
            if (net)
            {
                weights = fields.Numbers("weights");
                int size = 0;
                fields.Read("hidden", ref size, v => v >= 1, "must be at least 1");
                // Checked before the network is built, or a corrupt file could allocate a huge array.
                if (weights != null && size > weights.Length)
                    fields.Error("hidden", "must not exceed the number of weights, got " + size);
                else if (weights != null && size >= 1)
                {
                    hidden = size;
                    hiddenOk = true;
                }
            }

            Genome genome = T.CreateEmpty(net ? ControllerKind.NeuralNet : ControllerKind.Sine, hidden);
            genome.Controller.Frequency = frequency;
            if (!hiddenOk)
                return genome;

            float[] target = genome.Controller.Weights;
            if (weights.Length != target.Length)
            {
                fields.Error("weights", "must have " + target.Length + " items, got " + weights.Length);
                return genome;
            }

            for (int i = 0; i < weights.Length; i++)
            {
                Check(fields, "weights[" + i + "]", weights[i], T.Weight);
                target[i] = weights[i];
            }

            return genome;
        }

        private static void ReadPart(JsonFields fields, PartGene part, ControllerKind kind)
        {
            int id = part.Id, parent = part.Parent;
            fields.Read("id", ref id, v => v == part.Id, "must be " + part.Id);
            fields.Read("parent", ref parent, v => v == part.Parent, "must be " + part.Parent);
            Expect(fields, "face", part.Face.ToString());

            float[] size = fields.Numbers("size", 3);
            // The torso is the only part without a parent; it has no anchor, joint or sine genes.
            if (part.Parent < 0)
            {
                if (size == null)
                    return;

                Check(fields, "size[0]", size[0], T.TorsoX);
                Check(fields, "size[1]", size[1], T.TorsoY);
                Check(fields, "size[2]", size[2], T.TorsoZ);
                (part.SizeX, part.SizeY, part.SizeZ) = (size[0], size[1], size[2]);
                return;
            }

            if (size != null)
            {
                Check(fields, "size[0]", size[0], T.LegThickness);
                Check(fields, "size[1]", size[1], T.LegLength);
                if (!float.IsNaN(size[0]) && !float.IsNaN(size[2]) && size[2] != size[0])
                    fields.Error("size[2]", "must equal size[0] (square cross section), got " + Text(size[2]));
                (part.SizeX, part.SizeY, part.SizeZ) = (size[0], size[1], size[2]);
            }

            ReadAnchor(fields, part);
            ReadJoint(fields.Object("joint"), part);
            if (kind == ControllerKind.Sine)
                ReadSine(fields.Object("sine"), part);
        }

        private static void ReadAnchor(JsonFields fields, PartGene part)
        {
            float[] anchor = fields.Numbers("anchor", 2);
            if (anchor == null)
                return;

            // Only a part on the torso has anchor genes; a lower leg sits in the middle of its parent's face.
            GeneRange range = part.Parent == 0 ? T.Attach : new GeneRange(0f, 0f);
            Check(fields, "anchor[0]", anchor[0], range);
            Check(fields, "anchor[1]", anchor[1], range);
            (part.AnchorU, part.AnchorV) = (anchor[0], anchor[1]);
        }

        private static void ReadJoint(JsonFields fields, PartGene part)
        {
            Expect(fields, "axis", part.JointAxis.ToString());

            float min = float.NaN, max = float.NaN;
            fields.Read("min", ref min);
            fields.Read("max", ref max);
            Check(fields, "max", max, T.JointLimit);
            if (!float.IsNaN(min) && !float.IsNaN(max) && min != -max)
                fields.Error("min", "must be the negative of max, got " + Text(min));
            part.JointLimit = max;
        }

        private static void ReadSine(JsonFields fields, PartGene part)
        {
            float amplitude = float.NaN, phase = float.NaN, offset = float.NaN;
            fields.Read("amplitude", ref amplitude);
            fields.Read("phase", ref phase);
            fields.Read("offset", ref offset);
            Check(fields, "amplitude", amplitude, T.Amplitude);
            Check(fields, "phase", phase, T.Phase);
            Check(fields, "offset", offset, T.Offset);
            (part.Amplitude, part.Phase, part.Offset) = (amplitude, phase, offset);
        }

        private static void Expect(JsonFields fields, string name, string expected)
        {
            string actual = expected;
            fields.Read(name, ref actual, v => v == expected, "must be \"" + expected + "\"");
        }

        // NaN marks a value that was missing or unreadable and already has its error.
        private static void Check(JsonFields fields, string name, float value, GeneRange range)
        {
            if (value < range.Min || value > range.Max)
                fields.Error(name, "must be between " + Text(range.Min) + " and " + Text(range.Max) + ", got " + Text(value));
        }

        private static string Text(float value) => value.ToString("R", CultureInfo.InvariantCulture);

        private static void ThrowIfAny(List<string> errors)
        {
            if (errors.Count > 0)
                throw new ArgumentException(string.Join("\n", errors));
        }
    }
}
