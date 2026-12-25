using System.Collections.Generic;
using System.Linq;
using Evo.Core;
using Evo.Core.Config;
using Evo.Core.Fitness;
using Evo.Core.Genomes;
using NUnit.Framework;

namespace Evo.Sim.Tests
{
    public class AuditPhase7CallbackTests
    {
        private readonly struct Call
        {
            public readonly Creature Creature;
            public readonly int Step;

            public Call(Creature creature, int step)
            {
                Creature = creature;
                Step = step;
            }
        }

        private static Genome Still()
        {
            Genome genome = GenomeFactory.Reference();
            foreach (PartGene part in genome.Parts)
            {
                part.Amplitude = 0f;
                part.Offset = 0f;
            }
            return genome;
        }

        private static Genome Wild()
        {
            Genome genome = GenomeFactory.Reference();
            genome.Controller.Frequency = 3f;
            foreach (PartGene part in genome.Parts.Skip(1))
            {
                part.Amplitude = 1f;
                part.JointLimit = 1.57f;
            }
            return genome;
        }

        private static List<Genome> Randoms(int count) =>
            Enumerable.Range(1, count)
                .Select(i => GenomeFactory.Random(ControllerKind.Sine, 0, new Rng((ulong)i))).ToList();

        private static Measurement[] Record(
            SimSettings sim, FitnessSettings fitness, List<Genome> genomes, List<Call> calls)
        {
            using (var evaluator = new Evaluator(sim, fitness))
                return evaluator.Evaluate(genomes, (creature, step) => calls.Add(new Call(creature, step)));
        }

        [Test]
        public void OneCreatureIsReportedAfterEveryStepIncludingTheLast()
        {
            var calls = new List<Call>();
            bool alive = true;
            bool moved = false;
            Measurement[] result;
            using (var evaluator = new Evaluator(new SimSettings(),
                new FitnessSettings { Duration = 1, Warmup = 0.2, EarlyStop = false }))
            {
                float startHeight = float.NaN;
                result = evaluator.Evaluate(new[] { GenomeFactory.Reference() }, (creature, step) =>
                {
                    calls.Add(new Call(creature, step));
                    alive &= creature.Parts.Count == 9 && creature.Parts.All(part => part != null);
                    if (float.IsNaN(startHeight))
                        startHeight = creature.Position.y;
                    moved |= creature.Position.y != startHeight;
                });
            }

            // 1 s / 0.02 s = 50 steps.
            CollectionAssert.AreEqual(Enumerable.Range(1, 50), calls.Select(c => c.Step));
            Assert.AreEqual(1, calls.Select(c => c.Creature).Distinct().Count());
            Assert.IsTrue(alive, "the creature was destroyed before the callback");
            Assert.IsTrue(moved, "the callback always saw the same pose");
            Assert.AreEqual(50, result[0].Steps);
        }

        [TestCase(Placement.Lanes)]
        [TestCase(Placement.Scenes)]
        public void EveryGroupCountsItsOwnSteps(Placement placement)
        {
            var calls = new List<Call>();

            Record(new SimSettings { GroupSize = 2, Placement = placement },
                new FitnessSettings { Duration = 0.4, Warmup = 0.1, EarlyStop = false }, Randoms(5), calls);

            // 5 genomes in groups of 2, 2 and 1; 20 steps each.
            var perCreature = calls.GroupBy(c => c.Creature).ToList();
            Assert.AreEqual(5, perCreature.Count);
            foreach (var group in perCreature)
                CollectionAssert.AreEqual(Enumerable.Range(1, 20), group.Select(c => c.Step));
            Assert.AreEqual(100, calls.Count);

            // The two creatures of the first group are both reported for step n before step n + 1.
            CollectionAssert.AreEqual(
                Enumerable.Range(1, 20).SelectMany(n => new[] { n, n }), calls.Take(40).Select(c => c.Step));
        }

        [Test]
        public void ACreatureStoppedEarlyIsNotReportedAgain()
        {
            var calls = new List<Call>();

            Measurement[] result = Record(new SimSettings(),
                new FitnessSettings
                {
                    Duration = 2, Warmup = 0.2, EarlyStop = true, EarlyStopTime = 1, EarlyStopDistance = 0.1
                },
                new List<Genome> { Still(), Still() }, calls);

            Assert.IsTrue(result[0].StoppedEarly);
            Assert.Less(result[0].Steps, 100);
            foreach (var group in calls.GroupBy(c => c.Creature))
                CollectionAssert.AreEqual(Enumerable.Range(1, result[0].Steps), group.Select(c => c.Step));
        }

