using System;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using Evo.Core.Config;
using Evo.Core.GA;
using Evo.Core.Genomes;
using NUnit.Framework;

namespace Evo.Core.Tests
{
    public class AuditPhase3ConfigTests
    {
        static string With(string members) => "{\"id\":\"a\"" + (members == "" ? "" : "," + members) + "}";

        static string Reject(string json) => Assert.Throws<ArgumentException>(() => ConfigLoader.Parse(json), json).Message;

        static string[] ErrorLines(string message) => message.Split('\n').Select(l => l.Trim())
            .Where(l => Regex.IsMatch(l, @"^[^\s:]+: ")).ToArray();

        static void RejectsOnly(string json, params string[] paths)
        {
            var found = ErrorLines(Reject(json)).Select(l => l.Substring(0, l.IndexOf(": ", StringComparison.Ordinal)));
            Assert.That(found.ToArray(), Is.EquivalentTo(paths), json);
        }

        static void InCulture(string name, Action action)
        {
            var old = Thread.CurrentThread.CurrentCulture;
            Thread.CurrentThread.CurrentCulture = new CultureInfo(name);
            try { action(); } finally { Thread.CurrentThread.CurrentCulture = old; }
        }

        [Test]
        public void ShortestFileGivesEveryDocumentedDefault()
        {
            var c = ConfigLoader.Parse("{\"id\":\"a\"}");
            Assert.That(c.Id, Is.EqualTo("a"));
            Assert.That(c.Seed, Is.EqualTo(1UL));
            Assert.That(c.Generations, Is.EqualTo(100));
            Assert.That(c.Controller, Is.EqualTo(ControllerKind.Sine));
            Assert.That(c.NnHidden, Is.EqualTo(0));
            Assert.That(c.Ga.PopulationSize, Is.EqualTo(100));
            Assert.That(c.Ga.TournamentSize, Is.EqualTo(3));
            Assert.That(c.Ga.EliteCount, Is.EqualTo(2));
            Assert.That(c.Ga.Crossover, Is.True);
            Assert.That(c.Ga.FreezeBody, Is.False);
            Assert.That(c.Ga.Body.Rate, Is.EqualTo(0.05));
            Assert.That(c.Ga.Body.Sigma, Is.EqualTo(0.1));
            Assert.That(c.Ga.Controller.Rate, Is.EqualTo(0.10));
            Assert.That(c.Ga.Controller.Sigma, Is.EqualTo(0.2));
            Assert.That(c.Fitness.Duration, Is.EqualTo(15));
            Assert.That(c.Fitness.Warmup, Is.EqualTo(2));
            Assert.That(c.Fitness.FallenWeight, Is.EqualTo(0.5));
            Assert.That(c.Fitness.AirborneWeight, Is.EqualTo(0.5));
            Assert.That(c.Fitness.FallenAngle, Is.EqualTo(Math.PI / 3));
            Assert.That(c.Fitness.EarlyStop, Is.True);
            Assert.That(c.Fitness.EarlyStopTime, Is.EqualTo(5));
            Assert.That(c.Fitness.EarlyStopDistance, Is.EqualTo(0.1));
            Assert.That(c.Fitness.InvalidFitness, Is.EqualTo(-1e6f));
            Assert.That(c.Sim.Placement, Is.EqualTo(Placement.Lanes));
            Assert.That(c.Sim.GroupSize, Is.EqualTo(100));
            Assert.That(c.Sim.LaneSpacing, Is.EqualTo(0));
            Assert.That(c.Sim.Stiffness, Is.EqualTo(1000));
            Assert.That(c.Sim.Damping, Is.EqualTo(100));
            Assert.That(c.Sim.ForceLimit, Is.EqualTo(200));
            Assert.That(c.Sim.TimeStep, Is.EqualTo(0.02));
        }

