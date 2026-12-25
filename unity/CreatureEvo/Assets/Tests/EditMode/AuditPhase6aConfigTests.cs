using System;
using Evo.Core.Config;
using NUnit.Framework;

namespace Evo.Core.Tests
{
    // Expected values come from the phase 6a specification (section 2) and the design document, appendix A.
    public class AuditPhase6aConfigTests
    {
        static string WithSim(string simBody) => "{\"id\":\"a\",\"sim\":{" + simBody + "}}";

        static string ErrorOf(string json) =>
            Assert.Throws<ArgumentException>(() => ConfigLoader.Parse(json)).Message;

        [Test]
        public void NewFieldsHaveTheirDocumentedDefaults()
        {
            ExperimentConfig config = ConfigLoader.Parse("{\"id\":\"a\"}");
            Assert.That(config.Sim.LaneSpacing, Is.EqualTo(0.0));
            Assert.That(config.Sim.SolverIterations, Is.EqualTo(255));
            Assert.That(config.StartFromReference, Is.False);
        }

        [TestCase("0", 0.0)]
        [TestCase("0.0", 0.0)]
        [TestCase("20", 20.0)]
        [TestCase("0.5", 0.5)]
        public void LaneSpacingAcceptsZeroAndPositive(string value, double expected)
        {
            Assert.That(ConfigLoader.Parse(WithSim("\"lane_spacing\":" + value)).Sim.LaneSpacing, Is.EqualTo(expected));
        }

        [TestCase("-1")]
        [TestCase("-0.001")]
        [TestCase("\"0\"")]
        [TestCase("true")]
        [TestCase("null")]
        [TestCase("NaN")]
        [TestCase("-Infinity")]
        public void LaneSpacingRejectsNegativeAndNonNumbers(string value)
        {
            StringAssert.Contains("sim.lane_spacing", ErrorOf(WithSim("\"lane_spacing\":" + value)));
        }

        [TestCase(1)]
        [TestCase(6)]
        [TestCase(254)]
        [TestCase(255)]
        public void SolverIterationsAcceptsOneTo255(int value)
        {
            Assert.That(ConfigLoader.Parse(WithSim("\"solver_iterations\":" + value)).Sim.SolverIterations, Is.EqualTo(value));
        }

        [TestCase("0")]
        [TestCase("-1")]
        [TestCase("256")]
        [TestCase("6.5")]
        [TestCase("\"6\"")]
        [TestCase("true")]
        [TestCase("null")]
        [TestCase("4294967302")]            // 2^32 + 6: a plain int cast would give 6
        [TestCase("99999999999999999999")]
        public void SolverIterationsRejectsOutOfRangeAndNonIntegers(string value)
        {
            StringAssert.Contains("sim.solver_iterations", ErrorOf(WithSim("\"solver_iterations\":" + value)));
        }

        [TestCase("true", true)]
        [TestCase("false", false)]
        public void StartFromReferenceIsReadWithTheSineController(string value, bool expected)
        {
            ExperimentConfig config = ConfigLoader.Parse(
                "{\"id\":\"a\",\"controller\":\"sine\",\"start_from_reference\":" + value + "}");
            Assert.That(config.StartFromReference, Is.EqualTo(expected));
        }

        [Test]
        public void StartFromReferenceWorksWithTheDefaultController()
        {
            Assert.That(ConfigLoader.Parse("{\"id\":\"a\",\"start_from_reference\":true}").StartFromReference, Is.True);
        }

        [Test]
        public void StartFromReferenceWithNeuralNetIsAnError()
        {
            StringAssert.Contains("start_from_reference",
                ErrorOf("{\"id\":\"a\",\"controller\":\"nn\",\"start_from_reference\":true}"));
            StringAssert.Contains("start_from_reference",
                ErrorOf("{\"id\":\"a\",\"start_from_reference\":true,\"controller\":\"nn\"}"));
        }

        [Test]
        public void ExplicitFalseWithNeuralNetIsAllowed()
        {
            ExperimentConfig config = ConfigLoader.Parse(
                "{\"id\":\"a\",\"controller\":\"nn\",\"start_from_reference\":false}");
            Assert.That(config.StartFromReference, Is.False);
        }

        [TestCase("\"true\"")]
        [TestCase("1")]
        [TestCase("null")]
        [TestCase("{}")]
        public void StartFromReferenceRejectsNonBooleans(string value)
        {
            StringAssert.Contains("start_from_reference", ErrorOf("{\"id\":\"a\",\"start_from_reference\":" + value + "}"));
        }

        [Test]
        public void MisplacedOrMisspelledFieldsAreErrors()
        {
            StringAssert.Contains("sim.start_from_reference", ErrorOf(WithSim("\"start_from_reference\":true")));
            StringAssert.Contains("sim.solver_iteration", ErrorOf(WithSim("\"solver_iteration\":6")));
            StringAssert.Contains("solver_iterations", ErrorOf("{\"id\":\"a\",\"solver_iterations\":6}"));
            StringAssert.Contains("lane_spacing", ErrorOf("{\"id\":\"a\",\"lane_spacing\":1}"));
        }

        [Test]
        public void EveryErrorIsListedInOneMessage()
        {
            string message = ErrorOf("{\"id\":\"a\",\"controller\":\"nn\",\"start_from_reference\":true,\"bogus\":1," +
                "\"population_size\":\"x\",\"sim\":{\"lane_spacing\":-1,\"solver_iterations\":0,\"other\":2}}");
            StringAssert.Contains("start_from_reference", message);
            StringAssert.Contains("bogus", message);
            StringAssert.Contains("population_size", message);
            StringAssert.Contains("sim.lane_spacing", message);
            StringAssert.Contains("sim.solver_iterations", message);
            StringAssert.Contains("sim.other", message);
        }
    }
}
