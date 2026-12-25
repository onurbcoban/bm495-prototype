using System;
using Evo.Core.Genomes;
using NUnit.Framework;
using UnityEngine;

namespace Evo.Sim.Tests
{
    public sealed class AuditPhase4DriveTests : AuditPhase4SceneTests
    {
        private static double Target(Creature creature, int joint)
        {
            return creature.Parts[joint + 1].xDrive.target * Math.PI / 180.0;
        }

        // Limit 0.785; hips 0.6 sin(2 pi t + 0, pi, pi, 0); knees 0.4 with the hip phase + pi / 2.
        [TestCase(0.0, 0.0, 0.314)]
        [TestCase(0.25, 0.471, 0.0)]
        [TestCase(0.5, 0.0, -0.314)]
        [TestCase(0.75, -0.471, 0.0)]
        public void Reference_TargetsAreHandComputed(double time, double hip, double knee)
        {
            Creature creature = Build(GenomeFactory.Reference(), Vector3.zero);
            creature.Drive(time);

            double[] legSign = { 1, -1, -1, 1 };
            for (int leg = 0; leg < 4; leg++)
            {
                Assert.That(Target(creature, 2 * leg), Is.EqualTo(legSign[leg] * hip).Within(1e-3), "hip " + leg);
                Assert.That(Target(creature, 2 * leg + 1), Is.EqualTo(legSign[leg] * knee).Within(1e-3), "knee " + leg);
            }
        }

        [Test]
        public void SineTargets_FollowTheClampedFormula([Values(0.0, 0.02, 1.24, 14.98)] double time)
        {
            for (ulong seed = 20; seed < 40; seed++)
            {
                Genome genome = RandomGenome(ControllerKind.Sine, seed);
                Creature creature = Build(genome, new Vector3(0f, 0f, 2f * seed));
                creature.Drive(time);
                for (int joint = 0; joint < 8; joint++)
                {
                    PartGene gene = genome.Parts[joint + 1];
                    double wave = gene.Amplitude * Math.Sin(2 * Math.PI * genome.Controller.Frequency * time + gene.Phase) + gene.Offset;
                    double expected = gene.JointLimit * Math.Max(-1.0, Math.Min(1.0, wave));
                    Assert.That(Target(creature, joint), Is.EqualTo(expected).Within(1e-3), "seed " + seed + " joint " + joint);
                }
            }
        }

        [Test]
        public void NetworkTargets_UseFreshSensorsAndTime()
        {
            Genome genome = RandomGenome(ControllerKind.NeuralNet, 41);
            Creature creature = Build(genome, Vector3.zero);
            for (int step = 0; step < 60; step++)
            {
                double time = step * 0.02;
                var input = new float[20];
                Array.Copy(Sensors(creature), input, 18);
                input[18] = (float)Math.Sin(2 * Math.PI * genome.Controller.Frequency * time);
                input[19] = (float)Math.Cos(2 * Math.PI * genome.Controller.Frequency * time);
                double[] expected = Network(genome.Controller.Weights, input);

                creature.Drive(time);

                for (int joint = 0; joint < 8; joint++)
                {
                    Assert.That(Target(creature, joint), Is.EqualTo(genome.Parts[joint + 1].JointLimit * expected[joint]).Within(2e-3),
                        "step " + step + " joint " + joint);
                }
                Physics.Simulate(Step);
            }
        }

        // Weight order from Ek A: W1 by rows, b1, W2 by rows, b2; 20 inputs, 16 hidden, 8 outputs.
        private static double[] Network(float[] w, float[] input)
        {
            var hidden = new double[16];
            for (int h = 0; h < 16; h++)
            {
                double sum = w[320 + h];
                for (int i = 0; i < 20; i++)
                {
                    sum += w[h * 20 + i] * input[i];
                }
                hidden[h] = Math.Tanh(sum);
            }
            var output = new double[8];
            for (int o = 0; o < 8; o++)
            {
                double sum = w[464 + o];
                for (int h = 0; h < 16; h++)
                {
                    sum += w[336 + o * 16 + h] * hidden[h];
                }
                output[o] = Math.Tanh(sum);
            }
            return output;
        }

