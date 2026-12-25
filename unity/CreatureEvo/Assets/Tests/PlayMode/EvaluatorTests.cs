using System.Collections;
using System.Collections.Generic;
using Evo.Core;
using Evo.Core.Config;
using Evo.Core.Fitness;
using Evo.Core.Genomes;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Evo.Sim.Tests
{
    public class EvaluatorTests : PhysicsTestBase
    {
        [Test]
        public void Matches_a_hand_written_loop()
        {
            var fitness = new FitnessSettings { EarlyStop = false };
            var genomes = new[]
            {
                GenomeFactory.Reference(),
                GenomeFactory.Random(ControllerKind.NeuralNet, 16, new Rng(1))
            };

            Measurement[] results = Evaluate(genomes, 1, fitness);

            for (int i = 0; i < genomes.Length; i++)
            {
                Creature creature = Build(genomes[i]);
                var tracker = new FitnessTracker(fitness, 0.02);
                for (int n = 0; !tracker.Done; n++)
                {
                    creature.Drive(n * 0.02);
                    Simulate(1);
                    if (creature.Unstable)
                        tracker.MarkInvalid();
                    else
                        tracker.Step(creature.Position.x, creature.Position.z, creature.Tilt, creature.Airborne);
                }

                Measurement expected = tracker.Finish();
                creature.Destroy();
                Assert.AreEqual(750, results[i].Steps, $"genome {i}");
                AssertSame(expected, results[i], $"genome {i}");
            }
        }

        [Test]
        public void Keeps_the_genome_order_across_groups()
        {
            List<Genome> genomes = RandomGenomes(5);

            Measurement[] all = Evaluate(genomes, 2);

            Assert.AreEqual(5, all.Length);
            Assert.AreNotEqual(all[0].Dx, all[2].Dx);
            for (int first = 0; first < genomes.Count; first += 2)
            {
                Measurement[] part = Evaluate(genomes.GetRange(first, Mathf.Min(2, genomes.Count - first)), 2);
                for (int i = 0; i < part.Length; i++)
                    AssertSame(part[i], all[first + i], $"genome {first + i}");
            }
        }

        [Test]
        public void Result_does_not_depend_on_the_group_size()
        {
            List<Genome> genomes = RandomGenomes(10);

            Measurement[] small = Evaluate(genomes.GetRange(0, 3), 3);
            Measurement[] large = Evaluate(genomes, 10);

            for (int i = 0; i < small.Length; i++)
                AssertSame(small[i], large[i], $"genome {i}");
        }

        [Test]
        public void Evaluating_twice_gives_the_same_results()
        {
            List<Genome> genomes = RandomGenomes(3);
            using var evaluator = new Evaluator(new SimSettings { GroupSize = 2 }, new FitnessSettings());

            Measurement[] first = evaluator.Evaluate(genomes);
            Measurement[] second = evaluator.Evaluate(genomes);

            for (int i = 0; i < first.Length; i++)
                AssertSame(first[i], second[i], $"genome {i}");
        }

        [Test]
        public void Empty_list_gives_an_empty_array()
        {
            Assert.AreEqual(0, Evaluate(new Genome[0], 2).Length);
        }

        [Test]
        public void Leaves_no_creature_and_keeps_the_active_scene_and_simulation_mode()
        {
            Scene active = SceneManager.GetActiveScene();
            SimulationMode mode = Physics.simulationMode;

            Evaluate(RandomGenomes(3), 2);

            Assert.AreEqual(0, BodyCount());
            Assert.AreEqual(active, SceneManager.GetActiveScene());
            Assert.AreEqual(mode, Physics.simulationMode);
        }

        [Test]
        public void Failing_group_leaves_no_creature()
        {
            var genomes = new[] { GenomeFactory.Reference(), null };

            Assert.Catch(() => Evaluate(genomes, 2));

            Assert.AreEqual(0, BodyCount());
        }

        [Test]
        public void Separate_scenes_give_every_copy_the_single_lane_result()
        {
            var genomes = new[] { GenomeFactory.Reference(), GenomeFactory.Reference(), GenomeFactory.Reference() };

            Measurement lane = Evaluate(new[] { GenomeFactory.Reference() }, 1)[0];
            Measurement[] results = Evaluate(genomes, 3, placement: Placement.Scenes);

            for (int i = 0; i < results.Length; i++)
                AssertSame(lane, results[i], $"copy {i}");
        }

        [Test]
        public void Separate_scenes_do_not_depend_on_the_group_size()
        {
            List<Genome> genomes = RandomGenomes(12);

            Measurement[] whole = Evaluate(genomes, 12, placement: Placement.Scenes);

            foreach (int groupSize in new[] { 5, 1 })
            {
                Measurement[] split = Evaluate(genomes, groupSize, placement: Placement.Scenes);
                for (int i = 0; i < whole.Length; i++)
                    AssertSame(whole[i], split[i], $"group size {groupSize}, genome {i}");
            }
        }

        private static readonly Placement[] Placements = { Placement.Lanes, Placement.Scenes };

        [UnityTest]
        public IEnumerator Dispose_unloads_the_scenes([ValueSource(nameof(Placements))] Placement placement)
        {
            // Scenes disposed by earlier tests are only gone after a frame.
            for (int frame = 0; frame < 10; frame++)
                yield return null;
            int before = SceneManager.sceneCount;
            var evaluator = new Evaluator(new SimSettings { Placement = placement, GroupSize = 4 },
                new FitnessSettings());
            Assert.AreEqual(before + (placement == Placement.Scenes ? 4 : 1), SceneManager.sceneCount);

            evaluator.Dispose();
            for (int frame = 0; frame < 10 && SceneManager.sceneCount != before; frame++)
                yield return null;

            Assert.AreEqual(before, SceneManager.sceneCount);
        }

        private static Measurement[] Evaluate(IReadOnlyList<Genome> genomes, int groupSize,
            FitnessSettings fitness = null, Placement placement = Placement.Lanes)
        {
            using var evaluator = new Evaluator(new SimSettings { GroupSize = groupSize, Placement = placement },
                fitness ?? new FitnessSettings());
            return evaluator.Evaluate(genomes);
        }

        private static List<Genome> RandomGenomes(int count)
        {
            var rng = new Rng(1);
            var genomes = new List<Genome>();
            for (int i = 0; i < count; i++)
                genomes.Add(GenomeFactory.Random(ControllerKind.Sine, 0, rng));
            return genomes;
        }

        private static int BodyCount() =>
            Object.FindObjectsByType<ArticulationBody>(FindObjectsInactive.Include).Length;

        private static void AssertSame(Measurement expected, Measurement actual, string label)
        {
            Assert.IsTrue(expected.Dx == actual.Dx, $"{label}: Dx {expected.Dx:R} != {actual.Dx:R}");
            Assert.IsTrue(expected.Horizontal == actual.Horizontal,
                $"{label}: Horizontal {expected.Horizontal:R} != {actual.Horizontal:R}");
            Assert.IsTrue(expected.FallenSeconds == actual.FallenSeconds,
                $"{label}: FallenSeconds {expected.FallenSeconds:R} != {actual.FallenSeconds:R}");
            Assert.IsTrue(expected.AirborneSeconds == actual.AirborneSeconds,
                $"{label}: AirborneSeconds {expected.AirborneSeconds:R} != {actual.AirborneSeconds:R}");
            Assert.IsTrue(expected.Steps == actual.Steps, $"{label}: Steps {expected.Steps} != {actual.Steps}");
            Assert.IsTrue(expected.Invalid == actual.Invalid,
                $"{label}: Invalid {expected.Invalid} != {actual.Invalid}");
            Assert.IsTrue(expected.StoppedEarly == actual.StoppedEarly,
                $"{label}: StoppedEarly {expected.StoppedEarly} != {actual.StoppedEarly}");
        }
    }
}
