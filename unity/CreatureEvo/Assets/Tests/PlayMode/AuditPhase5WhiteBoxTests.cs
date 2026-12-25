using System;
using System.Collections.Generic;
using System.Linq;
using Evo.Core.Config;
using Evo.Core.Fitness;
using Evo.Core.Genomes;
using NUnit.Framework;
using Unity.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Evo.Sim.Tests
{
    public class AuditPhase5WhiteBoxTests
    {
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
            // A leftover of a failing test must not disturb the next one.
            foreach (var scene in Audit5.OpenScenes().Where(s => s.isLoaded))
                foreach (var o in scene.GetRootGameObjects())
                    if (o.name == "Creature") UnityEngine.Object.DestroyImmediate(o);
            Physics.simulationMode = mode;
        }

        private static void AssertOnlyGround(IEnumerable<Scene> scenes)
        {
            Assert.AreEqual(0, Audit5.BodyCount(), "bodies left");
            foreach (var scene in scenes)
                Assert.AreEqual(1, scene.rootCount,
                    "left in the scene: " + string.Join(", ", scene.GetRootGameObjects().Select(o => o.name)));
        }

        // The genome is only found to be unusable after the builder has created its objects.
        [Test]
        public void BuildThrowsHalfway_NoCreatureIsLeft([Values] Placement placement, [Values] bool missingPart)
        {
            var good = GenomeFactory.Reference();
            var parts = good.Parts.ToList();
            if (missingPart) parts[8] = null;
            var bad = new Genome(parts, missingPart ? good.Controller : null);
            using (var evaluator = Audit5.Create(Audit5.Sim(placement, 2), Audit5.Fit(0.4, 0), out var scenes))
            {
                Assert.Catch(() => evaluator.Evaluate(new[] { good, bad }));

                AssertOnlyGround(scenes);
            }
        }

        [Test]
        public void SimulatingThrows_ExceptionReachesCallerAndNoCreatureIsLeft([Values] Placement placement)
        {
            var genomes = Enumerable.Range(0, 3).Select(i => Audit5.Neural(1100 + (ulong)i)).ToList();
            // The controller reads the genome while it runs, so a part removed during the run makes Drive throw.
            var parts = (PartGene[])genomes[1].Parts;
            var removed = parts[8];
            using (var evaluator = Audit5.Create(Audit5.Sim(placement, 3), Audit5.Fit(0.4, 0), out var scenes))
            {
                foreach (var ground in scenes.SelectMany(Audit5.Grounds)) ground.providesContacts = true;
                var expected = evaluator.Evaluate(genomes);
                int bodies = 0;
                void Break(PhysicsScene physics, NativeArray<ContactPairHeader>.ReadOnly headers)
                {
                    if (parts[8] == null) return;
                    parts[8] = null;
                    bodies = Audit5.BodyCount();
                }

                Physics.ContactEvent += Break;
                Exception caught = null;
                try { evaluator.Evaluate(genomes); }
                catch (Exception e) { caught = e; }
                finally
                {
                    Physics.ContactEvent -= Break;
                    parts[8] = removed;
                }

                Assert.AreEqual(27, bodies, "the fault must appear while all three creatures run");
                Assert.IsInstanceOf<NullReferenceException>(caught);
                AssertOnlyGround(scenes);
                Audit5.AssertSame(expected, evaluator.Evaluate(genomes), "after the exception");
            }
        }
    }
}