        [Test]
        public void Joints_ReachDistinctTargets_WithPositiveTowardsPlusX()
        {
            float[] offsets = { 0.5f, -0.25f, -0.5f, 0.75f, 0.2f, 0.4f, -0.8f, -0.3f };
            Genome genome = StillGenome();
            for (int joint = 0; joint < 8; joint++)
            {
                genome.Parts[joint + 1].Offset = offsets[joint];
            }
            Creature creature = Build(genome, new Vector3(0f, 5f, 0f));
            Weightless(creature);
            creature.Parts[0].immovable = true;
            Vector3 torso = creature.Position;

            for (int step = 0; step < 250; step++)
            {
                creature.Drive(step * 0.02);
                Physics.Simulate(Step);
            }

            for (int leg = 0; leg < 4; leg++)
            {
                PartGene upper = genome.Parts[2 * leg + 1];
                float hip = 0.785f * offsets[2 * leg];
                float knee = 0.785f * offsets[2 * leg + 1];
                Assert.That(creature.JointAngle(2 * leg), Is.EqualTo(hip).Within(0.01f), "hip " + leg);
                Assert.That(creature.JointAngle(2 * leg + 1), Is.EqualTo(knee).Within(0.01f), "knee " + leg);

                Vector3 hipPoint = torso + new Vector3(upper.AnchorU * 0.4f, -0.075f, upper.AnchorV * 0.3f);
                Vector3 kneePoint = hipPoint + 0.25f * new Vector3(Mathf.Sin(hip), -Mathf.Cos(hip), 0f);
                Vector3 footPoint = kneePoint + 0.25f * new Vector3(Mathf.Sin(hip + knee), -Mathf.Cos(hip + knee), 0f);
                Transform foot = creature.Parts[2 * leg + 2].transform;
                Vector3 centre = Centre(creature.Parts[2 * leg + 2]);
                AssertVector(kneePoint, centre + foot.up * 0.125f, 0.01f, "knee point " + leg);
                AssertVector(footPoint, centre - foot.up * 0.125f, 0.01f, "foot point " + leg);
            }
        }

        [Test]
        public void RestingCreature_OnTheGround_FollowsALaterTarget()
        {
            Creature creature = Build(StillThenMovingGenome(), Vector3.zero);
            FollowAfterRest(creature);
        }

        [Test]
        public void RestingCreature_HeldInTheAir_FollowsALaterTarget()
        {
            Creature creature = Build(StillThenMovingGenome(), new Vector3(0f, 5f, 0f));
            Weightless(creature);
            creature.Parts[0].immovable = true;
            FollowAfterRest(creature);
        }

        // Target is 0 at t = 0 and 0.4 * 0.785 = 0.314 rad on every hip at t = 0.25.
        private static Genome StillThenMovingGenome()
        {
            Genome genome = StillGenome();
            genome.Controller.Frequency = 1f;
            for (int leg = 0; leg < 4; leg++)
            {
                genome.Parts[2 * leg + 1].Amplitude = 0.4f;
            }
            return genome;
        }

        private static void FollowAfterRest(Creature creature)
        {
            for (int step = 0; step < 500; step++)
            {
                creature.Drive(0.0);
                Physics.Simulate(Step);
            }
            Assert.That(creature.JointAngle(0), Is.EqualTo(0f).Within(0.05f), "it must rest at the first target");

            for (int step = 0; step < 50; step++)
            {
                creature.Drive(0.25);
                Physics.Simulate(Step);
            }
            for (int leg = 0; leg < 4; leg++)
            {
                Assert.That(creature.JointAngle(2 * leg), Is.EqualTo(0.314f).Within(0.08f), "hip " + leg);
            }
        }

        [Test]
        public void SaturatedSine_MovesAgainAfterItsPlateau()
        {
            Genome genome = StillGenome();
            genome.Controller.Frequency = 0.3f;
            for (int i = 1; i < 9; i++)
            {
                genome.Parts[i].Amplitude = 1f;
                genome.Parts[i].Offset = 1f;
            }
            Creature creature = Build(genome, new Vector3(0f, 5f, 0f));
            Weightless(creature);
            creature.Parts[0].immovable = true;

            // sin >= 0 until t = 1.667 s, so the target stays at the limit; at t = 2.5 s it is 0.
            for (int step = 0; step <= 125; step++)
            {
                creature.Drive(step * 0.02);
                Physics.Simulate(Step);
                if (step == 80)
                {
                    Assert.That(creature.JointAngle(0), Is.EqualTo(0.785f).Within(0.03f));
                }
            }
            for (int joint = 0; joint < 8; joint++)
            {
                Assert.That(creature.JointAngle(joint), Is.EqualTo(0f).Within(0.08f), "joint " + joint);
            }
        }
    }
}
