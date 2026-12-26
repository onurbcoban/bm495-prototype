using System;
using Evo.Core;
using Evo.Core.Genomes;
using NUnit.Framework;
using UnityEngine;

namespace Evo.Sim.Tests
{
    public class CreatureMeasurementTests : PhysicsTestBase
    {
        private readonly float[] _sensors = new float[QuadrupedTemplate.SensorCount];

        [Test]
        public void Fresh_reference_stands_level_on_four_feet()
        {
            Creature creature = Build(GenomeFactory.Reference());

            creature.ReadSensors(_sensors);

            for (int joint = 0; joint < QuadrupedTemplate.JointCount; joint++)
                Assert.AreEqual(0f, _sensors[joint], 1e-4f, $"joint {joint}");
            AssertFeet(1f);
            AssertVector(Vector3.up, 12, 1e-4f);
            AssertVector(Vector3.right, 15, 1e-4f);
            Assert.AreEqual(0.585f, creature.Position.y, 1e-4f);
            Assert.AreEqual(0.0, creature.Tilt, 1e-3);
            Assert.IsFalse(creature.Airborne);
            Assert.IsFalse(creature.Unstable);
        }

        [Test]
        public void Creature_above_the_ground_is_airborne()
        {
            Creature creature = Build(GenomeFactory.Reference(), Vector3.up);

            creature.ReadSensors(_sensors);

            AssertFeet(0f);
            Assert.IsTrue(creature.Airborne);
        }

        [Test]
        public void Joint_angle_is_reported_relative_to_its_limit()
        {
            Genome genome = GenomeFactory.Reference();
            genome.Parts[1].Amplitude = 0f;
            genome.Parts[1].Offset = 0.5f;
            Creature creature = Build(genome);
            creature.Parts[0].immovable = true;

            for (int step = 0; step < 100; step++)
            {
                creature.Drive(step * 0.02);
                Simulate(1);
            }

            creature.ReadSensors(_sensors);
            Assert.AreEqual(0.5f, _sensors[0], 0.03f);
        }

        [Test]
        public void Rolled_torso_reports_tilt_and_forward()
        {
            Creature creature = Build(GenomeFactory.Reference());
            creature.Parts[0].TeleportRoot(new Vector3(0f, 2f, 0f), Quaternion.Euler(0f, 0f, 90f));

            Simulate(1);

            creature.ReadSensors(_sensors);
            Assert.AreEqual(Math.PI / 2, creature.Tilt, 0.05);
            AssertVector(Vector3.up, 15, 0.05f);
        }

        [Test]
        public void Creature_on_its_back_has_no_foot_contact_but_is_not_airborne()
        {
            Creature creature = Build(GenomeFactory.Reference());
            // Torso half height plus the spawn clearance, legs pointing up.
            creature.Parts[0].TeleportRoot(new Vector3(0f, 0.085f, 0f), Quaternion.Euler(0f, 0f, 180f));

            Simulate(50);

            creature.ReadSensors(_sensors);
            AssertFeet(0f);
            Assert.IsFalse(creature.Airborne);
        }

        [TestCase(60f, true)]
        [TestCase(40f, false)]
        public void Fast_parts_make_the_creature_unstable(float speed, bool unstable)
        {
            Creature creature = Build(GenomeFactory.Reference(), Vector3.up);
            creature.Parts[0].linearVelocity = new Vector3(speed, 0f, 0f);

            Simulate(1);

            Assert.AreEqual(unstable, creature.Unstable);
        }

        [Test]
        public void Sensor_array_of_the_wrong_length_is_rejected()
        {
            Creature creature = Build(GenomeFactory.Reference());

            Assert.Throws<ArgumentException>(() => creature.ReadSensors(new float[QuadrupedTemplate.SensorCount - 1]));
        }

        [Test]
        public void Fresh_reference_has_its_feet_one_centimetre_up_and_does_not_slip()
        {
            Creature creature = Build(GenomeFactory.Reference());
            var heights = new float[QuadrupedTemplate.PartCount];

            creature.ReadHeights(heights);

            Assert.AreEqual(0.0, creature.SlipSpeed);
            float lowest = float.MaxValue;
            for (int leg = 0; leg < QuadrupedTemplate.LegCount; leg++)
                lowest = Mathf.Min(lowest, heights[QuadrupedTemplate.LowerPart(leg)]);
            Assert.AreEqual(0.01f, lowest, 1e-5f);
        }

        [Test]
        public void Heights_and_slip_speed_match_the_eight_corners_of_every_box()
        {
            var creatures = new Creature[5];
            for (int i = 0; i < creatures.Length; i++)
                creatures[i] = Build(
                    i % 2 == 0
                        ? GenomeFactory.Random(ControllerKind.Sine, 0, new Rng((ulong)(i + 1)))
                        : GenomeFactory.Random(ControllerKind.NeuralNet, 16, new Rng((ulong)(i + 1))),
                    new Vector3(0f, 0f, 5f * i));
            var heights = new float[QuadrupedTemplate.PartCount];
            bool slipped = false, still = false;

            for (int step = 0; step < 200; step++)
            {
                foreach (Creature creature in creatures)
                    creature.Drive(step * 0.02);
                Simulate(1);

                for (int i = 0; i < creatures.Length; i++)
                {
                    creatures[i].ReadHeights(heights);
                    double expected = 0;
                    for (int part = 0; part < QuadrupedTemplate.PartCount; part++)
                    {
                        ArticulationBody body = creatures[i].Parts[part];
                        Vector3 lowest = LowestCorner(body);
                        Assert.AreEqual(lowest.y, heights[part], 1e-5f, $"step {step}, creature {i}, part {part}");
                        if (lowest.y < QuadrupedTemplate.GroundedHeight)
                        {
                            Vector3 velocity = body.GetPointVelocity(lowest);
                            expected += new Vector2(velocity.x, velocity.z).magnitude;
                        }
                    }

                    double actual = creatures[i].SlipSpeed;
                    Assert.AreEqual(expected, actual, 1e-3, $"step {step}, creature {i}");
                    slipped |= actual > 0.1;
                    still |= actual == 0;
                }
            }

            Assert.IsTrue(slipped, "nothing slipped");
            Assert.IsTrue(still, "something slipped at every step");
        }

        [Test]
        public void Height_array_of_the_wrong_length_is_rejected()
        {
            Creature creature = Build(GenomeFactory.Reference());

            Assert.Throws<ArgumentException>(() => creature.ReadHeights(new float[QuadrupedTemplate.PartCount - 1]));
        }

        private static Vector3 LowestCorner(ArticulationBody body)
        {
            Vector3 half = body.GetComponent<BoxCollider>().size / 2f;
            var lowest = new Vector3(0f, float.MaxValue, 0f);
            for (int corner = 0; corner < 8; corner++)
            {
                Vector3 point = body.transform.TransformPoint(new Vector3(
                    (corner & 1) == 0 ? -half.x : half.x,
                    (corner & 2) == 0 ? -half.y : half.y,
                    (corner & 4) == 0 ? -half.z : half.z));
                if (point.y < lowest.y)
                    lowest = point;
            }

            return lowest;
        }

        private void AssertFeet(float expected)
        {
            for (int leg = 0; leg < QuadrupedTemplate.LegCount; leg++)
                Assert.AreEqual(expected, _sensors[8 + leg], $"leg {leg}");
        }

        private void AssertVector(Vector3 expected, int index, float tolerance)
        {
            for (int axis = 0; axis < 3; axis++)
                Assert.AreEqual(expected[axis], _sensors[index + axis], tolerance, $"sensor {index + axis}");
        }
    }
}