        [Test]
        public void EachFieldReachesItsOwnSetting()
        {
            var c = ConfigLoader.Parse(@"{ ""id"":""X-y_9"", ""seed"":7, ""generations"":11, ""population_size"":13,
                ""tournament_size"":17, ""elite_count"":5, ""crossover"":false, ""freeze_body"":true,
                ""controller"":""nn"", ""nn_hidden"":19,
                ""mutation"":{""body"":{""rate"":0.21,""sigma"":0.22},""controller"":{""rate"":0.23,""sigma"":0.24}},
                ""fitness"":{""type"":""walking"",""duration"":31,""warmup"":3,""w_fallen"":0.32,""w_airborne"":0.33},
                ""early_stop"":{""enabled"":false,""time"":41,""min_distance"":0.42},
                ""sim"":{""placement"":""scenes"",""group_size"":51,""lane_spacing"":52,""stiffness"":53,
                ""damping"":54,""force_limit"":55,""time_step"":0.56}}");
            Assert.That(new object[] { c.Id, c.Seed, c.Generations, c.Controller, c.NnHidden }, Is.EqualTo(
                new object[] { "X-y_9", 7UL, 11, ControllerKind.NeuralNet, 19 }));
            Assert.That(new object[] { c.Ga.PopulationSize, c.Ga.TournamentSize, c.Ga.EliteCount, c.Ga.Crossover, c.Ga.FreezeBody },
                Is.EqualTo(new object[] { 13, 17, 5, false, true }));
            Assert.That(new[] { c.Ga.Body.Rate, c.Ga.Body.Sigma, c.Ga.Controller.Rate, c.Ga.Controller.Sigma },
                Is.EqualTo(new[] { 0.21, 0.22, 0.23, 0.24 }));
            Assert.That(new[] { c.Fitness.Duration, c.Fitness.Warmup, c.Fitness.FallenWeight, c.Fitness.AirborneWeight,
                c.Fitness.EarlyStopTime, c.Fitness.EarlyStopDistance }, Is.EqualTo(new[] { 31, 3, 0.32, 0.33, 41, 0.42 }));
            Assert.That(c.Fitness.EarlyStop, Is.False);
            Assert.That(c.Sim.Placement, Is.EqualTo(Placement.Scenes));
            Assert.That(c.Sim.GroupSize, Is.EqualTo(51));
            Assert.That(new[] { c.Sim.LaneSpacing, c.Sim.Stiffness, c.Sim.Damping, c.Sim.ForceLimit, c.Sim.TimeStep },
                Is.EqualTo(new[] { 52, 53, 54, 55, 0.56 }));
        }

        [TestCase("\"generations\":1")]
        [TestCase("\"population_size\":1,\"elite_count\":0")]
        [TestCase("\"population_size\":3,\"elite_count\":2")]
        [TestCase("\"tournament_size\":1")]
        [TestCase("\"controller\":\"nn\",\"nn_hidden\":1")]
        [TestCase("\"seed\":0")]
        [TestCase("\"mutation\":{\"body\":{\"rate\":0,\"sigma\":0},\"controller\":{\"rate\":1,\"sigma\":0}}")]
        [TestCase("\"mutation\":{}")]
        [TestCase("\"fitness\":{\"w_fallen\":0,\"w_airborne\":0}")]
        [TestCase("\"early_stop\":{\"min_distance\":0}")]
        [TestCase("\"sim\":{\"damping\":0,\"group_size\":1}")]
        [TestCase("\"sim\":{\"time_step\":2}")] // time_step == warmup
        [TestCase("\"early_stop\":{\"time\":2.0001}")]
        [TestCase("\"early_stop\":{\"time\":14.9999}")]
        [TestCase("\"early_stop\":{\"enabled\":false,\"time\":100}")]
        [TestCase("\"early_stop\":{\"enabled\":false,\"time\":1}")]
        [TestCase("\"fitness\":{\"duration\":20}")] // integer in a decimal field
        [TestCase("\"fitness\":{\"duration\":2e1}")]
        [TestCase("\"sim\":{\"lane_spacing\":0}")]
        public void LimitsThatAreAllowed(string members) => ConfigLoader.Parse(With(members));

