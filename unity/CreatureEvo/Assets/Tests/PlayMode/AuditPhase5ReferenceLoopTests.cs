using System;
using System.Collections.Generic;
using System.Linq;
using Evo.Core;
using Evo.Core.Config;
using Evo.Core.Fitness;
using Evo.Core.Genomes;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Evo.Sim.Tests
{
    internal static class Audit5
    {
        private static int sceneCount;

        // The scenarios' creatures were chosen by how they move at 6 iterations (who falls, flies or outlives whom).
        public static SimSettings Sim(Placement placement, int groupSize) =>
            new SimSettings { Placement = placement, GroupSize = groupSize, LaneSpacing = 20, SolverIterations = 6 };

        public static FitnessSettings Fit(double duration, double warmup) =>
            new FitnessSettings { Duration = duration, Warmup = warmup, EarlyStop = false };

        public static Genome WithAmplitude(float amplitude)
        {
            var genome = GenomeFactory.Reference();
            for (int i = 1; i <= 8; i++) genome.Parts[i].Amplitude = amplitude;
            return genome;
        }

        public static Genome Still() => WithAmplitude(0f);

        public static Genome Sine(ulong seed) => GenomeFactory.Random(ControllerKind.Sine, 0, new Rng(seed));

        public static Genome Neural(ulong seed) => GenomeFactory.Random(ControllerKind.NeuralNet, 16, new Rng(seed));

        public static List<Genome> Mixed(ulong firstSeed, int count)
        {
            var list = new List<Genome>();
            for (int i = 0; i < count; i++)
                list.Add(i % 3 == 2 ? Neural(firstSeed + (ulong)i) : Sine(firstSeed + (ulong)i));
            return list;
        }

        public static string Text(Measurement m) =>
            FormattableString.Invariant($"dx={m.Dx:R} horizontal={m.Horizontal:R} fallen={m.FallenSeconds:R} airborne={m.AirborneSeconds:R} torso={m.TorsoSeconds:R} slip={m.Slip:R} feet={string.Join(",", m.FootSteps)} steps={m.Steps} invalid={m.Invalid} early={m.StoppedEarly}");

        public static void AssertSame(Measurement expected, Measurement actual, string what) =>
            Assert.AreEqual(Text(expected), Text(actual), what);

        public static void AssertSame(IReadOnlyList<Measurement> expected, IReadOnlyList<Measurement> actual, string what)
        {
            Assert.AreEqual(expected.Count, actual.Count, what);
            for (int i = 0; i < expected.Count; i++) AssertSame(expected[i], actual[i], what + " index " + i);
        }

        public static List<Scene> OpenScenes()
        {
            var scenes = new List<Scene>();
            for (int i = 0; i < SceneManager.sceneCount; i++) scenes.Add(SceneManager.GetSceneAt(i));
            return scenes;
        }

        public static Evaluator Create(SimSettings sim, FitnessSettings fitness, out List<Scene> scenes)
        {
            var before = OpenScenes();
            var evaluator = new Evaluator(sim, fitness);
            scenes = OpenScenes().Where(s => !before.Contains(s)).ToList();
            return evaluator;
        }

        public static Measurement[] Run(SimSettings sim, FitnessSettings fitness, IReadOnlyList<Genome> genomes)
        {
            using (var evaluator = new Evaluator(sim, fitness)) return evaluator.Evaluate(genomes);
        }

        public static List<ArticulationBody> Roots(Scene scene) =>
            scene.GetRootGameObjects()
                .SelectMany(o => o.GetComponentsInChildren<ArticulationBody>(true))
                .Where(b => b.isRoot).ToList();

        public static int BodyCount() =>
            OpenScenes().Where(s => s.isLoaded)
                .Sum(s => s.GetRootGameObjects().Sum(o => o.GetComponentsInChildren<ArticulationBody>(true).Length));

        public static List<Collider> Grounds(Scene scene) =>
            scene.GetRootGameObjects().SelectMany(o => o.GetComponentsInChildren<Collider>(true))
                .Where(c => c.GetComponentInParent<ArticulationBody>() == null).ToList();

        // Rule 5 written out by hand, for one group, on a copy of the evaluator's own ground.
        public static Measurement[] ByHand(IReadOnlyList<Genome> genomes, SimSettings sim, FitnessSettings fitness, Scene groundSource)
        {
            int n = genomes.Count;
            bool lanes = sim.Placement == Placement.Lanes;
            var scenes = new List<Scene>();
            for (int i = 0; i < (lanes ? 1 : n); i++)
            {
                var scene = SceneManager.CreateScene("audit5-" + sceneCount++, new CreateSceneParameters(LocalPhysicsMode.Physics3D));
                foreach (var ground in Grounds(groundSource))
                    SceneManager.MoveGameObjectToScene(UnityEngine.Object.Instantiate(ground.gameObject), scene);
                scenes.Add(scene);
            }

            var creatures = new Creature[n];
            var trackers = new FitnessTracker[n];
            var results = new Measurement[n];
            var heights = new float[QuadrupedTemplate.PartCount];
            for (int i = 0; i < n; i++)
            {
                var origin = new Vector3(0f, 0f, lanes ? (float)(i * sim.LaneSpacing) : 0f);
                creatures[i] = CreatureBuilder.Build(genomes[i], sim, origin, scenes[lanes ? 0 : i]);
                trackers[i] = new FitnessTracker(fitness, sim.TimeStep);
            }

            for (int step = 0; results.Any(r => r == null); step++)
            {
                Assert.Less(step, 5000, "hand written loop did not end");
                for (int i = 0; i < n; i++)
                    if (results[i] == null) creatures[i].Drive(step * sim.TimeStep);
                foreach (var scene in scenes) scene.GetPhysicsScene().Simulate((float)sim.TimeStep);
                for (int i = 0; i < n; i++)
                {
                    if (results[i] != null) continue;
                    if (creatures[i].Unstable) trackers[i].MarkInvalid();
                    else
                    {
                        creatures[i].ReadHeights(heights);
                        trackers[i].Step(creatures[i].Position.x, creatures[i].Position.z, creatures[i].Tilt, creatures[i].Airborne,
                            creatures[i].SlipSpeed, heights);
                    }
                    if (!trackers[i].Done) continue;
                    results[i] = trackers[i].Finish();
                    creatures[i].Destroy();
                }
            }

            foreach (var scene in scenes) SceneManager.UnloadSceneAsync(scene);
            return results;
        }
    }

    public class AuditPhase5ReferenceLoopTests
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

        private static Measurement[] AssertMatchesHandLoop(SimSettings sim, FitnessSettings fitness, IReadOnlyList<Genome> genomes)
        {
            using (var evaluator = Audit5.Create(sim, fitness, out var scenes))
            {
                var expected = Audit5.ByHand(genomes, sim, fitness, scenes[0]);
                Audit5.AssertSame(expected, evaluator.Evaluate(genomes), sim.Placement.ToString());
                return expected;
            }
        }

        [Test]
        public void Evaluate_MatchesTheStepOrderOfTheSpecification([Values] Placement placement)
        {
            var genomes = Audit5.Mixed(500, 9);
            genomes.Add(GenomeFactory.Reference());

            var expected = AssertMatchesHandLoop(Audit5.Sim(placement, genomes.Count), Audit5.Fit(6, 1), genomes);

            Assert.IsTrue(expected.All(m => m.Steps == 300 || m.Invalid));
            Assert.IsTrue(expected.Any(m => m.Dx != 0), "nothing moved");
            Assert.IsTrue(expected.Any(m => m.FallenSeconds > 0), "no creature fell, tilt is not covered");
            Assert.IsTrue(expected.Any(m => m.AirborneSeconds > 0), "no creature was airborne");
        }

        [Test]
        public void Evaluate_UsesTheTimeStepOfTheSettings([Values] Placement placement)
        {
            var sim = Audit5.Sim(placement, 4);
            sim.TimeStep = 0.01;

            var expected = AssertMatchesHandLoop(sim, Audit5.Fit(1, 0.2), Audit5.Mixed(520, 4));

            Assert.AreEqual(100, expected[0].Steps);
        }

        [Test]
        public void Evaluate_UsesTheLaneSpacingAndDriveSettings([Values] Placement placement)
        {
            var sim = Audit5.Sim(placement, 4);
            sim.LaneSpacing = 7;
            sim.Stiffness = 300;
            sim.Damping = 30;
            sim.ForceLimit = 50;

            AssertMatchesHandLoop(sim, Audit5.Fit(2, 0.5), Audit5.Mixed(540, 4));
        }

        [Test]
        public void Evaluate_UnstableCreature_IsInvalidAndMatchesHandLoop([Values] Placement placement)
        {
            var sim = Audit5.Sim(placement, 3);
            sim.MaxSpeed = 1;
            var genomes = new[] { Audit5.Still(), Audit5.WithAmplitude(1f), Audit5.WithAmplitude(0.1f) };

            var expected = AssertMatchesHandLoop(sim, Audit5.Fit(2, 0.5), genomes);

            CollectionAssert.AreEqual(new[] { false, true, false }, expected.Select(m => m.Invalid));
            Assert.AreEqual(100, expected[0].Steps);
        }

        [Test]
        public void Evaluate_EverythingUnstableAtTheFirstStep_EndsEveryGroup([Values] Placement placement)
        {
            // After one step of free fall the speed is 9.81 * 0.02 = 0.196 m/s.
            var sim = Audit5.Sim(placement, 2);
            sim.MaxSpeed = 0.1;
            var fitness = Audit5.Fit(2, 0.5);
            var tracker = new FitnessTracker(fitness, sim.TimeStep);
            tracker.MarkInvalid();
            var expected = tracker.Finish();

            var actual = Audit5.Run(sim, fitness, new[] { Audit5.Still(), Audit5.Still(), Audit5.Still() });

            Assert.IsTrue(expected.Invalid);
            Audit5.AssertSame(new[] { expected, expected, expected }, actual, "invalid at step 0");
        }

        [Test]
        public void Evaluate_StillCreature_StopsEarlyAfterFiveSeconds([Values] Placement placement)
        {
            // 5 s / 0.02 s = 250 steps; it stands on the ground, so no penalty time.
            var result = Audit5.Run(Audit5.Sim(placement, 1), new FitnessSettings(), new[] { Audit5.Still() })[0];

            Assert.IsTrue(result.StoppedEarly);
            Assert.IsFalse(result.Invalid);
            Assert.AreEqual(250, result.Steps);
            Assert.AreEqual(0, result.Dx, 0.01);
            Assert.AreEqual(0, result.FallenSeconds);
            Assert.AreEqual(0, result.AirborneSeconds);
        }

        [Test]
        public void Evaluate_EarlyStopOff_Runs750Steps([Values] Placement placement)
        {
            var result = Audit5.Run(Audit5.Sim(placement, 1), new FitnessSettings { EarlyStop = false }, new[] { Audit5.Still() })[0];

            Assert.AreEqual(750, result.Steps);
            Assert.IsFalse(result.StoppedEarly);
            Assert.IsFalse(result.Invalid);
        }
    }
}
