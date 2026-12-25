using System;
using Evo.Core.Controllers;
using Evo.Core.Genomes;
using NUnit.Framework;

namespace Evo.Core.Tests
{
    // Black-box audit: every expected value is derived from design Ek A and the phase 2 plan.
    public class AuditPhase2ControllersTests
    {
        const int Joints = 8;
        const int Sensors = 18;
        const int Inputs = 20;

        static float[] Filled(int count, float value)
        {
            var result = new float[count];
            for (int i = 0; i < count; i++) result[i] = value;
            return result;
        }

        static float[] Run(IController controller, double time, float[] sensors)
        {
            var targets = Filled(Joints, 123f);
            controller.ComputeTargets(time, sensors, targets);
            return targets;
        }

        static void AssertTargets(double[] expected, float[] actual, double tolerance)
        {
            for (int j = 0; j < Joints; j++)
                Assert.That(actual[j], Is.EqualTo(expected[j]).Within(tolerance), "joint " + j);
        }

        static Genome EmptySine(float frequency)
        {
            var genome = QuadrupedTemplate.CreateEmpty(ControllerKind.Sine, 0);
            genome.Controller.Frequency = frequency;
            return genome;
        }

        static void SetJoint(Genome genome, int joint, float limit, float amplitude, float phase, float offset)
        {
            var part = genome.Parts[joint + 1];
            part.JointLimit = limit;
            part.Amplitude = amplitude;
            part.Phase = phase;
            part.Offset = offset;
        }

        // Joint limits are 0.5, 0.6, ... 1.2 so that a mixed-up joint index is visible.
        static Genome EmptyNet(int hidden, float frequency)
        {
            var genome = QuadrupedTemplate.CreateEmpty(ControllerKind.NeuralNet, hidden);
            genome.Controller.Frequency = frequency;
            for (int j = 0; j < Joints; j++) genome.Parts[j + 1].JointLimit = LimitOf(j);
            for (int i = 0; i < genome.Controller.Weights.Length; i++) genome.Controller.Weights[i] = 0f;
            return genome;
        }

        static float LimitOf(int joint) => 0.5f + 0.1f * joint;

        // --- Sine -------------------------------------------------------------------------------

        // Reference: limit 0.785, 1 Hz, hips 0.6 at phases 0, pi, pi, 0; knees 0.4 at hip phase + pi/2.
        [Test]
        public void Sine_Reference_AtTimeZero()
        {
            var expected = new[] { 0, 0.314, 0, -0.314, 0, -0.314, 0, 0.314 };
            AssertTargets(expected, Run(new SineController(GenomeFactory.Reference()), 0, new float[Sensors]), 1e-4);
        }

        [Test]
        public void Sine_Reference_AtQuarterPeriod()
        {
            var expected = new[] { 0.471, 0, -0.471, 0, -0.471, 0, 0.471, 0 };
            AssertTargets(expected, Run(new SineController(GenomeFactory.Reference()), 0.25, new float[Sensors]), 1e-4);
        }

        // sin(pi/6) = 0.5 and sin(pi/6 + pi/2) = 0.8660254.
        [Test]
        public void Sine_Reference_AtTwelfthPeriod()
        {
            var expected = new[] { 0.2355, 0.271932, -0.2355, -0.271932, -0.2355, -0.271932, 0.2355, 0.271932 };
            AssertTargets(expected, Run(new SineController(GenomeFactory.Reference()), 1.0 / 12, new float[Sensors]), 1e-4);
        }

        [Test]
        public void Sine_IsPeriodic_AtEndOfAFifteenSecondRun()
        {
            var controller = new SineController(GenomeFactory.Reference());
            var expected = Array.ConvertAll(Run(controller, 1.0 / 12, new float[Sensors]), x => (double)x);
            AssertTargets(expected, Run(controller, 15 + 1.0 / 12, new float[Sensors]), 1e-4);
            AssertTargets(expected, Run(controller, 1000 + 1.0 / 12, new float[Sensors]), 1e-4);
        }

