using System.Collections.Generic;
using Evo.Core;
using Evo.Core.Config;
using Evo.Core.Genomes;
using NUnit.Framework;
using UnityEngine;

namespace Evo.Sim.Tests
{
    /// Shared scene for the phase 4 audit: scripted physics and a ground whose top face is y = 0.
    public abstract class AuditPhase4SceneTests
    {
        protected const float Step = 0.02f;

        private readonly List<GameObject> objects = new List<GameObject>();
        private SimulationMode savedMode;
        private Vector3 savedGravity;

        [SetUp]
        public void SetUpScene()
        {
            savedMode = Physics.simulationMode;
            savedGravity = Physics.gravity;
            Physics.simulationMode = SimulationMode.Script;
            Physics.gravity = new Vector3(0f, -9.81f, 0f);

            var ground = new GameObject("AuditGround");
            var box = ground.AddComponent<BoxCollider>();
            box.size = new Vector3(400f, 1f, 400f);
            box.center = new Vector3(0f, -0.5f, 0f);
            objects.Add(ground);
        }

        [TearDown]
        public void TearDownScene()
        {
            foreach (GameObject item in objects)
            {
                if (item != null)
                {
                    Object.DestroyImmediate(item);
                }
            }
            objects.Clear();
            Physics.gravity = savedGravity;
            Physics.simulationMode = savedMode;
        }

        protected static SimSettings Settings()
        {
            return new SimSettings
            {
                Stiffness = 1000, Damping = 100, ForceLimit = 200, TimeStep = 0.02, MaxSpeed = 50, LaneSpacing = 20,
            };
        }

        protected static Genome RandomGenome(ControllerKind kind, ulong seed)
        {
            return GenomeFactory.Random(kind, kind == ControllerKind.Sine ? 0 : 16, new Rng(seed));
        }

        /// The reference body with every joint target fixed at 0.
        protected static Genome StillGenome()
        {
            Genome genome = GenomeFactory.Reference();
            for (int i = 1; i < 9; i++)
            {
                genome.Parts[i].Amplitude = 0f;
                genome.Parts[i].Phase = 0f;
                genome.Parts[i].Offset = 0f;
            }
            return genome;
        }

        protected Creature Build(Genome genome, Vector3 origin, SimSettings settings = null)
        {
            Creature creature = CreatureBuilder.Build(genome, settings ?? Settings(), origin);
            objects.Add(creature.Parts[0].gameObject);
            return creature;
        }

        protected static void Weightless(Creature creature)
        {
            foreach (ArticulationBody part in creature.Parts)
            {
                part.useGravity = false;
            }
        }

        protected static Vector3 Centre(ArticulationBody part)
        {
            return part.transform.TransformPoint(part.GetComponent<BoxCollider>().center);
        }

        protected static float[] Sensors(Creature creature)
        {
            var sensors = new float[18];
            creature.ReadSensors(sensors);
            return sensors;
        }

        protected static void AssertVector(Vector3 expected, Vector3 actual, float tolerance, string what)
        {
            Assert.That(actual.x, Is.EqualTo(expected.x).Within(tolerance), what + ".x");
            Assert.That(actual.y, Is.EqualTo(expected.y).Within(tolerance), what + ".y");
            Assert.That(actual.z, Is.EqualTo(expected.z).Within(tolerance), what + ".z");
        }
    }
}
