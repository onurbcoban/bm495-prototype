using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Evo.Core.Config;
using Evo.Core.Fitness;
using Evo.Core.Genomes;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Evo.Sim.Tests
{
    public class AuditPhase5SafetyTests
    {
        private sealed class ListException : Exception { }

        private sealed class ThrowingList : IReadOnlyList<Genome>
        {
            private readonly IReadOnlyList<Genome> inner;
            private readonly int badIndex;

            public ThrowingList(IReadOnlyList<Genome> inner, int badIndex)
            {
                this.inner = inner;
                this.badIndex = badIndex;
            }

            public Genome this[int index] => index == badIndex ? throw new ListException() : inner[index];
            public int Count => inner.Count;
            public IEnumerator<Genome> GetEnumerator()
            {
                for (int i = 0; i < Count; i++) yield return this[i];
            }

            IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
        }

        private SimulationMode mode;

        [SetUp]
        public void SetUp()
        {
            mode = Physics.simulationMode;
            Physics.simulationMode = SimulationMode.Script;
        }

        [TearDown]
        public void TearDown() => Physics.simulationMode = mode;

        private static string Snapshot(object o)
        {
            var type = o.GetType();
            var values = type.GetProperties(BindingFlags.Public | BindingFlags.Instance).Where(p => p.CanRead).Select(p => p.Name + "=" + p.GetValue(o))
                .Concat(type.GetFields(BindingFlags.Public | BindingFlags.Instance).Select(f => f.Name + "=" + f.GetValue(o))).ToList();
            Assert.IsNotEmpty(values);
            return string.Join(";", values);
        }

        [Test]
        public void BuildThrows_ExceptionReachesCallerAndNothingIsLeft([Values] Placement placement, [Values(0, 1, 3)] int badIndex)
        {
            var genomes = Audit5.Mixed(1000, 4);
            using (var evaluator = new Evaluator(Audit5.Sim(placement, 2), Audit5.Fit(0.4, 0)))
            {
                var expected = evaluator.Evaluate(genomes);

                Assert.Throws<ListException>(() => evaluator.Evaluate(new ThrowingList(genomes, badIndex)));
                Assert.AreEqual(0, Audit5.BodyCount());

                var withNull = genomes.ToList();
                withNull[badIndex] = null;
                Assert.Catch(() => evaluator.Evaluate(withNull));
                Assert.AreEqual(0, Audit5.BodyCount());

                Audit5.AssertSame(expected, evaluator.Evaluate(genomes), "the evaluator still works after an exception");
            }
        }

        [Test]
        public void Evaluate_ChangesNeitherModeNorActiveSceneNorInputs(
            [Values] Placement placement, [Values(SimulationMode.Script, SimulationMode.FixedUpdate)] SimulationMode simulationMode)
        {
            var sim = Audit5.Sim(placement, 2);
            var fitness = Audit5.Fit(0.5, 0.1);
            var genomes = Audit5.Mixed(1020, 3);
            var expected = Audit5.Run(sim, fitness, genomes);
            var body = genomes.Select(g => g.GetBodyGenes().ToArray()).ToList();
            var controller = genomes.Select(g => g.GetControllerGenes().ToArray()).ToList();
            string simBefore = Snapshot(sim), fitnessBefore = Snapshot(fitness);
            var active = SceneManager.GetActiveScene();
            int changes = 0;
            UnityAction<Scene, Scene> onChange = (_, __) => changes++;

            Physics.simulationMode = simulationMode;
            SceneManager.activeSceneChanged += onChange;
            Measurement[] actual;
            try
            {
                using (var evaluator = new Evaluator(sim, fitness))
                {
                    Assert.AreEqual(simulationMode, Physics.simulationMode);
                    actual = evaluator.Evaluate(genomes);
                    Assert.AreEqual(simulationMode, Physics.simulationMode);
                    Assert.Catch(() => evaluator.Evaluate(new Genome[] { null }));
                }
            }
            finally { SceneManager.activeSceneChanged -= onChange; }

            Assert.AreEqual(simulationMode, Physics.simulationMode);
            Assert.AreEqual(active, SceneManager.GetActiveScene());
            Assert.AreEqual(0, changes, "active scene changes");
            Assert.AreEqual(simBefore, Snapshot(sim));
            Assert.AreEqual(fitnessBefore, Snapshot(fitness));
            for (int i = 0; i < genomes.Count; i++)
            {
                CollectionAssert.AreEqual(body[i], genomes[i].GetBodyGenes());
                CollectionAssert.AreEqual(controller[i], genomes[i].GetControllerGenes());
            }

            Audit5.AssertSame(expected, actual, "simulation mode " + simulationMode);
        }

        [Test]
        public void Build_PutsTheCreatureInTheGivenOrTheActiveScene()
        {
            var active = SceneManager.GetActiveScene();
            var scene = SceneManager.CreateScene("audit5-build", new CreateSceneParameters(LocalPhysicsMode.Physics3D));
            var sim = new SimSettings();
            var given = CreatureBuilder.Build(GenomeFactory.Reference(), sim, new Vector3(1f, 0f, 2f), scene);
            var usual = CreatureBuilder.Build(GenomeFactory.Reference(), sim, new Vector3(1f, 0f, 2f));
            try
            {
                Assert.AreEqual(9, given.Parts.Count);
                foreach (var part in given.Parts) Assert.AreEqual(scene, part.gameObject.scene);
                foreach (var part in usual.Parts) Assert.AreEqual(active, part.gameObject.scene);
                Assert.AreEqual(active, SceneManager.GetActiveScene());
                for (int i = 0; i < 9; i++)
                    Assert.AreEqual(usual.Parts[i].transform.position, given.Parts[i].transform.position);

                float height = given.Position.y;
                scene.GetPhysicsScene().Simulate(0.02f);
                Assert.Less(given.Position.y, height, "it falls in its own physics scene");
                Assert.AreEqual(height, usual.Position.y);
            }
            finally
            {
                given.Destroy();
                usual.Destroy();
                SceneManager.UnloadSceneAsync(scene);
            }
        }
    }
}