        [Test]
        public void Sine_ClampsTheSumOfWaveAndOffset_ThenScalesByLimit()
        {
            float half = (float)(Math.PI / 2);
            var genome = EmptySine(1f);
            SetJoint(genome, 0, 0.8f, 1f, half, 0.5f);          // 1.5  -> 1
            SetJoint(genome, 1, 0.8f, 1f, 3 * half, -1f);       // -2   -> -1
            SetJoint(genome, 2, 0.8f, 1f, half, -0.5f);         // 0.5, only the sum is clamped
            SetJoint(genome, 3, 0.8f, 0.5f, half, 0.25f);       // 0.75
            SetJoint(genome, 4, 0.8f, 0f, half, 1f);            // 1
            SetJoint(genome, 5, 0.8f, 0f, half, -1f);           // -1
            SetJoint(genome, 6, 0.8f, 0f, half, 0f);            // 0
            SetJoint(genome, 7, 0.4f, 1f, half, 1f);            // 2 -> 1, limit 0.4
            var expected = new[] { 0.8, -0.8, 0.4, 0.6, 0.8, -0.8, 0, 0.4 };
            AssertTargets(expected, Run(new SineController(genome), 0, new float[Sensors]), 1e-5);
        }

        // 0.5 Hz: the quarter period is 0.5 s.
        [Test]
        public void Sine_UsesTheFrequencyGene()
        {
            var genome = EmptySine(0.5f);
            for (int j = 0; j < Joints; j++) SetJoint(genome, j, 1f, 0.1f * (j + 1), 0f, 0f);
            var expected = new[] { 0.1, 0.2, 0.3, 0.4, 0.5, 0.6, 0.7, 0.8 };
            AssertTargets(expected, Run(new SineController(genome), 0.5, new float[Sensors]), 1e-5);
        }

        [Test]
        public void Sine_MatchesTheFormula_ForRandomGenomes()
        {
            for (ulong seed = 1; seed <= 20; seed++)
            {
                var genome = GenomeFactory.Random(ControllerKind.Sine, 0, new Rng(seed));
                double time = 0.37 * seed;
                var expected = new double[Joints];
                for (int j = 0; j < Joints; j++)
                {
                    var part = genome.Parts[j + 1];
                    double wave = part.Amplitude * Math.Sin(2 * Math.PI * genome.Controller.Frequency * time + part.Phase);
                    expected[j] = part.JointLimit * Math.Max(-1, Math.Min(1, wave + part.Offset));
                }
                AssertTargets(expected, Run(new SineController(genome), time, new float[Sensors]), 1e-4);
            }
        }

        [Test]
        public void Sine_IgnoresSensors()
        {
            var controller = new SineController(GenomeFactory.Reference());
            var expected = Run(controller, 0.1, new float[Sensors]);
            Assert.That(Run(controller, 0.1, Filled(Sensors, float.NaN)), Is.EqualTo(expected));
            Assert.That(Run(controller, 0.1, null), Is.EqualTo(expected));
        }

        // --- Neural net -------------------------------------------------------------------------

        [Test]
        public void Net_WeightCount_Is472ForSixteenHidden()
        {
            Assert.That(QuadrupedTemplate.CreateEmpty(ControllerKind.NeuralNet, 16).Controller.Weights.Length, Is.EqualTo(472));
        }

        // hidden = 2: W1 is [0..39], b1 [40..41], W2 [42..57], b2 [58..65].
        [Test]
        public void Net_OutputBias_IsLastAndPerJoint()
        {
            var genome = EmptyNet(2, 1f);
            Assert.That(genome.Controller.Weights.Length, Is.EqualTo(66));
            for (int j = 0; j < Joints; j++) genome.Controller.Weights[58 + j] = 0.25f * (j - 3);
            var expected = new double[Joints];
            for (int j = 0; j < Joints; j++) expected[j] = LimitOf(j) * Math.Tanh(0.25 * (j - 3));
            AssertTargets(expected, Run(new NeuralController(genome), 0, new float[Sensors]), 1e-5);
        }

        // Input 3 -> hidden 1 -> output 6, everything else silent.
        [Test]
        public void Net_WeightMatrices_AreRowMajor()
        {
            var genome = EmptyNet(2, 1f);
            genome.Controller.Weights[1 * Inputs + 3] = 2f;
            genome.Controller.Weights[42 + 6 * 2 + 1] = 1.5f;
            var sensors = new float[Sensors];
            for (int i = 0; i < Sensors; i++) sensors[i] = 0.01f * i;
            sensors[3] = 0.4f;
            var expected = new double[Joints];
            expected[6] = LimitOf(6) * Math.Tanh(1.5 * Math.Tanh(0.8));
            AssertTargets(expected, Run(new NeuralController(genome), 0, sensors), 1e-5);
        }

