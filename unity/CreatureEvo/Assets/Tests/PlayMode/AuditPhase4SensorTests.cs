using System;
using Evo.Core.Config;
using Evo.Core.Genomes;
using NUnit.Framework;
using UnityEngine;

namespace Evo.Sim.Tests
{
    public sealed class AuditPhase4SensorTests : AuditPhase4SceneTests
    {
        [Test]
        public void WrongLength_IsRejected([Values(0, 17, 19, 20)] int length)
        {
            Creature creature = Build(GenomeFactory.Reference(), Vector3.zero);
            Assert.That(() => creature.ReadSensors(new float[length]), Throws.InstanceOf<ArgumentException>());
        }

        [Test]
        public void ReferenceAtBuild_IsHandComputed()
        {
            Creature creature = Build(GenomeFactory.Reference(), Vector3.zero);
            float[] expected = { 0, 0, 0, 0, 0, 0, 0, 0, 1, 1, 1, 1, 0, 1, 0, 1, 0, 0 };

            Assert.That(Sensors(creature), Is.EqualTo(expected).Within(1e-5f));
            Assert.That(creature.Airborne, Is.False);
            Assert.That(creature.Unstable, Is.False);
            Assert.That(creature.Tilt, Is.EqualTo(0.0).Within(1e-3));
        }

        [TestCase(0.005f, true)]   // lowest point 0.015
        [TestCase(0.015f, false)]  // lowest point 0.025
        [TestCase(1f, false)]
        public void Contact_UsesTwoCentimetresAboveWorldZero(float height, bool contact)
        {
            Creature creature = Build(GenomeFactory.Reference(), new Vector3(0f, height, 0f));
            float[] sensors = Sensors(creature);
            for (int leg = 0; leg < 4; leg++)
            {
                Assert.That(sensors[8 + leg], Is.EqualTo(contact ? 1f : 0f), "leg " + leg);
            }
            Assert.That(creature.Airborne, Is.EqualTo(!contact));
        }

        [Test]
        public void Contact_IsInLegOrder([Values(0, 1, 2, 3)] int shortLeg)
        {
            Genome genome = GenomeFactory.Reference();
            genome.Parts[2 * shortLeg + 2].SizeY = 0.2f;
            Creature creature = Build(genome, Vector3.zero);
            float[] sensors = Sensors(creature);

            for (int leg = 0; leg < 4; leg++)
            {
                Assert.That(sensors[8 + leg], Is.EqualTo(leg == shortLeg ? 0f : 1f), "leg " + leg);
            }
            Assert.That(creature.Airborne, Is.False);
        }

        [Test]
        public void UpsideDown_TorsoContactIsNotAirborne()
        {
            Creature creature = Build(StillGenome(), new Vector3(0f, 3f, 0f));
            Weightless(creature);
            Physics.Simulate(Step);
            // Half the torso height is 0.075, so its lowest face is at 0.01; the legs point up.
            creature.Parts[0].TeleportRoot(new Vector3(0f, 0.085f, 0f), Quaternion.AngleAxis(180f, Vector3.right));
            Physics.Simulate(Step);

            float[] sensors = Sensors(creature);
            for (int leg = 0; leg < 4; leg++)
            {
                Assert.That(sensors[8 + leg], Is.EqualTo(0f), "foot " + leg);
            }
            Assert.That(creature.Airborne, Is.False);
            Assert.That(creature.Tilt, Is.EqualTo(Math.PI).Within(5e-3));
            AssertVector(Vector3.down, new Vector3(sensors[12], sensors[13], sensors[14]), 5e-3f, "up");
            AssertVector(Vector3.right, new Vector3(sensors[15], sensors[16], sensors[17]), 5e-3f, "forward");
        }

