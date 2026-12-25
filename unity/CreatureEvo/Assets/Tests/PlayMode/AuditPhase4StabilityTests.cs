using System;
using System.Collections.Generic;
using Evo.Core;
using Evo.Core.Genomes;
using NUnit.Framework;
using UnityEngine;

namespace Evo.Sim.Tests
{
    public sealed class AuditPhase4StabilityTests : AuditPhase4SceneTests
    {
        private const int Steps = 750;

        [Test]
        public void Reference_IsStableFor750Steps()
        {
            Assert.That(StaysStable(GenomeFactory.Reference()), Is.True);
        }

        [Test]
        public void RandomSineCreatures_AtLeast95Of100AreStable()
        {
            var rng = new Rng(777001);
            int stable = 0;
            for (int i = 0; i < 100; i++)
            {
                stable += StaysStable(GenomeFactory.Random(ControllerKind.Sine, 0, rng)) ? 1 : 0;
            }
            TestContext.WriteLine("stable: " + stable);
            Assert.That(stable, Is.GreaterThanOrEqualTo(95));
        }

        // Checks the rule itself next to the property, so a property that never reports cannot pass.
        private bool StaysStable(Genome genome)
        {
            Creature creature = Build(genome, Vector3.zero);
            bool stable = true;
            for (int step = 0; step < Steps; step++)
            {
                creature.Drive(step * 0.02);
                Physics.Simulate(Step);
                bool broken = false;
                foreach (ArticulationBody part in creature.Parts)
                {
                    Vector3 p = part.transform.position;
                    float speed = part.linearVelocity.magnitude;
                    broken |= !float.IsFinite(p.x) || !float.IsFinite(p.y) || !float.IsFinite(p.z) || !(speed <= 50f);
                }
                Assert.That(creature.Unstable, Is.EqualTo(broken), "Unstable at step " + step);
                stable &= !broken;
            }
            creature.Destroy();
            return stable;
        }

        [TestCase(ControllerKind.Sine, 0ul, 0f)]
        [TestCase(ControllerKind.Sine, 51ul, 0f)]
        [TestCase(ControllerKind.Sine, 52ul, 140f)]
        [TestCase(ControllerKind.NeuralNet, 53ul, 0f)]
        [TestCase(ControllerKind.NeuralNet, 54ul, -60f)]
        public void SameCreatureAtSamePlace_RepeatsBitForBit(ControllerKind kind, ulong seed, float z)
        {
            var origin = new Vector3(0f, 0f, z);
            int[] first = Trajectory(seed == 0 ? GenomeFactory.Reference() : RandomGenome(kind, seed), origin);
            Trajectory(RandomGenome(ControllerKind.Sine, 99), origin);
            int[] second = Trajectory(seed == 0 ? GenomeFactory.Reference() : RandomGenome(kind, seed), origin);

            Assert.That(first.Length, Is.EqualTo(second.Length));
            for (int i = 0; i < first.Length; i++)
            {
                if (first[i] != second[i])
                {
                    Assert.Fail("first difference at step " + i / (9 * 7) + ", part " + i / 7 % 9 + ", value " + i % 7);
                }
            }
        }

        private int[] Trajectory(Genome genome, Vector3 origin)
        {
            Creature creature = Build(genome, origin);
            var bits = new List<int>();
            for (int step = 0; step < Steps; step++)
            {
                creature.Drive(step * 0.02);
                Physics.Simulate(Step);
                foreach (ArticulationBody part in creature.Parts)
                {
                    Vector3 p = part.transform.position;
                    Quaternion q = part.transform.rotation;
                    foreach (float value in new[] { p.x, p.y, p.z, q.x, q.y, q.z, q.w })
                    {
                        bits.Add(BitConverter.SingleToInt32Bits(value));
                    }
                }
            }
            creature.Destroy();
            return bits.ToArray();
        }
    }
}