        [TestCase("\"generations\":0", "generations")]
        [TestCase("\"generations\":-1", "generations")]
        [TestCase("\"tournament_size\":0", "tournament_size")]
        [TestCase("\"population_size\":0", "population_size")]
        [TestCase("\"elite_count\":-1", "elite_count")]
        [TestCase("\"elite_count\":100", "elite_count")]
        [TestCase("\"controller\":\"nn\",\"nn_hidden\":0", "nn_hidden")]
        [TestCase("\"nn_hidden\":16", "nn_hidden")]
        [TestCase("\"nn_hidden\":0", "nn_hidden")]
        [TestCase("\"controller\":\"sine\",\"nn_hidden\":16", "nn_hidden")]
        [TestCase("\"seed\":-1", "seed")]
        [TestCase("\"seed\":18446744073709551616", "seed")]
        [TestCase("\"seed\":1.0", "seed")]
        [TestCase("\"seed\":\"1\"", "seed")]
        [TestCase("\"generations\":2147483648", "generations")]
        [TestCase("\"generations\":99999999999999999999999999", "generations")]
        [TestCase("\"generations\":1e2", "generations")]
        [TestCase("\"generations\":10.0", "generations")]
        [TestCase("\"generations\":true", "generations")]
        [TestCase("\"generations\":[10]", "generations")]
        [TestCase("\"crossover\":1", "crossover")]
        [TestCase("\"crossover\":\"true\"", "crossover")]
        [TestCase("\"freeze_body\":null", "freeze_body")]
        [TestCase("\"controller\":\"Sine\"", "controller")]
        [TestCase("\"controller\":\"NN\"", "controller")]
        [TestCase("\"controller\":0", "controller")]
        [TestCase("\"controller\":null", "controller")]
        [TestCase("\"mutation\":null", "mutation")]
        [TestCase("\"mutation\":[]", "mutation")]
        [TestCase("\"mutation\":{\"body\":0.1}", "mutation.body")]
        [TestCase("\"mutation\":{\"body\":{\"rate\":-0.0001}}", "mutation.body.rate")]
        [TestCase("\"mutation\":{\"body\":{\"rate\":1.0001}}", "mutation.body.rate")]
        [TestCase("\"mutation\":{\"body\":{\"sigma\":-1}}", "mutation.body.sigma")]
        [TestCase("\"mutation\":{\"controller\":{\"rate\":2}}", "mutation.controller.rate")]
        [TestCase("\"mutation\":{\"controller\":{\"sigma\":\"0.1\"}}", "mutation.controller.sigma")]
        [TestCase("\"fitness\":{\"type\":\"standing\"}", "fitness.type")]
        [TestCase("\"fitness\":{\"type\":\"Walking\"}", "fitness.type")]
        [TestCase("\"fitness\":{\"w_fallen\":-0.1}", "fitness.w_fallen")]
        [TestCase("\"fitness\":{\"w_airborne\":-0.1}", "fitness.w_airborne")]
        [TestCase("\"fitness\":{\"w_airborne\":NaN}", "fitness.w_airborne")]
        [TestCase("\"fitness\":{\"w_airborne\":Infinity}", "fitness.w_airborne")]
        [TestCase("\"fitness\":{\"w_airborne\":1e400}", "fitness.w_airborne")]
        [TestCase("\"fitness\":{\"duration\":0}", "fitness.duration")]
        [TestCase("\"fitness\":{\"warmup\":0}", "fitness.warmup")]
        [TestCase("\"early_stop\":{\"time\":0}", "early_stop.time")]
        [TestCase("\"early_stop\":{\"enabled\":false,\"time\":0}", "early_stop.time")]
        [TestCase("\"early_stop\":{\"min_distance\":-0.1}", "early_stop.min_distance")]
        [TestCase("\"early_stop\":{\"enabled\":0}", "early_stop.enabled")]
        [TestCase("\"sim\":{\"placement\":\"Lanes\"}", "sim.placement")]
        [TestCase("\"sim\":{\"group_size\":0}", "sim.group_size")]
        [TestCase("\"sim\":{\"lane_spacing\":-1}", "sim.lane_spacing")]
        [TestCase("\"sim\":{\"stiffness\":0}", "sim.stiffness")]
        [TestCase("\"sim\":{\"damping\":-1}", "sim.damping")]
        [TestCase("\"sim\":{\"force_limit\":0}", "sim.force_limit")]
        [TestCase("\"sim\":{\"force_limit\":null}", "sim.force_limit")]
        [TestCase("\"sim\":{\"time_step\":0}", "sim.time_step")]
        [TestCase("\"Seed\":1", "Seed")]
        [TestCase("\"height\":{\"a\":1,\"b\":2}", "height")]
        [TestCase("\"mutation\":{\"body\":{\"rat\":0.1}}", "mutation.body.rat")]
        [TestCase("\"early_stop\":{\"distance\":0.1}", "early_stop.distance")]
        [TestCase("\"sim\":{\"time_steps\":0.1}", "sim.time_steps")]
        public void EachBadFieldGivesExactlyOneErrorWithItsPath(string members, string path) =>
            RejectsOnly(With(members), path);

        [TestCase("\"early_stop\":{\"time\":2}")]
        [TestCase("\"early_stop\":{\"time\":15}")]
        [TestCase("\"fitness\":{\"warmup\":15,\"duration\":15}")]
        [TestCase("\"fitness\":{\"warmup\":15,\"duration\":15},\"early_stop\":{\"enabled\":false}")]
        [TestCase("\"sim\":{\"time_step\":2.01}")]
        [TestCase("\"fitness\":{\"duration\":4}")]
        public void CrossRulesReject(string members) =>
            Assert.That(ErrorLines(Reject(With(members))), Is.Not.Empty);

        [Test]
        public void DocumentedExampleLineIsExact()
        {
            InCulture("tr-TR", () => Assert.That(ErrorLines(Reject(With("\"mutation\":{\"body\":{\"rate\":1.5}}"))),
                Is.EqualTo(new[] { "mutation.body.rate: must be between 0 and 1, got 1.5" })));
        }

        [Test]
        public void BadFieldKeepsItsDefaultForCrossRules()
        {
            // population_size falls back to 100, so elite_count 100 is still an error and 99 is not.
            RejectsOnly(With("\"population_size\":0,\"elite_count\":100"), "population_size", "elite_count");
            RejectsOnly(With("\"population_size\":0,\"elite_count\":99"), "population_size");
        }

