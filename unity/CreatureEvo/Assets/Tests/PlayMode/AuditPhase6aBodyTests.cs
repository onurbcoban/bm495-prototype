using System.Collections.Generic;
using Evo.Core;
using Evo.Core.Config;
using Evo.Core.Fitness;
using Evo.Core.Genomes;
using NUnit.Framework;
using UnityEngine;

namespace Evo.Sim.Tests
{
    // Expected values come from the phase 6a specification, section 1.
    public class AuditPhase6aBodyTests
    {
        SimulationMode _mode;
        int _defaultIterations;

        [SetUp]
        public void SetUp()
        {
            _mode = Physics.simulationMode;
            _defaultIterations = Physics.defaultSolverIterations;
            Physics.simulationMode = SimulationMode.Script;
        }

        [TearDown]
        public void TearDown()
        {
            Physics.simulationMode = _mode;
            Physics.defaultSolverIterations = _defaultIterations;
        }

        static IEnumerable<Genome> Genomes()
        {
            yield return GenomeFactory.Reference();
            yield return GenomeFactory.Random(ControllerKind.Sine, 0, new Rng(5));
            yield return GenomeFactory.Random(ControllerKind.NeuralNet, 16, new Rng(6));
        }

        [Test]
        public void NoBodyOfACreatureCanFallAsleep()
        {
            foreach (Genome genome in Genomes())
            {
                Creature creature = CreatureBuilder.Build(genome, new SimSettings(), Vector3.zero);
                Assert.That(creature.Parts.Count, Is.EqualTo(9));
                foreach (ArticulationBody body in creature.Parts)
                    Assert.That(body.sleepThreshold, Is.EqualTo(0f), body.name);
                creature.Destroy();
            }
        }

        [TestCase(1)]
        [TestCase(6)]
        [TestCase(37)]
        [TestCase(255)]
        public void SolverIterationsReachTheWholeArticulation(int iterations)
        {
            Physics.defaultSolverIterations = 11;
            Creature creature = CreatureBuilder.Build(
                GenomeFactory.Reference(), new SimSettings { SolverIterations = iterations }, Vector3.zero);
            foreach (ArticulationBody body in creature.Parts)
                Assert.That(body.solverIterations, Is.EqualTo(iterations), body.name);
            Assert.That(Physics.defaultSolverIterations, Is.EqualTo(11));
            creature.Destroy();
        }

        static Measurement Walk(int iterations)
        {
            var sim = new SimSettings { SolverIterations = iterations, Placement = Placement.Scenes };
            var fitness = new FitnessSettings { Duration = 3, Warmup = 0.5, EarlyStop = false };
            using (var evaluator = new Evaluator(sim, fitness))
                return evaluator.Evaluate(new[] { GenomeFactory.Reference() })[0];
        }

        [Test]
        public void ProjectWideIterationsDoNotInfluenceACreature()
        {
            Physics.defaultSolverIterations = 6;
            Measurement a = Walk(12);
            Physics.defaultSolverIterations = 60;
            Measurement b = Walk(12);
            Assert.That(b.Dx, Is.EqualTo(a.Dx));
            Assert.That(b.Horizontal, Is.EqualTo(a.Horizontal));
        }

        [Test]
        public void TheIterationSettingInfluencesTheSimulation()
        {
            Assert.That(Walk(60).Dx, Is.Not.EqualTo(Walk(1).Dx));
        }
    }
}
