using System.Collections;
using Evo.Core.Config;
using Evo.Core.Genomes;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Evo.Sim.Tests
{
    public sealed class AuditPhase4BuildTests : AuditPhase4SceneTests
    {
        private const int CreatureMask = 1 << 8;

        [Test]
        public void Tree_EqualsGenomeTree([Values(1ul, 2ul, 3ul)] ulong seed)
        {
            Genome genome = RandomGenome(ControllerKind.Sine, seed);
            Creature creature = Build(genome, Vector3.zero);
            GameObject root = creature.Parts[0].gameObject;

            Assert.That(creature.Parts.Count, Is.EqualTo(9));
            Assert.That(creature.Parts[0].isRoot, Is.True);
            Assert.That(root.GetComponentsInChildren<Transform>(true).Length, Is.EqualTo(9));
            Assert.That(root.GetComponentsInChildren<ArticulationBody>(true).Length, Is.EqualTo(9));
            Assert.That(root.GetComponentsInChildren<Collider>(true).Length, Is.EqualTo(9));
            for (int i = 0; i < 9; i++)
            {
                PartGene gene = genome.Parts[i];
                ArticulationBody part = creature.Parts[i];
                if (i > 0)
                {
                    Assert.That(part.transform.parent, Is.SameAs(creature.Parts[gene.Parent].transform), "parent of " + i);
                }
                AssertVector(new Vector3(gene.SizeX, gene.SizeY, gene.SizeZ), part.GetComponent<BoxCollider>().size, 0f, "size " + i);
                AssertVector(Vector3.one, part.transform.lossyScale, 0f, "scale " + i);
            }
        }

        [Test]
        public void Pose_FollowsSpecification([Values(4ul, 5ul, 6ul, 7ul)] ulong seed)
        {
            Genome genome = RandomGenome(ControllerKind.Sine, seed);
            var origin = new Vector3(3f, 0.5f, -7f);
            Creature creature = Build(genome, origin);
            Physics.SyncTransforms();

            float longestLeg = 0f;
            for (int leg = 0; leg < 4; leg++)
            {
                longestLeg = Mathf.Max(longestLeg, genome.Parts[2 * leg + 1].SizeY + genome.Parts[2 * leg + 2].SizeY);
            }
            var expected = new Vector3[9];
            expected[0] = origin + Vector3.up * (0.01f + longestLeg + genome.Parts[0].SizeY / 2f);
            float lowest = float.MaxValue;
            for (int i = 0; i < 9; i++)
            {
                PartGene gene = genome.Parts[i];
                if (i > 0)
                {
                    PartGene parent = genome.Parts[gene.Parent];
                    expected[i] = expected[gene.Parent] + new Vector3(
                        gene.AnchorU * parent.SizeX, -(parent.SizeY + gene.SizeY) / 2f, gene.AnchorV * parent.SizeZ);
                    Assert.That(creature.JointAngle(i - 1), Is.EqualTo(0f).Within(1e-6f), "angle " + (i - 1));
                }
                AssertVector(expected[i], Centre(creature.Parts[i]), 1e-4f, "centre " + i);
                Assert.That(Quaternion.Angle(Quaternion.identity, creature.Parts[i].transform.rotation), Is.EqualTo(0f).Within(0.01f));
                lowest = Mathf.Min(lowest, creature.Parts[i].GetComponent<BoxCollider>().bounds.min.y);
            }
            Assert.That(lowest, Is.EqualTo(0.51f).Within(1e-4f));
            AssertVector(expected[0], creature.Position, 1e-4f, "Position");
        }

        [Test]
        public void Reference_TorsoCentreIsAt0585()
        {
            Creature creature = Build(GenomeFactory.Reference(), Vector3.zero);

            AssertVector(new Vector3(0f, 0.585f, 0f), creature.Position, 1e-5f, "Position");
            AssertVector(new Vector3(0.16f, 0.385f, 0.12f),
                new Vector3(Mathf.Abs(Centre(creature.Parts[1]).x), Centre(creature.Parts[1]).y, Mathf.Abs(Centre(creature.Parts[1]).z)),
                1e-5f, "first upper leg");
        }

        [Test]
        public void Joint_IsRevoluteAboutWorldZ_AtTopFaceMiddle()
        {
            Genome genome = RandomGenome(ControllerKind.Sine, 8);
            Creature creature = Build(genome, new Vector3(1f, 0f, 2f));

            for (int i = 1; i < 9; i++)
            {
                ArticulationBody part = creature.Parts[i];
                Transform parent = creature.Parts[genome.Parts[i].Parent].transform;
                Vector3 topMiddle = Centre(part) + Vector3.up * genome.Parts[i].SizeY / 2f;
                Vector3 axis = part.transform.rotation * part.anchorRotation * Vector3.right;
                Vector3 parentAxis = parent.rotation * part.parentAnchorRotation * Vector3.right;

                Assert.That(part.jointType, Is.EqualTo(ArticulationJointType.RevoluteJoint));
                Assert.That(Mathf.Abs(axis.z), Is.EqualTo(1f).Within(1e-5f), "axis " + i);
                Assert.That(Vector3.Dot(axis, parentAxis), Is.EqualTo(1f).Within(1e-5f), "parent axis " + i);
                AssertVector(topMiddle, part.transform.TransformPoint(part.anchorPosition), 1e-4f, "anchor " + i);
                AssertVector(topMiddle, parent.TransformPoint(part.parentAnchorPosition), 1e-4f, "parent anchor " + i);
            }
        }

        [Test]
        public void DriveAndMass_ComeFromSettingsAndVolume()
        {
            Genome genome = RandomGenome(ControllerKind.Sine, 9);
            SimSettings settings = Settings();
            settings.Stiffness = 321;
            settings.Damping = 12;
            settings.ForceLimit = 45;
            Creature creature = Build(genome, Vector3.zero, settings);

            for (int i = 0; i < 9; i++)
            {
                PartGene gene = genome.Parts[i];
                ArticulationBody part = creature.Parts[i];
                float mass = gene.SizeX * gene.SizeY * gene.SizeZ * 1000f;
                Assert.That(part.mass, Is.EqualTo(mass).Within(mass * 1e-4f), "mass " + i);
                if (i == 0)
                {
                    continue;
                }
                ArticulationDrive drive = part.xDrive;
                float limit = gene.JointLimit * 180f / Mathf.PI;
                Assert.That(drive.stiffness, Is.EqualTo(321f));
                Assert.That(drive.damping, Is.EqualTo(12f));
                Assert.That(drive.forceLimit, Is.EqualTo(45f));
                Assert.That(part.twistLock, Is.EqualTo(ArticulationDofLock.LimitedMotion));
                Assert.That(drive.lowerLimit, Is.EqualTo(-limit).Within(1e-2f));
                Assert.That(drive.upperLimit, Is.EqualTo(limit).Within(1e-2f));
            }
        }

        [Test]
        public void ReferenceMasses_AreHandComputed()
        {
            Creature creature = Build(GenomeFactory.Reference(), Vector3.zero);

            Assert.That(creature.Parts[0].mass, Is.EqualTo(18f).Within(1e-3f));
            Assert.That(creature.Parts[1].mass, Is.EqualTo(1.6f).Within(1e-4f));
            Assert.That(creature.Parts[2].mass, Is.EqualTo(0.9f).Within(1e-4f));
        }

        [Test]
        public void JointLimit_StopsAnExternalTorque([Values(-1f, 1f)] float sign)
        {
            SimSettings settings = Settings();
            settings.Stiffness = 0;
            settings.Damping = 0;
            Genome genome = StillGenome();
            for (int i = 1; i < 9; i++)
            {
                genome.Parts[i].JointLimit = 0.3f + 0.1f * i;
            }
            Creature creature = Build(genome, new Vector3(0f, 5f, 0f), settings);
            Weightless(creature);
            creature.Parts[0].immovable = true;

            for (int step = 0; step < 250; step++)
            {
                for (int leg = 0; leg < 4; leg++)
                {
                    creature.Parts[2 * leg + 2].AddTorque(new Vector3(0f, 0f, 2f * sign));
                }
                Physics.Simulate(Step);
            }

            for (int joint = 0; joint < 8; joint++)
            {
                Assert.That(creature.JointAngle(joint), Is.EqualTo(sign * (0.4f + 0.1f * joint)).Within(0.05f), "joint " + joint);
            }
        }

        [Test]
        public void Layers_ExcludeOnlyTheCreatureLayer()
        {
            Creature creature = Build(GenomeFactory.Reference(), Vector3.zero);

            foreach (ArticulationBody part in creature.Parts)
            {
                Assert.That(part.gameObject.layer, Is.EqualTo(8));
                Assert.That(part.excludeLayers.value & CreatureMask, Is.EqualTo(CreatureMask));
                Assert.That(part.excludeLayers.value & 1, Is.EqualTo(0), "the ground layer must stay included");
            }
        }

        [Test]
        public void OverlappingPartsAndCreatures_DoNotPushEachOther()
        {
            Genome genome = StillGenome();
            for (int leg = 0; leg < 4; leg++)
            {
                genome.Parts[2 * leg + 1].AnchorU = 0f;
                genome.Parts[2 * leg + 1].AnchorV = 0f;
            }
            Creature first = Build(genome, new Vector3(0f, 20f, 0f));
            Creature second = Build(genome, new Vector3(0.05f, 20f, 0f));

            for (int step = 0; step < 50; step++)
            {
                Physics.Simulate(Step);
            }

            foreach (Creature creature in new[] { first, second })
            {
                float x = creature == first ? 0f : 0.05f;
                Assert.That(creature.Position.x, Is.EqualTo(x).Within(1e-4f));
                Assert.That(creature.Position.z, Is.EqualTo(0f).Within(1e-4f));
                Assert.That(creature.Position.y, Is.LessThan(17f), "it must be falling");
                Assert.That(creature.Tilt, Is.EqualTo(0.0).Within(1e-3));
                for (int joint = 0; joint < 8; joint++)
                {
                    Assert.That(creature.JointAngle(joint), Is.EqualTo(0f).Within(1e-3f), "joint " + joint);
                }
            }
            Assert.That(first.Position.y, Is.EqualTo(second.Position.y).Within(1e-4f));
        }

        [Test]
        public void Ground_CarriesTheCreature()
        {
            Creature creature = Build(StillGenome(), Vector3.zero);
            for (int step = 0; step < 100; step++)
            {
                creature.Drive(step * 0.02);
                Physics.Simulate(Step);
            }

            Assert.That(creature.Position.y, Is.EqualTo(0.575f).Within(0.02f));
            Assert.That(creature.Tilt, Is.LessThan(0.05));
        }

        [Test]
        public void Destroy_RemovesFromPhysicsImmediately()
        {
            var half = new Vector3(2f, 2f, 2f);
            Creature kept = Build(GenomeFactory.Reference(), new Vector3(50f, 0f, 0f));
            Creature creature = Build(GenomeFactory.Reference(), Vector3.zero);
            Physics.SyncTransforms();
            Assert.That(Physics.OverlapBox(Vector3.zero, half, Quaternion.identity, CreatureMask).Length, Is.EqualTo(9));

            creature.Destroy();

            Assert.That(Physics.OverlapBox(Vector3.zero, half, Quaternion.identity, CreatureMask).Length, Is.EqualTo(0));
            Physics.Simulate(Step);
            Assert.That(Physics.OverlapBox(Vector3.zero, half, Quaternion.identity, CreatureMask).Length, Is.EqualTo(0));
            Assert.That(Physics.OverlapBox(new Vector3(50f, 0f, 0f), half, Quaternion.identity, CreatureMask).Length, Is.EqualTo(9));
            Assert.That(kept.Unstable, Is.False);
        }

        [UnityTest]
        public IEnumerator Destroy_LeavesNoObjectInTheNextFrame()
        {
            Creature creature = Build(GenomeFactory.Reference(), Vector3.zero);
            GameObject root = creature.Parts[0].gameObject;
            GameObject foot = creature.Parts[8].gameObject;

            creature.Destroy();
            yield return null;

            Assert.That(root == null, Is.True);
            Assert.That(foot == null, Is.True);
        }

        [Test]
        public void BuildAndDrive_DoNotChangeTheGenome()
        {
            Genome genome = RandomGenome(ControllerKind.Sine, 10);
            float[] body = genome.GetBodyGenes();
            float[] controller = genome.GetControllerGenes();
            Creature creature = Build(genome, Vector3.zero);
            for (int step = 0; step < 20; step++)
            {
                creature.Drive(step * 0.02);
                Physics.Simulate(Step);
            }

            Assert.That(genome.GetBodyGenes(), Is.EqualTo(body));
            Assert.That(genome.GetControllerGenes(), Is.EqualTo(controller));
        }
    }
}