        [Test]
        public void Net_HiddenBias_FollowsFirstMatrix()
        {
            var genome = EmptyNet(2, 1f);
            genome.Controller.Weights[41] = -0.7f;
            genome.Controller.Weights[42 + 2 * 2 + 1] = 1f;
            var expected = new double[Joints];
            expected[2] = LimitOf(2) * Math.Tanh(Math.Tanh(-0.7));
            AssertTargets(expected, Run(new NeuralController(genome), 0, new float[Sensors]), 1e-5);
        }

        // 2 Hz: t = 0 -> (0, 1); t = 1/16 -> (sqrt 0.5, sqrt 0.5); t = 1/8 -> (1, 0); t = 3/8 -> (-1, 0).
        [TestCase(0.0, 0.0, 1.0)]
        [TestCase(0.0625, 0.70710678, 0.70710678)]
        [TestCase(0.125, 1.0, 0.0)]
        [TestCase(0.375, -1.0, 0.0)]
        public void Net_ClockInputs_AreSineThenCosine(double time, double sine, double cosine)
        {
            var genome = EmptyNet(2, 2f);
            genome.Controller.Weights[0 * Inputs + 18] = 1f;
            genome.Controller.Weights[1 * Inputs + 19] = 1f;
            genome.Controller.Weights[42 + 0 * 2 + 0] = 1f;
            genome.Controller.Weights[42 + 1 * 2 + 1] = 1f;
            var expected = new double[Joints];
            expected[0] = LimitOf(0) * Math.Tanh(Math.Tanh(sine));
            expected[1] = LimitOf(1) * Math.Tanh(Math.Tanh(cosine));
            AssertTargets(expected, Run(new NeuralController(genome), time, new float[Sensors]), 1e-5);
        }

        [Test]
        public void Net_MatchesTheFormula_ForRandomGenomes([Values(1, 5, 16)] int hidden)
        {
            for (ulong seed = 1; seed <= 10; seed++)
            {
                var rng = new Rng(seed);
                var genome = GenomeFactory.Random(ControllerKind.NeuralNet, hidden, rng);
                var sensors = new float[Sensors];
                for (int i = 0; i < Sensors; i++) sensors[i] = rng.Range(-1f, 1f);
                double time = 0.29 * seed;
                AssertTargets(ExpectedNet(genome, hidden, time, sensors), Run(new NeuralController(genome), time, sensors), 2e-4);
            }
        }

        static double[] ExpectedNet(Genome genome, int hidden, double time, float[] sensors)
        {
            var w = genome.Controller.Weights;
            var x = new double[Inputs];
            for (int i = 0; i < Sensors; i++) x[i] = sensors[i];
            x[18] = Math.Sin(2 * Math.PI * genome.Controller.Frequency * time);
            x[19] = Math.Cos(2 * Math.PI * genome.Controller.Frequency * time);
            int b1 = hidden * Inputs, w2 = b1 + hidden, b2 = w2 + Joints * hidden;
            var h = new double[hidden];
            for (int n = 0; n < hidden; n++)
            {
                double sum = w[b1 + n];
                for (int i = 0; i < Inputs; i++) sum += w[n * Inputs + i] * x[i];
                h[n] = Math.Tanh(sum);
            }
            var targets = new double[Joints];
            for (int j = 0; j < Joints; j++)
            {
                double sum = w[b2 + j];
                for (int n = 0; n < hidden; n++) sum += w[w2 + j * hidden + n] * h[n];
                targets[j] = genome.Parts[j + 1].JointLimit * Math.Tanh(sum);
            }
            return targets;
        }

        [Test]
        public void Net_IsStateless_AndLeavesSensorsAlone()
        {
            var genome = GenomeFactory.Random(ControllerKind.NeuralNet, 16, new Rng(3));
            var controller = new NeuralController(genome);
            var sensors = Filled(Sensors, 0.5f);
            var first = Run(controller, 0.2, sensors);
            Run(controller, 7.7, Filled(Sensors, -1f));
            Assert.That(Run(controller, 0.2, sensors), Is.EqualTo(first));
            Assert.That(sensors, Is.EqualTo(Filled(Sensors, 0.5f)));
        }

        [TestCase(0)]
        [TestCase(17)]
        [TestCase(19)]
        [TestCase(20)]
        public void Net_WrongSensorCount_Throws(int count)
        {
            var controller = new NeuralController(EmptyNet(2, 1f));
            Assert.Catch<ArgumentException>(() => controller.ComputeTargets(0, new float[count], new float[Joints]));
        }

        // --- Factory ----------------------------------------------------------------------------

    }
}