        [Test]
        public void OnlyTheRunningCreaturesAreReportedWhenOneStopsEarly()
        {
            // One of the random genomes moves far enough, the still one does not.
            var genomes = Randoms(12);
            genomes.Insert(0, Still());
            var calls = new List<Call>();

            Measurement[] result = Record(new SimSettings(),
                new FitnessSettings
                {
                    Duration = 2, Warmup = 0.2, EarlyStop = true, EarlyStopTime = 1, EarlyStopDistance = 0.1
                },
                genomes, calls);

            Assert.IsTrue(result.Any(m => m.StoppedEarly) && result.Any(m => !m.StoppedEarly && !m.Invalid),
                "the setup needs both kinds of creature");
            Assert.AreEqual(result.Where(m => !m.Invalid).Sum(m => m.Steps), calls.Count);
            CollectionAssert.AreEquivalent(result.Where(m => !m.Invalid).Select(m => m.Steps),
                calls.GroupBy(c => c.Creature).Select(g => g.Max(c => c.Step)));
        }

        [Test]
        public void ACreatureUnstableInTheFirstStepIsNeverReported()
        {
            var calls = new List<Call>();

            // One step of free fall already gives 0.196 m/s.
            Measurement[] result = Record(new SimSettings { MaxSpeed = 0.001 },
                new FitnessSettings { Duration = 1, Warmup = 0.2, EarlyStop = false },
                new List<Genome> { GenomeFactory.Reference() }, calls);

            Assert.IsTrue(result[0].Invalid);
            Assert.AreEqual(0, calls.Count);
        }

        [Test]
        public void ACreatureIsNotReportedInTheStepThatFindsItUnstable()
        {
            var calls = new List<Call>();
            bool unstableSeen = false;
            Measurement[] result;
            using (var evaluator = new Evaluator(new SimSettings { MaxSpeed = 2 },
                new FitnessSettings { Duration = 1, Warmup = 0.2, EarlyStop = false }))
                result = evaluator.Evaluate(new[] { Still(), Wild() }, (creature, step) =>
                {
                    calls.Add(new Call(creature, step));
                    unstableSeen |= creature.Unstable;
                });

            Assert.IsFalse(result[0].Invalid, "the setup needs a stable creature");
            Assert.IsTrue(result[1].Invalid, "the setup needs an unstable creature");
            Assert.IsFalse(unstableSeen);
            var lengths = calls.GroupBy(c => c.Creature).Select(g => g.Count()).OrderBy(n => n).ToList();
            Assert.AreEqual(50, lengths.Last());
            Assert.IsTrue(lengths.Count == 1 || lengths[0] < 50);
            foreach (var group in calls.GroupBy(c => c.Creature))
                CollectionAssert.AreEqual(Enumerable.Range(1, group.Count()), group.Select(c => c.Step));
        }

        [TestCase(Placement.Lanes)]
        [TestCase(Placement.Scenes)]
        public void ACallbackDoesNotChangeTheMeasurements(Placement placement)
        {
            var sim = new SimSettings { GroupSize = 3, Placement = placement };
            var fitness = new FitnessSettings { Duration = 3, Warmup = 0.5, EarlyStopTime = 1.5 };
            List<Genome> genomes = Randoms(7);
            Measurement[] without, with;
            using (var evaluator = new Evaluator(sim, fitness))
                without = evaluator.Evaluate(genomes);
            var sensors = new float[QuadrupedTemplate.SensorCount];
            float sink = 0;
            using (var evaluator = new Evaluator(sim, fitness))
                with = evaluator.Evaluate(genomes, (creature, step) =>
                {
                    creature.ReadSensors(sensors);
                    sink += creature.Position.x + creature.JointAngle(0) + sensors[0];
                });

            for (int i = 0; i < genomes.Count; i++)
            {
                Assert.AreEqual(without[i].Dx, with[i].Dx);
                Assert.AreEqual(without[i].Horizontal, with[i].Horizontal);
                Assert.AreEqual(without[i].FallenSeconds, with[i].FallenSeconds);
                Assert.AreEqual(without[i].AirborneSeconds, with[i].AirborneSeconds);
                Assert.AreEqual(without[i].Steps, with[i].Steps);
                Assert.AreEqual(without[i].Invalid, with[i].Invalid);
                Assert.AreEqual(without[i].StoppedEarly, with[i].StoppedEarly);
            }
        }
    }
}
