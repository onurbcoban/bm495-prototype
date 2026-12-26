using System;
using System.Collections.Generic;
using Evo.Core;
using Evo.Core.Config;
using Evo.Core.Fitness;
using Evo.Core.Genomes;
using NUnit.Framework;
using UnityEngine;

namespace Evo.Sim.Tests
{
    // Expected values come from faz-08a1-denetim-sartnamesi.md, section 1, and from box corners computed here.
    public class AuditPhase8a1ContactTests : PhysicsTestBase
    {
        private const float Grounded = 0.005f;

        private static Vector3[] Corners(ArticulationBody part)
        {
            BoxCollider box = part.GetComponent<BoxCollider>();
            Assert.That(box, Is.Not.Null, "part without a box collider of its own");
            var corners = new Vector3[8];
            for (int i = 0; i < 8; i++)
                corners[i] = box.transform.TransformPoint(box.center + Vector3.Scale(box.size / 2,
                    new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1)));
            return corners;
        }

        private static float Lowest(Vector3[] corners)
        {
            float y = float.MaxValue;
            foreach (Vector3 corner in corners)
                y = Mathf.Min(y, corner.y);
            return y;
        }

        [Test]
        public void ReadHeights_OfTheNewReferenceCreature_AreIndexedByPartId()
        {
            // Lowest point 0.01; each leg part is 0.25 long and hangs straight below the torso.
            Creature creature = Build(GenomeFactory.Reference());
            var heights = new float[QuadrupedTemplate.PartCount];
            creature.ReadHeights(heights);
            Assert.That(heights[0], Is.EqualTo(0.51f).Within(1e-4f));
            for (int leg = 0; leg < 4; leg++)
            {
                Assert.That(heights[QuadrupedTemplate.UpperPart(leg)], Is.EqualTo(0.26f).Within(1e-4f));
                Assert.That(heights[QuadrupedTemplate.LowerPart(leg)], Is.EqualTo(0.01f).Within(1e-4f));
            }
            Assert.That(creature.SlipSpeed, Is.Zero, "nothing is below 0.005 yet");
        }

        [Test]
        public void HeightsAndSlipSpeed_MatchTheBoxCornersWhileMoving()
        {
            var heights = new float[QuadrupedTemplate.PartCount];
            var rng = new Rng(Seeds.Derive(8104, 0));
            int compared = 0, sliding = 0, several = 0;
            double worst = 0;
            for (int g = 0; g < 8; g++)
            {
                Genome genome = g == 0 ? GenomeFactory.Reference() : GenomeFactory.Random(ControllerKind.Sine, 0, rng);
                Creature creature = Build(genome, new Vector3(0, 0, g * 20));
                for (int step = 0; step < 300; step++)
                {
                    creature.Drive(step * 0.02);
                    Physics.Simulate(0.02f);
                    creature.ReadHeights(heights);
                    double low = 0, high = 0;
                    bool clear = true;
                    int grounded = 0;
                    for (int id = 0; id < creature.Parts.Count; id++)
                    {
                        Vector3[] corners = Corners(creature.Parts[id]);
                        float lowest = Lowest(corners);
                        Assert.That(heights[id], Is.EqualTo(lowest).Within(2e-4f), $"genome {g} step {step} part {id}");
                        clear &= Mathf.Abs(lowest - Grounded) > 1e-4f;
                        if (lowest >= Grounded)
                            continue;
                        grounded++;
                        // Corners within 0.1 mm of the lowest one tie: any of them may be the lowest point.
                        double slow = double.MaxValue, fast = 0;
                        foreach (Vector3 corner in corners)
                            if (corner.y - lowest < 1e-4f)
                            {
                                Vector3 v = creature.Parts[id].GetPointVelocity(corner);
                                double speed = Math.Sqrt(v.x * (double)v.x + v.z * (double)v.z);
                                slow = Math.Min(slow, speed);
                                fast = Math.Max(fast, speed);
                            }
                        low += slow;
                        high += fast;
                    }
                    if (!clear)
                        continue;
                    compared++;
                    if (low > 0.05) sliding++;
                    if (grounded > 1) several++;
                    double slip = creature.SlipSpeed;
                    worst = Math.Max(worst, Math.Max(low - slip, slip - high));
                    Assert.That(slip, Is.InRange(low - 0.01 - low * 0.01, high + 0.01 + high * 0.01),
                        $"genome {g} step {step}, {grounded} parts on the ground");
                }
            }
            TestContext.WriteLine($"compared {compared} sliding {sliding} several {several} worst {worst}");
            Assert.That(compared, Is.GreaterThan(1000));
            Assert.That(sliding, Is.GreaterThan(100));
            Assert.That(several, Is.GreaterThan(100));
        }

        [Test]
        public void ReadingTheNewMeasures_DoesNotChangeTheMotion()
        {
            Assert.That(Trace(true), Is.EqualTo(Trace(false)));
        }

