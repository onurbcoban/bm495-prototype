using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using Evo.Core;
using Evo.Core.Genomes;
using NUnit.Framework;
using UnityEngine;

namespace Evo.Sim.Tests
{
    public class StabilityTests : PhysicsTestBase
    {
        private const int Steps = 750;
        private const int WarmUpSteps = 100;

        [Test]
        public void Reference_creature_is_never_unstable()
        {
            Creature creature = Build(GenomeFactory.Reference());
            double largestTilt = 0;
            int airborneSteps = 0;

            for (int step = 0; step < Steps; step++)
            {
                Step(creature, step);

                if (creature.Unstable)
                    Assert.Fail($"unstable at step {step}");
                largestTilt = Math.Max(largestTilt, creature.Tilt);
                if (step >= WarmUpSteps && creature.Airborne)
                    airborneSteps++;
            }

            Vector3 end = creature.Position;
            Print($"final position ({end.x:R}, {end.y:R}, {end.z:R})");
            Print($"largest tilt {largestTilt * Mathf.Rad2Deg} deg");
            Print($"airborne steps after step {WarmUpSteps}: {airborneSteps}");
        }

        [Test]
        public void Reference_creature_repeats_the_same_trajectory()
        {
            Vector3[] first = Trajectory();
            Vector3[] second = Trajectory();

            for (int step = 0; step < Steps; step++)
            {
                Vector3 a = first[step];
                Vector3 b = second[step];
                // Vector3's == has a tolerance, so compare the components.
                if (!(a.x == b.x && a.y == b.y && a.z == b.z))
                    Assert.Fail(FormattableString.Invariant(
                        $"first difference at step {step}: ({b.x - a.x:R}, {b.y - a.y:R}, {b.z - a.z:R})"));
            }
        }

        [Test]
        public void At_least_95_of_100_random_creatures_stay_stable()
        {
            var rng = new Rng(1);
            var creatures = new Creature[100];
            for (int i = 0; i < creatures.Length; i++)
                creatures[i] = Build(GenomeFactory.Random(ControllerKind.Sine, 0, rng), new Vector3(0f, 0f, i * 20f));
            var firstUnstable = new SortedDictionary<int, int>();

            Stopwatch watch = Stopwatch.StartNew();
            for (int step = 0; step < Steps; step++)
            {
                foreach (Creature creature in creatures)
                    creature.Drive(step * 0.02);
                Simulate(1);
                for (int i = 0; i < creatures.Length; i++)
                    if (creatures[i].Unstable && !firstUnstable.ContainsKey(i))
                        firstUnstable.Add(i, step);
            }
            watch.Stop();

            Print($"unstable creatures: {firstUnstable.Count}");
            foreach (KeyValuePair<int, int> pair in firstUnstable)
                Print($"creature {pair.Key} first unstable at step {pair.Value}");
            Print($"loop wall time {watch.Elapsed.TotalSeconds} s");

            Assert.GreaterOrEqual(creatures.Length - firstUnstable.Count, 95);
        }

        private Vector3[] Trajectory()
        {
            Creature creature = Build(GenomeFactory.Reference());
            var positions = new Vector3[Steps];
            for (int step = 0; step < Steps; step++)
            {
                Step(creature, step);
                positions[step] = creature.Position;
            }

            creature.Destroy();
            return positions;
        }

        private static void Step(Creature creature, int step)
        {
            creature.Drive(step * 0.02);
            Simulate(1);
        }

        private static void Print(FormattableString line) =>
            TestContext.WriteLine(line.ToString(CultureInfo.InvariantCulture));
    }
}
