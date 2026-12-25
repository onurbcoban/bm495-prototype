using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Evo.Core.Config;
using Evo.Core.Fitness;
using Evo.Core.Genomes;
using NUnit.Framework;
using Unity.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Evo.Sim.Tests
{
    public class AuditPhase5PlacementTests
    {
        private readonly List<GameObject> objects = new List<GameObject>();
        private SimulationMode mode;

        [SetUp]
        public void SetUp()
        {
            mode = Physics.simulationMode;
            Physics.simulationMode = SimulationMode.Script;
        }

        [TearDown]
        public void TearDown()
        {
            foreach (var o in objects) if (o != null) UnityEngine.Object.DestroyImmediate(o);
            objects.Clear();
            Physics.simulationMode = mode;
        }

        private GameObject Primitive(PrimitiveType type, Vector3 position, Vector3 scale, Scene scene)
        {
            var o = GameObject.CreatePrimitive(type);
            o.transform.position = position;
            o.transform.localScale = scale;
            SceneManager.MoveGameObjectToScene(o, scene);
            objects.Add(o);
            return o;
        }

        // Calls onStep after every physics step in which something touches the ground of one of the scenes.
        private static void Watch(IReadOnlyList<Scene> scenes, Action<int> onStep, Action run)
        {
            foreach (var ground in scenes.SelectMany(Audit5.Grounds)) ground.providesContacts = true;
            void Handler(PhysicsScene physics, NativeArray<ContactPairHeader>.ReadOnly headers)
            {
                for (int i = 0; i < scenes.Count; i++)
                    if (scenes[i].GetPhysicsScene() == physics) onStep(i);
            }

            Physics.ContactEvent += Handler;
            try { run(); }
            finally { Physics.ContactEvent -= Handler; }
        }

        [Test]
        public void Lanes_CreaturesShareOneSceneAtLaneSpacing()
        {
            var sim = Audit5.Sim(Placement.Lanes, 3);
            sim.LaneSpacing = 12;
            var counts = new List<int>();
            List<Vector3> first = null;
            using (var evaluator = Audit5.Create(sim, Audit5.Fit(0.4, 0), out var scenes))
            {
                Watch(scenes, scene =>
                {
                    var positions = Audit5.Roots(scenes[scene]).Select(b => b.transform.position).OrderBy(p => p.z).ToList();
                    first = first ?? positions;
                    counts.Add(positions.Count);
                }, () => evaluator.Evaluate(Enumerable.Range(0, 5).Select(_ => Audit5.Still()).ToList()));
                Assert.AreEqual(1, scenes.Count);
            }

            Assert.AreEqual(3, first.Count);
            for (int i = 0; i < 3; i++)
            {
                Assert.AreEqual(0f, first[i].x, 0.1f);
                Assert.AreEqual(12f * i, first[i].z, 0.1f);
            }

            // 5 genomes in groups of 3: first three, then two.
            CollectionAssert.AreEquivalent(new[] { 3, 2 }, counts.Distinct());
            Assert.AreEqual(3, counts.First());
            Assert.AreEqual(2, counts.Last());
        }

        [Test]
        public void Scenes_EveryCreatureIsAloneAtTheOrigin()
        {
            var used = new HashSet<int>();
            int worst = 0;
            float far = 0f;
            using (var evaluator = Audit5.Create(Audit5.Sim(Placement.Scenes, 3), Audit5.Fit(0.4, 0), out var scenes))
            {
                Watch(scenes, scene =>
                {
                    var roots = Audit5.Roots(scenes[scene]);
                    used.Add(scene);
                    worst = Math.Max(worst, roots.Count);
                    foreach (var body in roots)
                        far = Math.Max(far, new Vector2(body.transform.position.x, body.transform.position.z).magnitude);
                }, () => evaluator.Evaluate(Enumerable.Range(0, 3).Select(_ => Audit5.Still()).ToList()));
                Assert.AreEqual(3, scenes.Count);
            }

            Assert.AreEqual(3, used.Count);
            Assert.AreEqual(1, worst);
            Assert.Less(far, 0.1f);
        }

        [Test]
        public void FinishedCreature_IsDestroyedAtOnce([Values] Placement placement)
        {
            // The fast creature passes 1 m/s and finishes; the slow one runs 1 / 0.02 = 50 steps.
            var sim = Audit5.Sim(placement, 2);
            sim.MaxSpeed = 1;
            var genomes = new[] { Audit5.WithAmplitude(1f), Audit5.WithAmplitude(0.12f) };
            var counts = new List<int>();
            Measurement[] results = null;
            using (var evaluator = Audit5.Create(sim, Audit5.Fit(1, 0.1), out var scenes))
                Watch(scenes, _ => counts.Add(Audit5.BodyCount()), () => results = evaluator.Evaluate(genomes));

            Assert.IsTrue(results[0].Invalid);
            Assert.AreEqual(50, results[1].Steps);
            Assert.AreEqual(18, counts.First());
            Assert.AreEqual(9, counts.Last());
            CollectionAssert.AreEquivalent(new[] { 18, 9 }, counts.Distinct());
            // Steps are 1..50; the creature that finished after step k is gone in steps k + 1 .. 50, one event per step and scene.
            Assert.That(counts.Count(c => c == 9), Is.EqualTo(50 - results[0].Steps).Within(1), Audit5.Text(results[0]));
            Assert.AreEqual(0, Audit5.BodyCount());
        }

        [Test]
        public void Evaluate_LeavesNoCreatureBehind([Values] Placement placement)
        {
            using (var evaluator = new Evaluator(Audit5.Sim(placement, 2), Audit5.Fit(0.2, 0)))
            {
                evaluator.Evaluate(Audit5.Mixed(600, 3));
                Assert.AreEqual(0, Audit5.BodyCount());
            }
        }

        [UnityTest]
        public IEnumerator SceneCount_OpenedOnceReusedAndUnloaded([Values] Placement placement)
        {
            for (int i = 0; i < 10; i++) yield return null;
            var before = Audit5.OpenScenes();
            var evaluator = Audit5.Create(Audit5.Sim(placement, 3), Audit5.Fit(0.1, 0), out var opened);
            Assert.AreEqual(placement == Placement.Lanes ? 1 : 3, opened.Count);
            Assert.AreEqual(opened.Count, opened.Select(s => s.GetPhysicsScene()).Distinct().Count());
            foreach (var scene in opened)
            {
                Assert.IsTrue(scene.GetPhysicsScene().IsValid());
                Assert.IsFalse(scene.GetPhysicsScene() == Physics.defaultPhysicsScene);
            }

            var with = Audit5.OpenScenes();
            evaluator.Evaluate(Audit5.Mixed(610, 7));
            CollectionAssert.AreEqual(with, Audit5.OpenScenes());
            yield return null;
            evaluator.Evaluate(Audit5.Mixed(610, 2));
            CollectionAssert.AreEqual(with, Audit5.OpenScenes());
            foreach (var scene in opened) Assert.AreEqual(1, scene.rootCount, "only the ground stays in the scene");

            evaluator.Dispose();
            for (int i = 0; i < 10; i++) yield return null;
            CollectionAssert.AreEqual(before, Audit5.OpenScenes());
        }

        [UnityTest]
        public IEnumerator Dispose_AfterAnException_StillUnloads([Values] Placement placement)
        {
            for (int i = 0; i < 10; i++) yield return null;
            int before = SceneManager.sceneCount;
            var evaluator = new Evaluator(Audit5.Sim(placement, 2), Audit5.Fit(0.1, 0));
            Assert.Catch(() => evaluator.Evaluate(new Genome[] { Audit5.Still(), null }));
            evaluator.Dispose();
            for (int i = 0; i < 10; i++) yield return null;
            Assert.AreEqual(before, SceneManager.sceneCount);
        }

        [Test]
        public void Ground_ReachesTheMarginPastTheOutermostLane([Values] Placement placement, [Values(1, 4)] int groupSize)
        {
            var sim = Audit5.Sim(placement, groupSize);
            sim.GroundMargin = 30;
            sim.LaneSpacing = 10;
            // Lanes: outermost lane at (groupSize - 1) * 10; the ground is centred on z = 0.
            float z = placement == Placement.Lanes ? (groupSize - 1) * 10 + 30 : 30;
            using (var evaluator = Audit5.Create(sim, Audit5.Fit(0.1, 0), out var scenes))
            {
                foreach (var scene in scenes)
                {
                    foreach (int sign in new[] { -1, 1 })
                    {
                        AssertGround(scene, sign * 29.9f, 0f, true);
                        AssertGround(scene, sign * 30.1f, 0f, false);
                        AssertGround(scene, 0f, sign * (z - 0.1f), true);
                        AssertGround(scene, 0f, sign * (z + 0.1f), false);
                        AssertGround(scene, 29.9f, sign * (z - 0.1f), true);
                    }
                }
            }
        }

        private static void AssertGround(Scene scene, float x, float z, bool expected)
        {
            bool hit = scene.GetPhysicsScene().Raycast(new Vector3(x, 5f, z), Vector3.down, out var info, 50f);
            Assert.AreEqual(expected, hit, FormattableString.Invariant($"ground at x={x} z={z}"));
            if (hit) Assert.AreEqual(0f, info.point.y, 1e-4f);
        }

        [Test]
        public void DefaultSettings_EveryLaneOfAFullGroupHasGround()
        {
            // Without ground a creature falls at 9.81 * 0.6 = 5.9 m/s by the end, which this limit turns into Invalid.
            var results = Audit5.Run(new SimSettings { MaxSpeed = 2, LaneSpacing = 20 }, Audit5.Fit(0.6, 0.3),
                Enumerable.Range(0, 100).Select(_ => Audit5.Still()).ToList());

            Assert.AreEqual(100, results.Length);
            foreach (var m in results)
            {
                Assert.IsFalse(m.Invalid);
                Assert.AreEqual(0, m.AirborneSeconds);
                Assert.AreEqual(30, m.Steps);
            }
        }

        [Test]
        public void ObjectsInOtherScenes_AreIndependent([Values] Placement placement)
        {
            var sim = Audit5.Sim(placement, 2);
            var fitness = Audit5.Fit(1, 0.2);
            var genomes = Audit5.Mixed(620, 2);
            var expected = Audit5.Run(sim, fitness, genomes);

            var active = SceneManager.GetActiveScene();
            Primitive(PrimitiveType.Cube, new Vector3(0f, 0.5f, 0f), Vector3.one, active);
            Primitive(PrimitiveType.Cube, new Vector3(0f, 0.5f, 20f), Vector3.one, active);
            var ball = Primitive(PrimitiveType.Sphere, new Vector3(3f, 5f, 0f), Vector3.one, active).AddComponent<Rigidbody>();
            using (var other = Audit5.Create(sim, fitness, out var otherScenes))
            using (var evaluator = new Evaluator(sim, fitness))
            {
                var otherBall = Primitive(PrimitiveType.Sphere, new Vector3(3f, 5f, 0f), Vector3.one, otherScenes[0]).AddComponent<Rigidbody>();
                Primitive(PrimitiveType.Cube, new Vector3(0f, 0.5f, 0f), Vector3.one, otherScenes[0]);

                Audit5.AssertSame(expected, evaluator.Evaluate(genomes), "with objects in other scenes");

                Assert.AreEqual(new Vector3(3f, 5f, 0f), ball.transform.position);
                Assert.AreEqual(new Vector3(3f, 5f, 0f), otherBall.transform.position);
                Assert.AreEqual(Vector3.zero, ball.linearVelocity);

                // The probe itself works: the same cube in the creature's own scene does change its result.
                Assert.AreNotEqual(Audit5.Text(expected[0]), Audit5.Text(other.Evaluate(genomes)[0]));
            }
        }

        [Test]
        public void Scenes_ObjectInOneCreaturesScene_DoesNotTouchTheOthers()
        {
            var sim = Audit5.Sim(Placement.Scenes, 3);
            var fitness = Audit5.Fit(1, 0.2);
            var genomes = Audit5.Mixed(630, 3);
            var expected = Audit5.Run(sim, fitness, genomes);
            using (var evaluator = Audit5.Create(sim, fitness, out var scenes))
            {
                Primitive(PrimitiveType.Cube, new Vector3(0f, 0.5f, 0f), Vector3.one, scenes[1]);

                var actual = evaluator.Evaluate(genomes);

                Audit5.AssertSame(expected[0], actual[0], "index 0");
                Assert.AreNotEqual(Audit5.Text(expected[1]), Audit5.Text(actual[1]));
                Audit5.AssertSame(expected[2], actual[2], "index 2");
            }
        }
    }
}
