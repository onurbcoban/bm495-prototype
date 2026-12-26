using System;
using System.Globalization;
using System.Linq;
using System.Threading;
using Evo.Core.Config;
using Evo.Core.Fitness;
using Evo.Core.Genomes;
using NUnit.Framework;

namespace Evo.Core.Tests
{
    public class ConfigLoaderTests
    {
        [Test]
        public void Minimal_file_gives_the_defaults()
        {
            ExperimentConfig c = ConfigLoader.Parse("{\"id\":\"a\"}");

            Assert.AreEqual("a", c.Id);
            Assert.AreEqual(1UL, c.Seed);
            Assert.AreEqual(100, c.Generations);
            Assert.AreEqual(ControllerKind.Sine, c.Controller);
            Assert.AreEqual(0, c.NnHidden);
            Assert.IsFalse(c.StartFromReference);
            Assert.AreEqual(100, c.Ga.PopulationSize);
            Assert.AreEqual(3, c.Ga.TournamentSize);
            Assert.AreEqual(2, c.Ga.EliteCount);
            Assert.IsTrue(c.Ga.Crossover);
            Assert.IsFalse(c.Ga.FreezeBody);
            Assert.AreEqual(0.05, c.Ga.Body.Rate);
            Assert.AreEqual(0.1, c.Ga.Body.Sigma);
            Assert.AreEqual(0.10, c.Ga.Controller.Rate);
            Assert.AreEqual(0.2, c.Ga.Controller.Sigma);
            Assert.AreEqual(15, c.Fitness.Duration);
            Assert.AreEqual(2, c.Fitness.Warmup);
            Assert.AreEqual(0.5, c.Fitness.FallenWeight);
            Assert.AreEqual(0.5, c.Fitness.AirborneWeight);
            Assert.IsTrue(c.Fitness.EarlyStop);
            Assert.AreEqual(5, c.Fitness.EarlyStopTime);
            Assert.AreEqual(0.1, c.Fitness.EarlyStopDistance);
            Assert.AreEqual(Placement.Lanes, c.Sim.Placement);
            Assert.AreEqual(100, c.Sim.GroupSize);
            Assert.AreEqual(0, c.Sim.LaneSpacing);
            Assert.AreEqual(255, c.Sim.SolverIterations);
            Assert.AreEqual(1000, c.Sim.Stiffness);
            Assert.AreEqual(100, c.Sim.Damping);
            Assert.AreEqual(200, c.Sim.ForceLimit);
            Assert.AreEqual(0.02, c.Sim.TimeStep);
        }

