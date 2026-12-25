using System.Collections;
using Evo.Core;
using Evo.Core.Config;
using Evo.Core.Genomes;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Evo.Sim.Tests
{
    public class CreatureBuilderTests : PhysicsTestBase
    {
        [Test]
        public void Reference_parts_follow_the_genome_tree_and_masses()
        {
            Genome genome = GenomeFactory.Reference();
            Creature creature = Build(genome);

            Assert.AreEqual(9, creature.Parts.Count);
            Assert.IsTrue(creature.Parts[0].isRoot);
            float total = creature.Parts[0].mass;
            Assert.AreEqual(18f, total, 1e-4f);
            for (int i = 1; i < creature.Parts.Count; i++)
            {
                Assert.AreSame(creature.Parts[genome.Parts[i].Parent].transform, creature.Parts[i].transform.parent);
                total += creature.Parts[i].mass;
            }

            for (int leg = 0; leg < QuadrupedTemplate.LegCount; leg++)
            {
                Assert.AreEqual(1.6f, creature.Parts[QuadrupedTemplate.UpperPart(leg)].mass, 1e-4f);
                Assert.AreEqual(0.9f, creature.Parts[QuadrupedTemplate.LowerPart(leg)].mass, 1e-4f);
            }

            Assert.AreEqual(28f, total, 1e-3f);
        }

        [Test]
        public void No_part_may_fall_asleep()
        {
            foreach (ArticulationBody part in Build(GenomeFactory.Reference()).Parts)
                Assert.AreEqual(0f, part.sleepThreshold, part.name);
        }

        [Test]
        public void Reference_stands_above_the_ground_with_hips_under_the_torso()
        {
            Creature creature = Build(GenomeFactory.Reference());

            Assert.AreEqual(0.585f, creature.Parts[0].transform.position.y, 1e-4f);
            ArticulationBody upper = creature.Parts[QuadrupedTemplate.UpperPart(0)];
            Vector3 hip = upper.transform.TransformPoint(upper.anchorPosition);
            Assert.AreEqual(0.16f, hip.x, 1e-4f);
            Assert.AreEqual(0.51f, hip.y, 1e-4f);
            Assert.AreEqual(0.12f, hip.z, 1e-4f);
        }

        [Test]
        public void Random_creatures_start_just_above_the_ground_and_under_one_metre()
        {
            var rng = new Rng(1);
            for (int n = 0; n < 50; n++)
            {
                Creature creature = Build(GenomeFactory.Random(ControllerKind.Sine, 0, rng));

                float min = float.MaxValue;
                float max = float.MinValue;
                foreach (ArticulationBody part in creature.Parts)
                {
                    Bounds bounds = part.GetComponent<BoxCollider>().bounds;
                    min = Mathf.Min(min, bounds.min.y);
                    max = Mathf.Max(max, bounds.max.y);
                }

                Assert.AreEqual(0.01f, min, 1e-4f, $"genome {n}");
                Assert.LessOrEqual(max - min, 1f + 1e-4f, $"genome {n}");
                creature.Destroy();
            }
        }

        [Test]
        public void Drives_carry_the_joint_limit_and_settings()
        {
            Creature creature = Build(GenomeFactory.Reference());

            for (int i = 1; i < creature.Parts.Count; i++)
            {
                ArticulationDrive drive = creature.Parts[i].xDrive;
                Assert.AreEqual(ArticulationDofLock.LimitedMotion, creature.Parts[i].twistLock);
                Assert.AreEqual(-44.98f, drive.lowerLimit, 0.01f);
                Assert.AreEqual(44.98f, drive.upperLimit, 0.01f);
                Assert.AreEqual(1000f, drive.stiffness);
                Assert.AreEqual(100f, drive.damping);
                Assert.AreEqual(200f, drive.forceLimit);
                Assert.AreEqual(0f, drive.target);
            }
        }

        [Test]
        public void Origin_shifts_every_part_equally()
        {
            var origin = new Vector3(5f, 0f, 40f);
            Creature atZero = Build(GenomeFactory.Reference());
            Creature shifted = Build(GenomeFactory.Reference(), origin);

            for (int i = 0; i < atZero.Parts.Count; i++)
            {
                Vector3 delta = shifted.Parts[i].transform.position - atZero.Parts[i].transform.position;
                Assert.Less((delta - origin).magnitude, 1e-4f, $"part {i}");
            }
        }

        [Test]
        public void Overlapping_legs_do_not_push_each_other()
        {
            Genome genome = GenomeFactory.Reference();
            float[] body = genome.GetBodyGenes();
            for (int leg = 0; leg < QuadrupedTemplate.LegCount; leg++)
            {
                // Torso size takes three genes, then eight per leg starting with AnchorU, AnchorV.
                body[3 + 8 * leg] = leg < 2 ? 0.05f : -0.05f;
                body[4 + 8 * leg] = 0f;
            }

            genome.SetBodyGenes(body);
            Creature creature = Build(genome);
            creature.Parts[0].immovable = true;

            Simulate(50);

            for (int i = 1; i < creature.Parts.Count; i++)
                Assert.Less(Mathf.Abs(creature.Parts[i].jointPosition[0]), 0.01f, $"part {i}");
        }

        [Test]
        public void Destroy_removes_the_creature_from_physics_in_the_same_frame()
        {
            Creature creature = Build(GenomeFactory.Reference());
            var centre = new Vector3(0f, 0.5f, 0f);
            int mask = 1 << CreatureBuilder.CreatureLayer;
            Assert.IsTrue(Physics.CheckBox(centre, Vector3.one, Quaternion.identity, mask));

            creature.Destroy();

            Assert.IsFalse(Physics.CheckBox(centre, Vector3.one, Quaternion.identity, mask));
        }

        [Test]
        public void Solver_iterations_reach_the_whole_body_and_leave_the_project_default()
        {
            int projectDefault = Physics.defaultSolverIterations;
            Creature creature = CreatureBuilder.Build(GenomeFactory.Reference(),
                new SimSettings { SolverIterations = 30 }, Vector3.up);
            try
            {
                Assert.AreEqual(30, creature.Parts[0].solverIterations);
                Assert.AreEqual(30, creature.Parts[creature.Parts.Count - 1].solverIterations);
                Assert.AreEqual(projectDefault, Physics.defaultSolverIterations);
            }
            finally
            {
                creature.Destroy();
            }
        }

        [Test]
        public void Given_a_local_scene_the_creature_lives_only_there()
        {
            Scene scene = SceneManager.CreateScene("BuilderTest",
                new CreateSceneParameters(LocalPhysicsMode.Physics3D));
            Creature creature = null;
            try
            {
                creature = CreatureBuilder.Build(GenomeFactory.Reference(), new SimSettings(), Vector3.up, scene);
                Assert.AreEqual(scene, creature.Parts[0].gameObject.scene);
                float height = creature.Position.y;

                Simulate(10);
                Assert.AreEqual(height, creature.Position.y);

                for (int i = 0; i < 10; i++)
                    scene.GetPhysicsScene().Simulate(0.02f);
                Assert.Less(creature.Position.y, height);
            }
            finally
            {
                creature?.Destroy();
                SceneManager.UnloadSceneAsync(scene);
            }
        }

        [UnityTest]
        public IEnumerator Given_an_unloaded_scene_building_fails_and_leaves_nothing()
        {
            Scene scene = SceneManager.CreateScene("UnloadedBuilderTest",
                new CreateSceneParameters(LocalPhysicsMode.Physics3D));
            SceneManager.UnloadSceneAsync(scene);
            for (int frame = 0; frame < 10; frame++)
                yield return null;
            int before = SceneManager.GetActiveScene().rootCount;

            Assert.Catch(() => CreatureBuilder.Build(GenomeFactory.Reference(), new SimSettings(), Vector3.zero, scene));

            Assert.AreEqual(before, SceneManager.GetActiveScene().rootCount);
        }
    }
}