        [Test]
        public void ErrorsFromEverySectionAreCollected()
        {
            RejectsOnly("{\"id\":\"a b\",\"generations\":0,\"zzz\":1,\"mutation\":{\"controller\":{\"rate\":9}}," +
                "\"fitness\":{\"type\":\"run\",\"foo\":null},\"early_stop\":{\"enabled\":\"no\"},\"sim\":{\"placement\":3}}",
                "id", "generations", "zzz", "mutation.controller.rate", "fitness.type", "fitness.foo",
                "early_stop.enabled", "sim.placement");
        }

        [TestCase("{}")]
        [TestCase("{\"id\":\"\"}")]
        [TestCase("{\"id\":null}")]
        [TestCase("{\"id\":5}")]
        [TestCase("{\"id\":\"a.b\"}")]
        [TestCase("{\"id\":\"a/b\"}")]
        [TestCase("{\"id\":\"a\\\\b\"}")]
        [TestCase("{\"id\":\"a\\n\"}")]
        [TestCase("{\"id\":\"\\na\"}")]
        [TestCase("{\"id\":\"\\u0131\"}")] // Turkish dotless i
        [TestCase("{\"id\":\"\\u0661\"}")] // Arabic digit
        [TestCase("{\"id\":\"2026-12-25T10:00:00\"}")]
        public void BadIds(string json) => RejectsOnly(json, "id");

        [Test]
        public void DateLikeIdIsReportedAsWritten() =>
            Assert.That(Reject("{\"id\":\"2026-12-25T10:00:00\"}"), Does.Contain("2026-12-25T10:00:00"));

        [Test]
        public void DateIdStaysText() =>
            Assert.That(ConfigLoader.Parse("{\"id\":\"2026-12-25\"}").Id, Is.EqualTo("2026-12-25"));

        [TestCase("")]
        [TestCase("   ")]
        [TestCase("{")]
        [TestCase("{\"id\":\"a\"")]
        [TestCase("{\"id\":\"a\"} x")]
        [TestCase("{\"id\":\"a\"}{\"id\":\"b\"}")]
        [TestCase("[]")]
        [TestCase("[{\"id\":\"a\"}]")]
        [TestCase("5")]
        [TestCase("\"a\"")]
        [TestCase("null")]
        [TestCase("{\"id\":\"a\",\"id\":\"b\"}")]
        [TestCase("{\"id\":\"a\",\"sim\":{\"damping\":1,\"damping\":1}}")]
        [TestCase("{\"id\":\"a\",\"seed\":1,\"generations\":0,\"seed\":1}")]
        public void MalformedText(string json) => Reject(json);

        // RFC 8259 has no such number forms. If accepted they silently mean another value (0100 -> 64).
        [TestCase("\"generations\":0100")]
        [TestCase("\"generations\":0x10")]
        [TestCase("\"mutation\":{\"body\":{\"rate\":.5}}")]
        [TestCase("\"mutation\":{\"body\":{\"rate\":01}}")]
        public void NonJsonNumberFormsAreMalformed(string members) => Reject(With(members));

        [Test]
        public void LargestSeed() =>
            Assert.That(ConfigLoader.Parse(With("\"seed\":18446744073709551615")).Seed, Is.EqualTo(ulong.MaxValue));

        [Test]
        public void DefaultHiddenIsSixteenRegardlessOfFieldOrder()
        {
            Assert.That(ConfigLoader.Parse(With("\"controller\":\"nn\"")).NnHidden, Is.EqualTo(16));
            Assert.That(ConfigLoader.Parse(With("\"nn_hidden\":8,\"controller\":\"nn\"")).NnHidden, Is.EqualTo(8));
        }

        [TestCase("\"controller\":\"sine\"", 60)]           // 35 body + 25 sine genes
        [TestCase("\"controller\":\"nn\"", 508)]            // 35 body + 473
        public void ConfigFeedsPopulationCreation(string members, int genes)
        {
            var c = ConfigLoader.Parse(With(members + ",\"population_size\":4"));
            var population = GeneticAlgorithm.CreatePopulation(c.Ga, c.Controller, c.NnHidden, new Rng(c.Seed));
            Assert.That(population.Length, Is.EqualTo(4));
            Assert.That(population[0].GetBodyGenes().Length + population[0].GetControllerGenes().Length, Is.EqualTo(genes));
        }

        [Test]
        public void ConfigsDoNotShareState()
        {
            ConfigLoader.Parse(With("")).Ga.Body.Rate = 0.9;
            Assert.That(ConfigLoader.Parse(With("")).Ga.Body.Rate, Is.EqualTo(0.05));
        }
    }
}
