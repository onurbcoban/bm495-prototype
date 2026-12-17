using System;
using Evo.Core.Controllers;
using Evo.Core.Genomes;
using NUnit.Framework;

namespace Evo.Core.Tests
{
    public class NeuralControllerTests
    {
        private const float Tolerance = 1e-5f;

        // Weight layout for one hidden neuron: W1 (20), b1 (1), W2 (8), b2 (8).
        private const int W1 = 0, W2 = 21, B2 = 29;

        [Test]
        public void Zero_weights_give_zero_targets()
        {
            CollectionAssert.AreEqual(new float[8], Targets(Blank(), 0.1, 0f));
        }

        [Test]
        public void Signal_flows_through_both_layers()
        {
            Genome genome = Blank();
            genome.Controller.Weights[W1] = 1f;
            genome.Controller.Weights[W2] = 1f;

            float expected = 0.785f * (float)Math.Tanh(Math.Tanh(0.5));
            Assert.AreEqual(expected, Targets(genome, 0, 0.5f)[0], Tolerance);
        }

        [Test]
        public void Output_bias_maps_to_its_joint()
        {
            Genome genome = Blank();
            genome.Controller.Weights[B2 + 3] = 0.5f;

            var expected = new float[8];
            expected[3] = 0.785f * (float)Math.Tanh(0.5);
            float[] actual = Targets(genome, 0, 0f);
            for (int i = 0; i < 8; i++)
                Assert.AreEqual(expected[i], actual[i], Tolerance, $"joint {i}");
        }

        [Test]
        public void Clock_inputs_follow_frequency()
        {
            Genome genome = Blank();
            genome.Controller.Weights[W1 + 18] = 1f;
            genome.Controller.Weights[W2] = 1f;

            float expected = 0.785f * (float)Math.Tanh(Math.Tanh(1));
            Assert.AreEqual(expected, Targets(genome, 0.25, 0f)[0], Tolerance);
        }

        [Test]
        public void Rejects_wrong_sensor_count()
        {
            var controller = new NeuralController(Blank());

            Assert.Throws<ArgumentException>(() => controller.ComputeTargets(0, new float[20], new float[8]));
        }

        [Test]
        public void Factory_picks_controller_by_kind()
        {
            Assert.IsInstanceOf<NeuralController>(ControllerFactory.Create(Blank()));
            Assert.IsInstanceOf<SineController>(ControllerFactory.Create(GenomeFactory.Reference()));
        }

        // Reference body (all joint limits 0.785) with a zeroed one-neuron network at 1 Hz.
        private static Genome Blank()
        {
            Genome genome = QuadrupedTemplate.CreateEmpty(ControllerKind.NeuralNet, 1);
            genome.SetBodyGenes(GenomeFactory.Reference().GetBodyGenes());
            genome.Controller.Frequency = 1f;
            return genome;
        }

        private static float[] Targets(Genome genome, double time, float firstSensor)
        {
            var sensors = new float[QuadrupedTemplate.SensorCount];
            sensors[0] = firstSensor;
            var targets = new float[QuadrupedTemplate.JointCount];
            new NeuralController(genome).ComputeTargets(time, sensors, targets);
            return targets;
        }
    }
}
