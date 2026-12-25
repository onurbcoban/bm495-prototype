using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Evo.Core.Config;
using Evo.Core.Fitness;
using Evo.Core.Genomes;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Evo.Sim.Tests
{
    public class AuditPhase5IndependenceTests
    {
        private SimulationMode mode;

        [SetUp]
        public void SetUp()
        {
            mode = Physics.simulationMode;
            Physics.simulationMode = SimulationMode.Script;
        }

        [TearDown]
        public void TearDown() => Physics.simulationMode = mode;

        [Test]
        public void EmptyList_GivesEmptyArray([Values] Placement placement)
        {
            var results = Audit5.Run(Audit5.Sim(placement, 2), Audit5.Fit(0.1, 0), new Genome[0]);

            Assert.IsNotNull(results);
            Assert.AreEqual(0, results.Length);
        }

        [Test]
        public void Scenes_ResultDependsNeitherOnGroupSizeNorOnIndex()
        {
            var fitness = Audit5.Fit(15, 2);
            var genomes = Audit5.Mixed(700, 7);
            var alone = genomes.Select(g => Audit5.Run(Audit5.Sim(Placement.Scenes, 1), fitness, new[] { g })[0]).ToList();
            Assert.AreEqual(genomes.Count, alone.Select(Audit5.Text).Distinct().Count(), "genomes must be distinguishable");

            foreach (int groupSize in new[] { 1, 3, 7, 20 })
                Audit5.AssertSame(alone, Audit5.Run(Audit5.Sim(Placement.Scenes, groupSize), fitness, genomes), "group size " + groupSize);

            var reversed = Enumerable.Reverse(genomes).ToList();
            Audit5.AssertSame(Enumerable.Reverse(alone).ToList(), Audit5.Run(Audit5.Sim(Placement.Scenes, 3), fitness, reversed), "reversed");
        }

        [Test]
        public void Scenes_SameGenomeRepeated_GivesTheSameResultEverywhere()
        {
            var genome = GenomeFactory.Reference();
            var results = Audit5.Run(Audit5.Sim(Placement.Scenes, 5), Audit5.Fit(15, 2), Enumerable.Repeat(genome, 12).ToList());

            foreach (var m in results) Audit5.AssertSame(results[0], m, "repeated genome");
        }

        [Test]
        public void Lanes_ResultInALaneDoesNotDependOnTheGroupSize()
        {
            var fitness = Audit5.Fit(15, 2);
            var genomes = Audit5.Mixed(720, 6);
            var expected = Audit5.Run(Audit5.Sim(Placement.Lanes, 6), fitness, genomes);
            Assert.AreEqual(6, expected.Select(Audit5.Text).Distinct().Count());

            foreach (int groupSize in new[] { 7, 25, 100 })
                Audit5.AssertSame(expected, Audit5.Run(Audit5.Sim(Placement.Lanes, groupSize), fitness, genomes), "group size " + groupSize);

            // Smaller groups keep the first genomes in the same lanes.
            foreach (int groupSize in new[] { 1, 2, 4 })
            {
                var actual = Audit5.Run(Audit5.Sim(Placement.Lanes, groupSize), fitness, genomes);
                for (int i = 0; i < groupSize; i++) Audit5.AssertSame(expected[i], actual[i], "group size " + groupSize + " lane " + i);
            }
        }

        [Test]
        public void Lanes_EveryGroupStartsAgainAtLaneZero()
        {
            var fitness = Audit5.Fit(6, 1);
            var genomes = Audit5.Mixed(740, 3);
            var first = Audit5.Run(Audit5.Sim(Placement.Lanes, 3), fitness, genomes);

            var list = Audit5.Mixed(750, 6).Concat(genomes).Concat(genomes.Take(2)).ToList();
            var actual = Audit5.Run(Audit5.Sim(Placement.Lanes, 3), fitness, list);

            Assert.AreEqual(11, actual.Length);
            Audit5.AssertSame(first, actual.Skip(6).Take(3).ToList(), "third group");
            Audit5.AssertSame(first.Take(2).ToList(), actual.Skip(9).ToList(), "last, smaller group");
        }

        [Test]
        public void NeighbourStoppedEarly_ChangesNothing([Values] Placement placement)
        {
            var fitness = new FitnessSettings { EarlyStopDistance = 0.001 };
            var candidates = Audit5.Mixed(840, 60);
            var alone = Audit5.Run(Audit5.Sim(Placement.Scenes, 60), fitness, candidates);
            var movers = candidates.Where((g, i) => !alone[i].StoppedEarly && !alone[i].Invalid).Take(4).ToList();
            Assert.AreEqual(4, movers.Count, "not enough genomes that run to the end");
            var still = Audit5.Still();
            var sim = Audit5.Sim(placement, 4);

            var expected = Audit5.Run(sim, fitness, movers);
            var actual = Audit5.Run(sim, fitness, new[] { still, movers[1], still, movers[3] });

            Assert.IsTrue(actual[0].StoppedEarly && actual[2].StoppedEarly, "the neighbours must stop early");
            foreach (int i in new[] { 1, 3 })
            {
                Assert.AreEqual(750, expected[i].Steps, "the observed creature must outlive its neighbours");
                Audit5.AssertSame(expected[i], actual[i], "index " + i);
            }
        }

        [Test]
        public void NeighbourBecomingUnstable_ChangesNothing([Values] Placement placement)
        {
            var sim = Audit5.Sim(placement, 4);
            sim.MaxSpeed = 1;
            var fitness = Audit5.Fit(6, 1);
            var mild = Audit5.WithAmplitude(0.1f);
            var a = Audit5.WithAmplitude(0.12f);
            var b = Audit5.WithAmplitude(0.15f);
            var unstable = Audit5.WithAmplitude(1f);

            var expected = Audit5.Run(sim, fitness, new[] { mild, a, mild, b });
            var actual = Audit5.Run(sim, fitness, new[] { unstable, a, unstable, b });

            Assert.IsTrue(actual[0].Invalid && actual[2].Invalid, "the neighbours must become unstable");
            foreach (int i in new[] { 1, 3 })
            {
                Assert.AreEqual(300, expected[i].Steps, "the observed creature must outlive its neighbours");
                Audit5.AssertSame(expected[i], actual[i], "index " + i);
            }
        }

        [Test]
        public void Lanes_OtherGenomesInTheGroup_ChangeNothing()
        {
            var fitness = new FitnessSettings();
            var sim = Audit5.Sim(Placement.Lanes, 10);
            var genomes = Audit5.Mixed(760, 10);
            var other = Audit5.Mixed(780, 10);
            for (int i = 0; i < 10; i += 2) other[i] = genomes[i];

            var expected = Audit5.Run(sim, fitness, genomes);
            var actual = Audit5.Run(sim, fitness, other);

            for (int i = 0; i < 10; i += 2) Audit5.AssertSame(expected[i], actual[i], "lane " + i);
        }

        [UnityTest]
        public IEnumerator SameList_IsBitIdentical_AcrossRunsFramesAndEvaluators([Values] Placement placement)
        {
            var sim = Audit5.Sim(placement, 8);
            var fitness = new FitnessSettings();
            var genomes = Audit5.Mixed(800, 20);
            using (var evaluator = new Evaluator(sim, fitness))
            {
                var expected = evaluator.Evaluate(genomes);
                Audit5.AssertSame(expected, evaluator.Evaluate(genomes), "same evaluator, same frame");
                evaluator.Evaluate(Audit5.Mixed(900, 5));
                Audit5.AssertSame(expected, evaluator.Evaluate(genomes), "after another list");
                for (int i = 0; i < 3; i++) yield return null;
                Audit5.AssertSame(expected, evaluator.Evaluate(genomes), "after some frames");
                using (var second = new Evaluator(sim, fitness))
                    Audit5.AssertSame(expected, second.Evaluate(genomes), "second evaluator alive at the same time");
                Audit5.AssertSame(expected, Audit5.Run(sim, fitness, genomes), "new evaluator right after a dispose");
            }
        }
    }
}
