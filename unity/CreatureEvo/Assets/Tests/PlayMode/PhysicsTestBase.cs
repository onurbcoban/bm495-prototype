using System.Collections.Generic;
using Evo.Core.Config;
using Evo.Core.Genomes;
using NUnit.Framework;
using UnityEngine;

namespace Evo.Sim.Tests
{
    public abstract class PhysicsTestBase
    {
        private readonly List<Creature> _creatures = new List<Creature>();
        private SimulationMode _previousMode;
        private GameObject _ground;

        [SetUp]
        public void SetUpPhysics()
        {
            _previousMode = Physics.simulationMode;
            Physics.simulationMode = SimulationMode.Script;

            // Top face at y = 0.
            _ground = new GameObject("Ground");
            _ground.transform.position = new Vector3(0f, -0.5f, 0f);
            _ground.AddComponent<BoxCollider>().size = new Vector3(200f, 1f, 4200f);
        }

        [TearDown]
        public void TearDownPhysics()
        {
            foreach (Creature creature in _creatures)
                creature.Destroy();
            _creatures.Clear();
            Object.DestroyImmediate(_ground);
            Physics.simulationMode = _previousMode;
        }

        protected Creature Build(Genome genome, Vector3 origin = default)
        {
            Creature creature = CreatureBuilder.Build(genome, new SimSettings(), origin);
            _creatures.Add(creature);
            return creature;
        }

        protected static void Simulate(int steps)
        {
            for (int i = 0; i < steps; i++)
                Physics.Simulate(0.02f);
        }
    }
}
