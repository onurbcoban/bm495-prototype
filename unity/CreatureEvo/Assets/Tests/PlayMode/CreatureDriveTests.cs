using System;
using Evo.Core;
using Evo.Core.Genomes;
using NUnit.Framework;
using UnityEngine;

namespace Evo.Sim.Tests
{
    public class CreatureDriveTests : PhysicsTestBase
    {
        // Reference hip 0 with offset 0.5: 0.785 * 0.5 rad.
        private const float HipTarget = 0.3925f;

        [Test]
        public void Offset_moves_only_the_first_hip_to_its_target()
        {
            Genome genome = Still();
            genome.Parts[1].Offset = 0.5f;
            Creature creature = Hang(genome);

            DriveSteps(creature, 0, 100);

            Assert.AreEqual(HipTarget, creature.JointAngle(0), 0.02f);
            for (int joint = 1; joint < QuadrupedTemplate.JointCount; joint++)
                Assert.AreEqual(0f, creature.JointAngle(joint), 0.02f, $"joint {joint}");
        }

        [Test]
        public void Positive_hip_angle_swings_the_foot_towards_plus_x()
        {
            Genome genome = Still();
            genome.Parts[1].Offset = 0.5f;
            Creature creature = Hang(genome);
            ArticulationBody upper = creature.Parts[QuadrupedTemplate.UpperPart(0)];
            ArticulationBody lower = creature.Parts[QuadrupedTemplate.LowerPart(0)];
            Vector3 hip = upper.transform.TransformPoint(upper.anchorPosition);
            float z = lower.transform.position.z;

            DriveSteps(creature, 0, 100);

            Vector3 offset = lower.transform.position - hip;
            Assert.AreEqual(0.143f, offset.x, 0.01f);
            Assert.AreEqual(-0.346f, offset.y, 0.01f);
            Assert.AreEqual(z, lower.transform.position.z, 0.01f);
        }

        [Test]
        public void Full_offset_does_not_overshoot_the_joint_limit()
        {
            Genome genome = Still();
            genome.Parts[1].Offset = 1f;
            Creature creature = Hang(genome);

            for (int step = 0; step < 100; step++)
            {
                DriveSteps(creature, step, 1);
                Assert.LessOrEqual(creature.JointAngle(0), genome.Parts[1].JointLimit + 0.02f, $"step {step}");
            }
        }

        [Test]
        public void Neural_genome_drives_with_finite_targets()
        {
            Creature creature = Hang(GenomeFactory.Random(ControllerKind.NeuralNet, 8, new Rng(1)));

            DriveSteps(creature, 0, 10);

            for (int i = 1; i < creature.Parts.Count; i++)
                Assert.IsTrue(float.IsFinite(creature.Parts[i].xDrive.target), $"part {i}");
        }

        [Test]
        public void Drive_feeds_the_sensors_to_the_controller()
        {
            // One hidden neuron that reads only the torso's up.y (sensor 13, here 1) and drives only joint 0.
            Genome genome = GenomeFactory.Random(ControllerKind.NeuralNet, 1, new Rng(1));
            float[] weights = genome.Controller.Weights;
            Array.Clear(weights, 0, weights.Length);
            weights[13] = 3f;
            weights[QuadrupedTemplate.NetInputCount + 1] = 3f;
            Creature creature = Hang(genome);

            creature.Drive(0.0);

            double expected = genome.Parts[1].JointLimit * Math.Tanh(3 * Math.Tanh(3)) * Mathf.Rad2Deg;
            Assert.AreEqual(expected, creature.Parts[1].xDrive.target, 0.01);
            Assert.AreEqual(0f, creature.Parts[2].xDrive.target, 0.01f);
        }

        [Test]
        public void Resting_creature_still_follows_a_new_target()
        {
            Genome genome = Still();
            Creature creature = Hang(genome);
            DriveSteps(creature, 0, 250);

            genome.Parts[1].Offset = 0.5f;
            DriveSteps(creature, 250, 100);

            Assert.AreEqual(HipTarget, creature.JointAngle(0), 0.02f);
        }

        // Reference body with every wave flat, so Offset alone sets the targets.
        private static Genome Still()
        {
            Genome genome = GenomeFactory.Reference();
            for (int part = 1; part < genome.Parts.Count; part++)
                genome.Parts[part].Amplitude = 0f;
            return genome;
        }

        private Creature Hang(Genome genome)
        {
            Creature creature = Build(genome);
            creature.Parts[0].immovable = true;
            return creature;
        }

        private static void DriveSteps(Creature creature, int firstStep, int count)
        {
            for (int step = firstStep; step < firstStep + count; step++)
            {
                creature.Drive(step * 0.02);
                Simulate(1);
            }
        }
    }
}