        [Test]
        public void Every_field_is_read()
        {
            ExperimentConfig c = ConfigLoader.Parse(@"{
              ""id"": ""D5_nn-2"", ""seed"": 7, ""generations"": 8, ""population_size"": 9,
              ""tournament_size"": 4, ""elite_count"": 1, ""crossover"": false, ""freeze_body"": true,
              ""controller"": ""nn"", ""nn_hidden"": 5,
              ""mutation"": { ""body"": { ""rate"": 0.3, ""sigma"": 0.4 }, ""controller"": { ""rate"": 0.6, ""sigma"": 0.7 } },
              ""fitness"": { ""type"": ""walking"", ""duration"": 30, ""warmup"": 3, ""w_fallen"": 1.5, ""w_airborne"": 2.5 },
              ""early_stop"": { ""enabled"": false, ""time"": 6, ""min_distance"": 0.8 },
              ""sim"": { ""placement"": ""scenes"", ""group_size"": 11, ""lane_spacing"": 12, ""stiffness"": 13,
                       ""damping"": 14, ""force_limit"": 15, ""time_step"": 0.01, ""solver_iterations"": 16 }
            }");

            Assert.AreEqual("D5_nn-2", c.Id);
            Assert.AreEqual(7UL, c.Seed);
            Assert.AreEqual(8, c.Generations);
            Assert.AreEqual(ControllerKind.NeuralNet, c.Controller);
            Assert.AreEqual(5, c.NnHidden);
            Assert.AreEqual(9, c.Ga.PopulationSize);
            Assert.AreEqual(4, c.Ga.TournamentSize);
            Assert.AreEqual(1, c.Ga.EliteCount);
            Assert.IsFalse(c.Ga.Crossover);
            Assert.IsTrue(c.Ga.FreezeBody);
            Assert.AreEqual(0.3, c.Ga.Body.Rate);
            Assert.AreEqual(0.4, c.Ga.Body.Sigma);
            Assert.AreEqual(0.6, c.Ga.Controller.Rate);
            Assert.AreEqual(0.7, c.Ga.Controller.Sigma);
            Assert.AreEqual(30, c.Fitness.Duration);
            Assert.AreEqual(3, c.Fitness.Warmup);
            Assert.AreEqual(1.5, c.Fitness.FallenWeight);
            Assert.AreEqual(2.5, c.Fitness.AirborneWeight);
            Assert.IsFalse(c.Fitness.EarlyStop);
            Assert.AreEqual(6, c.Fitness.EarlyStopTime);
            Assert.AreEqual(0.8, c.Fitness.EarlyStopDistance);
            Assert.AreEqual(Placement.Scenes, c.Sim.Placement);
            Assert.AreEqual(11, c.Sim.GroupSize);
            Assert.AreEqual(12, c.Sim.LaneSpacing);
            Assert.AreEqual(13, c.Sim.Stiffness);
            Assert.AreEqual(14, c.Sim.Damping);
            Assert.AreEqual(15, c.Sim.ForceLimit);
            Assert.AreEqual(0.01, c.Sim.TimeStep);
            Assert.AreEqual(16, c.Sim.SolverIterations);
        }

        [Test]
        public void All_bad_fields_are_reported_together_with_their_paths()
        {
            string message = Error("{\"id\":\"a\",\"generations\":0,\"mutation\":{\"body\":{\"rate\":1.5}},\"sim\":{\"damping\":-1}}");

            StringAssert.Contains("generations: must be at least 1, got 0", message);
            StringAssert.Contains("mutation.body.rate: must be between 0 and 1, got 1.5", message);
            StringAssert.Contains("sim.damping: must be at least 0, got -1", message);
            Assert.AreEqual(3, message.Split('\n').Length, message);
        }

        [Test]
        public void Cross_rules_are_checked_next_to_bad_fields()
        {
            // warmup falls back to 2, which still has to be below the given duration.
            string message = Error("{\"id\":\"a\",\"fitness\":{\"warmup\":-1,\"duration\":1}}");

            StringAssert.Contains("fitness.warmup: must be greater than 0, got -1", message);
            StringAssert.Contains("fitness.warmup: must be less than fitness.duration", message);
        }

