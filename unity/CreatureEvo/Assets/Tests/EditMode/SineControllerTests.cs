using Evo.Core.Controllers;
using Evo.Core.Genomes;
using NUnit.Framework;

namespace Evo.Core.Tests
{
    public class SineControllerTests
    {
        private const float Tolerance = 1e-4f;

        [Test]
        public void Reference_at_time_zero()
        {
            float[] targets = Targets(GenomeFactory.Reference(), 0);

            Assert.AreEqual(0f, targets[0], Tolerance);
            Assert.AreEqual(0.314f, targets[1], Tolerance);
        }

        [Test]
        public void Reference_at_quarter_period()
        {
            float[] targets = Targets(GenomeFactory.Reference(), 0.25);

            Assert.AreEqual(0.471f, targets[0], Tolerance);
            Assert.AreEqual(-0.471f, targets[2], Tolerance);
        }

        [Test]
        public void Output_is_clamped_to_joint_limit()
        {
            Genome genome = GenomeFactory.Reference();
            genome.Parts[1].Amplitude = 1f;
            genome.Parts[1].Offset = 1f;
            genome.Parts[1].Phase = 0f;

            Assert.AreEqual(0.785f, Targets(genome, 0.25)[0], Tolerance);
        }

        private static float[] Targets(Genome genome, double time)
        {
            var targets = new float[QuadrupedTemplate.JointCount];
            new SineController(genome).ComputeTargets(time, new float[QuadrupedTemplate.SensorCount], targets);
            return targets;
        }
    }
}
