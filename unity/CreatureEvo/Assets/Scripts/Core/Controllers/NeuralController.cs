using System;
using Evo.Core.Genomes;

namespace Evo.Core.Controllers
{
    public sealed class NeuralController : IController
    {
        private readonly Genome _genome;
        private readonly double[] _inputs = new double[QuadrupedTemplate.NetInputCount];
        private readonly double[] _hidden;
        private readonly double[] _outputs = new double[QuadrupedTemplate.JointCount];

        public NeuralController(Genome genome)
        {
            _genome = genome;
            _hidden = new double[genome.Controller.Hidden];
        }

        public void ComputeTargets(double time, float[] sensors, float[] targets)
        {
            if (sensors.Length != QuadrupedTemplate.SensorCount)
                throw new ArgumentException(
                    $"Expected {QuadrupedTemplate.SensorCount} sensors, got {sensors.Length}.", nameof(sensors));

            for (int i = 0; i < sensors.Length; i++)
                _inputs[i] = sensors[i];

            double cycle = 2 * Math.PI * _genome.Controller.Frequency * time;
            _inputs[QuadrupedTemplate.SensorCount] = Math.Sin(cycle);
            _inputs[QuadrupedTemplate.SensorCount + 1] = Math.Cos(cycle);

            // Weight order: W1 row by row, b1, W2 row by row, b2.
            float[] weights = _genome.Controller.Weights;
            int next = 0;
            Layer(weights, ref next, _inputs, _hidden);

            Layer(weights, ref next, _hidden, _outputs);

            // Joint j belongs to part j + 1; part 0 is the torso.
            for (int joint = 0; joint < QuadrupedTemplate.JointCount; joint++)
                targets[joint] = (float)(_genome.Parts[joint + 1].JointLimit * _outputs[joint]);
        }

        private static void Layer(float[] weights, ref int next, double[] input, double[] output)
        {
            int bias = next + output.Length * input.Length;
            for (int o = 0; o < output.Length; o++)
            {
                double sum = weights[bias + o];
                for (int i = 0; i < input.Length; i++)
                    sum += weights[next++] * input[i];
                output[o] = Math.Tanh(sum);
            }

            next += output.Length;
        }
    }
}