        [TestCase("\"bogus\":1", "bogus: unknown field")]
        [TestCase("\"mutation\":{\"body\":{\"Rate\":0.1}}", "mutation.body.Rate: unknown field")]
        [TestCase("\"generations\":10.5", "generations: must be an integer, got 10.5")]
        [TestCase("\"generations\":10.0", "generations: must be an integer")]
        [TestCase("\"generations\":\"10\"", "generations: must be an integer")]
        [TestCase("\"generations\":3000000000", "generations: must be an integer")]
        [TestCase("\"generations\":null", "generations: must be an integer, got null")]
        [TestCase("\"crossover\":1", "crossover: must be true or false")]
        [TestCase("\"mutation\":null", "mutation: must be an object, got null")]
        [TestCase("\"sim\":{\"stiffness\":NaN}", "sim.stiffness: must be a finite number")]
        [TestCase("\"sim\":{\"stiffness\":Infinity}", "sim.stiffness: must be a finite number")]
        [TestCase("\"sim\":{\"stiffness\":\"5\"}", "sim.stiffness: must be a finite number")]
        [TestCase("\"sim\":{\"stiffness\":0}", "sim.stiffness: must be greater than 0")]
        [TestCase("\"sim\":{\"group_size\":0}", "sim.group_size: must be at least 1")]
        [TestCase("\"population_size\":0", "population_size: must be at least 1")]
        [TestCase("\"tournament_size\":0", "tournament_size: must be at least 1")]
        [TestCase("\"elite_count\":-1", "elite_count: must be at least 0")]
        [TestCase("\"elite_count\":100", "elite_count: must be less than population_size")]
        [TestCase("\"seed\":-1", "seed: must be an integer between 0 and")]
        [TestCase("\"seed\":18446744073709551616", "seed: must be an integer between 0 and")]
        [TestCase("\"controller\":\"Sine\"", "controller: must be")]
        [TestCase("\"nn_hidden\":16", "nn_hidden: only allowed")]
        [TestCase("\"controller\":\"nn\",\"nn_hidden\":0", "nn_hidden: must be at least 1")]
        [TestCase("\"fitness\":{\"type\":\"standing\"}", "fitness.type: must be")]
        [TestCase("\"sim\":{\"placement\":\"Lanes\"}", "sim.placement: must be")]
        [TestCase("\"fitness\":{\"warmup\":15}", "fitness.warmup: must be less than fitness.duration")]
        [TestCase("\"sim\":{\"time_step\":3}", "sim.time_step: must not exceed fitness.warmup")]
        [TestCase("\"early_stop\":{\"time\":2}", "early_stop.time: must be between")]
        [TestCase("\"early_stop\":{\"time\":15}", "early_stop.time: must be between")]
        [TestCase("\"sim\":{\"lane_spacing\":-1}", "sim.lane_spacing: must be at least 0")]
        [TestCase("\"sim\":{\"solver_iterations\":0}", "sim.solver_iterations: must be between 1 and 255")]
        [TestCase("\"sim\":{\"solver_iterations\":256}", "sim.solver_iterations: must be between 1 and 255")]
        [TestCase("\"sim\":{\"solver_iterations\":6.0}", "sim.solver_iterations: must be an integer")]
        [TestCase("\"start_from_reference\":1", "start_from_reference: must be true or false")]
        [TestCase("\"controller\":\"nn\",\"start_from_reference\":true",
            "start_from_reference: only allowed when controller is \"sine\"")]
        public void Bad_field_is_rejected(string field, string expected) =>
            StringAssert.Contains(expected, Error("{\"id\":\"a\"," + field + "}"));

        [Test]
        public void New_weights_default_to_zero_and_are_read()
        {
            FitnessSettings defaults = ConfigLoader.Parse("{\"id\":\"a\"}").Fitness;
            FitnessSettings read = ConfigLoader.Parse(
                "{\"id\":\"a\",\"fitness\":{\"w_torso\":0.5,\"w_slip\":0.25}}").Fitness;

            Assert.AreEqual(0, defaults.TorsoWeight);
            Assert.AreEqual(0, defaults.SlipWeight);
            Assert.AreEqual(0.5, read.TorsoWeight);
            Assert.AreEqual(0.25, read.SlipWeight);
        }

        [TestCase("\"w_torso\":-1", "fitness.w_torso: must be at least 0")]
        [TestCase("\"w_slip\":-1", "fitness.w_slip: must be at least 0")]
        [TestCase("\"w_torso\":NaN", "")]
        [TestCase("\"w_slip\":NaN", "")]
        public void Bad_new_weight_is_rejected(string field, string expected) =>
            StringAssert.Contains(expected, Error("{\"id\":\"a\",\"fitness\":{" + field + "}}"));

        [Test]
        public void Slip_weight_is_limited_by_the_largest_possible_penalty()
        {
            const string format = "{{\"id\":\"a\",\"fitness\":{{\"w_fallen\":0,\"w_airborne\":0,\"w_slip\":{0}}}}}";

            Assert.AreEqual(148, ConfigLoader.Parse(string.Format(format, 148)).Fitness.SlipWeight);
            StringAssert.Contains("w_slip", Error(string.Format(format, 149)));
        }