        // Unity: +90 degrees about z takes +x to +y and +y to -x; about y takes +x to -z; about x takes +y to +z.
        [TestCase(0f, 0f, 1f, 90f, Math.PI / 2, -1f, 0f, 0f, 0f, 1f, 0f)]
        [TestCase(0f, 1f, 0f, 90f, 0.0, 0f, 1f, 0f, 0f, 0f, -1f)]
        [TestCase(1f, 0f, 0f, 90f, Math.PI / 2, 0f, 0f, 1f, 1f, 0f, 0f)]
        [TestCase(0f, 0f, 1f, 60f, Math.PI / 3, -0.8660254f, 0.5f, 0f, 0.5f, 0.8660254f, 0f)]
        public void Orientation_IsTorsoUpAndLocalX(
            float ax, float ay, float az, float degrees, double tilt, float ux, float uy, float uz, float fx, float fy, float fz)
        {
            Creature creature = Build(StillGenome(), new Vector3(0f, 5f, 0f));
            Weightless(creature);
            Physics.Simulate(Step);
            var place = new Vector3(4f, 6f, -2f);
            creature.Parts[0].TeleportRoot(place, Quaternion.AngleAxis(degrees, new Vector3(ax, ay, az)));
            Physics.Simulate(Step);

            float[] sensors = Sensors(creature);
            Assert.That(creature.Tilt, Is.EqualTo(tilt).Within(2e-3));
            AssertVector(new Vector3(ux, uy, uz), new Vector3(sensors[12], sensors[13], sensors[14]), 2e-3f, "up");
            AssertVector(new Vector3(fx, fy, fz), new Vector3(sensors[15], sensors[16], sensors[17]), 2e-3f, "forward");
            AssertVector(place, creature.Position, 2e-3f, "Position");
        }

        [Test]
        public void JointSensors_AreAngleOverLimit_InJointOrder()
        {
            Genome genome = StillGenome();
            for (int joint = 0; joint < 8; joint++)
            {
                genome.Parts[joint + 1].JointLimit = 0.4f + 0.1f * joint;
                genome.Parts[joint + 1].Offset = -0.8f + 0.2f * joint;
            }
            Creature creature = Build(genome, new Vector3(0f, 5f, 0f));
            Weightless(creature);
            creature.Parts[0].immovable = true;
            for (int step = 0; step < 250; step++)
            {
                creature.Drive(step * 0.02);
                Physics.Simulate(Step);
            }

            float[] sensors = Sensors(creature);
            for (int joint = 0; joint < 8; joint++)
            {
                Assert.That(sensors[joint], Is.EqualTo(-0.8f + 0.2f * joint).Within(0.02f), "joint " + joint);
            }
        }

        [Test]
        public void Unstable_ComparesSpeedWithMaxSpeed()
        {
            SimSettings settings = Settings();
            settings.MaxSpeed = 1;
            Creature creature = Build(StillGenome(), new Vector3(0f, 10f, 0f), settings);

            // Free fall gains 0.1962 m/s per step: 0.981 after five steps, 1.177 after six.
            for (int step = 0; step < 5; step++)
            {
                Physics.Simulate(Step);
            }
            Assert.That(creature.Unstable, Is.False);
            Physics.Simulate(Step);
            Assert.That(creature.Unstable, Is.True);
        }

        [Test]
        public void Unstable_SeesALegWhileTheTorsoIsStill([Values(1, 2, 3, 4, 5, 6, 7, 8)] int movingPart)
        {
            SimSettings settings = Settings();
            settings.MaxSpeed = 0.2;
            Genome genome = StillGenome();
            genome.Parts[movingPart].Offset = 1f;
            Creature creature = Build(genome, new Vector3(0f, 5f, 0f), settings);
            Weightless(creature);
            creature.Parts[0].immovable = true;

            bool seen = false;
            for (int step = 0; step < 50; step++)
            {
                creature.Drive(0.0);
                Physics.Simulate(Step);
                seen |= creature.Unstable;
            }
            Assert.That(seen, Is.True);
        }

        [TestCase(45f, false)]
        [TestCase(60f, true)]
        public void Unstable_AtTheDefaultLimit(float speed, bool unstable)
        {
            Creature creature = Build(StillGenome(), new Vector3(0f, 10f, 0f));
            Physics.Simulate(Step);
            creature.Parts[0].linearVelocity = new Vector3(speed, 0f, 0f);
            Physics.Simulate(Step);

            Assert.That(creature.Unstable, Is.EqualTo(unstable));
        }

        [Test]
        public void Unstable_SeesANonFinitePosition_WithoutHelpFromTheSpeedLimit()
        {
            SimSettings settings = Settings();
            settings.MaxSpeed = double.PositiveInfinity;
            Creature creature = Build(StillGenome(), new Vector3(0f, 5f, 0f), settings);
            Physics.Simulate(Step);
            Assert.That(creature.Unstable, Is.False);

            creature.Parts[2].AddForce(new Vector3(1e30f, 0f, 0f));
            Physics.Simulate(Step);

            Assert.That(float.IsFinite(creature.Position.x), Is.False, "the force must break the position");
            Assert.That(creature.Unstable, Is.True);
            Physics.Simulate(Step);
            Assert.That(creature.Unstable, Is.True);
        }
    }
}