        private List<Vector3> Trace(bool read)
        {
            Creature creature = CreatureBuilder.Build(GenomeFactory.Reference(), new SimSettings(), Vector3.zero);
            var heights = new float[QuadrupedTemplate.PartCount];
            var trace = new List<Vector3>();
            double slip = 0;
            for (int step = 0; step < 200; step++)
            {
                creature.Drive(step * 0.02);
                Physics.Simulate(0.02f);
                if (read)
                {
                    creature.ReadHeights(heights);
                    slip += creature.SlipSpeed;
                }
                trace.Add(creature.Position);
            }
            creature.Destroy();
            Assert.That(slip, read ? Is.GreaterThan(0) : Is.Zero);
            return trace;
        }

        // Recomputes the measures from the values read after each step.
        [TestCase(true)]
        [TestCase(false)]
        public void Evaluator_MeasuresMatchTheValuesReadAfterEachStep(bool earlyStop)
        {
            var settings = new FitnessSettings { EarlyStop = earlyStop };
            List<Genome> genomes = MoversAndOthers();
            int stopped = 0, steps = 0, torsoDown = 0, compared = 0;
            using (var evaluator = new Evaluator(new SimSettings(), settings))
                for (int g = 0; g < genomes.Count; g++)
                {
                    Genome genome = genomes[g];
                    var heights = new List<float[]>();
                    var slips = new List<double>();
                    Measurement m = evaluator.Evaluate(new[] { genome }, (creature, step) =>
                    {
                        var h = new float[QuadrupedTemplate.PartCount];
                        creature.ReadHeights(h);
                        heights.Add(h);
                        slips.Add(creature.SlipSpeed);
                    })[0];
                    if (m.Invalid)
                        continue;
                    compared++;
                    int n = heights.Count;
                    Assert.That(n, Is.EqualTo(m.Steps));
                    double torso = 0, slip = 0;
                    for (int i = 100; i < n; i++)       // the list starts at step 1, so index 100 is step 101
                    {
                        slip += slips[i] * 0.02;
                        if (heights[i][0] < Grounded)
                            torso += 0.02;
                    }
                    if (m.StoppedEarly)
                    {
                        slip *= 650.0 / (n - 100);
                        if (heights[n - 1][0] < Grounded)
                            torso += (750 - n) * 0.02;
                        stopped++;
                    }
                    Assert.That(m.TorsoSeconds, Is.EqualTo(torso).Within(1e-6), "genome " + g);
                    Assert.That(m.Slip, Is.EqualTo(slip).Within(1e-6 + slip * 1e-6), "genome " + g);
                    int[] feet = CountSteps(heights);
                    Assert.That(m.FootSteps, Is.EqualTo(feet), "genome " + g);
                    foreach (int count in feet)
                        steps += count;
                    if (torso > 0)
                        torsoDown++;
                }
            TestContext.WriteLine($"compared {compared} stopped {stopped} steps {steps} torso {torsoDown}");
            Assert.That(compared, Is.GreaterThan(7));
            Assert.That(steps, Is.GreaterThan(0));
            Assert.That(torsoDown, Is.GreaterThan(0));
            Assert.That(stopped > 0, Is.EqualTo(earlyStop));
        }

        // Random creatures rarely step, so the sample is the 16 of 200 that travel farthest and 6 arbitrary ones.
        private static List<Genome> MoversAndOthers()
        {
            var rng = new Rng(Seeds.Derive(8105, 0));
            var pool = new List<Genome>();
            for (int i = 0; i < 200; i++)
                pool.Add(GenomeFactory.Random(ControllerKind.Sine, 0, rng));
            Measurement[] measured;
            using (var evaluator = new Evaluator(new SimSettings(), new FitnessSettings { EarlyStop = false }))
                measured = evaluator.Evaluate(pool);
            var order = new List<int>();
            for (int i = 0; i < pool.Count; i++)
                order.Add(i);
            order.Sort((a, b) => measured[b].Dx.CompareTo(measured[a].Dx));
            var genomes = new List<Genome> { GenomeFactory.Reference() };
            for (int i = 0; i < 16; i++)
                genomes.Add(pool[order[i]]);
            for (int i = 0; i < 6; i++)
                genomes.Add(pool[i]);
            return genomes;
        }

        private static int[] CountSteps(List<float[]> heights)
        {
            var result = new int[4];
            for (int leg = 0; leg < 4; leg++)
            {
                bool Down(int i, int foot) => heights[i][QuadrupedTemplate.LowerPart(foot)] < Grounded;
                for (int start = 100; start < heights.Count; start++)
                {
                    if (!Down(start - 1, leg) || Down(start, leg))
                        continue;
                    int end = start;
                    bool high = false, supported = true;
                    for (; end < heights.Count && !Down(end, leg); end++)
                    {
                        high |= heights[end][QuadrupedTemplate.LowerPart(leg)] >= 0.01f;
                        supported &= Down(end, (leg + 1) % 4) || Down(end, (leg + 2) % 4) || Down(end, (leg + 3) % 4);
                    }
                    if (end < heights.Count && high && supported)
                        result[leg]++;
                }
            }
            return result;
        }
    }
}