        [Test]
        public void Start_from_reference_is_read() =>
            Assert.IsTrue(ConfigLoader.Parse("{\"id\":\"a\",\"start_from_reference\":true}").StartFromReference);

        [TestCase(1)]
        [TestCase(255)]
        public void Solver_iterations_limits_are_accepted(int count) =>
            Assert.AreEqual(count, ConfigLoader.Parse(
                "{\"id\":\"a\",\"sim\":{\"solver_iterations\":" + count + "}}").Sim.SolverIterations);

        [TestCase("{")]
        [TestCase("")]
        [TestCase("{\"id\":\"a\"} x")]
        [TestCase("{\"id\":\"a\"}{}")]
        [TestCase("[{\"id\":\"a\"}]")]
        [TestCase("{\"id\":\"a\",\"id\":\"b\"}")]
        [TestCase("{\"id\":\"a\",\"sim\":{\"damping\":1,\"damping\":2}}")]
        public void Broken_document_is_rejected(string json) => Error(json);

        [TestCase("{}")]
        [TestCase("{\"id\":\"\"}")]
        [TestCase("{\"id\":\"../x\"}")]
        [TestCase("{\"id\":\"a b\"}")]
        [TestCase("{\"id\":\"\u015f\"}")]
        [TestCase("{\"id\":\"a\\n\"}")]
        [TestCase("{\"id\":5}")]
        public void Bad_id_is_reported_once(string json)
        {
            string message = Error(json);

            StringAssert.StartsWith("id: ", message);
            Assert.AreEqual(1, message.Split('\n').Count(), message);
        }

        [Test]
        public void Date_like_id_stays_text() =>
            Assert.AreEqual("2026-12-25", ConfigLoader.Parse("{\"id\":\"2026-12-25\"}").Id);

        [Test]
        public void Network_hidden_size_defaults_to_16() =>
            Assert.AreEqual(16, ConfigLoader.Parse("{\"id\":\"a\",\"controller\":\"nn\"}").NnHidden);

        [Test]
        public void Short_duration_needs_early_stop_off()
        {
            const string fitness = "{\"id\":\"a\",\"fitness\":{\"duration\":4}";

            Assert.AreEqual(4, ConfigLoader.Parse(fitness + ",\"early_stop\":{\"enabled\":false}}").Fitness.Duration);
            StringAssert.Contains("early_stop.time", Error(fitness + "}"));
        }

        [Test]
        public void Largest_seed_is_read() =>
            Assert.AreEqual(ulong.MaxValue, ConfigLoader.Parse("{\"id\":\"a\",\"seed\":18446744073709551615}").Seed);

        [Test]
        public void Integer_is_accepted_for_a_decimal_field() =>
            Assert.AreEqual(1, ConfigLoader.Parse("{\"id\":\"a\",\"mutation\":{\"body\":{\"rate\":1}}}").Ga.Body.Rate);

        [Test]
        public void Turkish_culture_does_not_change_numbers()
        {
            CultureInfo previous = Thread.CurrentThread.CurrentCulture;
            try
            {
                Thread.CurrentThread.CurrentCulture = new CultureInfo("tr-TR");

                ExperimentConfig c = ConfigLoader.Parse("{\"id\":\"a\",\"mutation\":{\"body\":{\"rate\":0.05}}}");

                Assert.AreEqual(0.05, c.Ga.Body.Rate);
                StringAssert.Contains("got 1.5", Error("{\"id\":\"a\",\"mutation\":{\"body\":{\"rate\":1.5}}}"));
            }
            finally
            {
                Thread.CurrentThread.CurrentCulture = previous;
            }
        }

        private static string Error(string json) =>
            Assert.Throws<ArgumentException>(() => ConfigLoader.Parse(json)).Message;
    }
}
