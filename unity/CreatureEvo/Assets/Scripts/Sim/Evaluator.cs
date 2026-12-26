using System;
using System.Collections.Generic;
using Evo.Core.Config;
using Evo.Core.Fitness;
using Evo.Core.Genomes;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Evo.Sim
{
    // Play mode or a player only: Unity cannot create scenes at run time in edit mode.
    public sealed class Evaluator : IDisposable
    {
        private const float GroundThickness = 1f;

        // A disposed scene is still loaded until the frame ends, so its name stays taken.
        private static int _sceneCounter;

        private readonly SimSettings _sim;
        private readonly FitnessSettings _fitness;
        // One shared by all lanes, or one per creature of a group.
        private readonly Scene[] _scenes;
        private readonly float[] _heights = new float[QuadrupedTemplate.PartCount];

        public Evaluator(SimSettings sim, FitnessSettings fitness)
        {
            _sim = sim;
            _fitness = fitness;
            _scenes = new Scene[sim.Placement == Placement.Scenes ? sim.GroupSize : 1];
            for (int i = 0; i < _scenes.Length; i++)
            {
                _scenes[i] = SceneManager.CreateScene($"Evaluator{++_sceneCounter}",
                    new CreateSceneParameters(LocalPhysicsMode.Physics3D));
                AddGround(_scenes[i]);
            }
        }

        // One measurement per genome, in the same order.
        // afterStep: called after each physics step with every creature that was measured in it
        // and the number of steps taken.
        public Measurement[] Evaluate(IReadOnlyList<Genome> genomes, Action<Creature, int> afterStep = null)
        {
            var results = new Measurement[genomes.Count];
            for (int first = 0; first < results.Length; first += _sim.GroupSize)
                EvaluateGroup(genomes, first, results, afterStep);
            return results;
        }

        public void Dispose()
        {
            foreach (Scene scene in _scenes)
                // An earlier Dispose or a scene change may already have unloaded it.
                if (scene.IsValid())
                    SceneManager.UnloadSceneAsync(scene);
        }

        private void AddGround(Scene scene)
        {
            var ground = new GameObject("Ground");
            SceneManager.MoveGameObjectToScene(ground, scene);
            // Top face at y = 0. Centred on z = 0 whatever the group size, or a lane's result would depend on it.
            ground.transform.position = new Vector3(0f, -GroundThickness / 2f, 0f);
            int lanes = _sim.Placement == Placement.Scenes ? 1 : _sim.GroupSize;
            double halfLength = (lanes - 1) * _sim.LaneSpacing + _sim.GroundMargin;
            ground.AddComponent<BoxCollider>().size = new Vector3(
                (float)(2 * _sim.GroundMargin), GroundThickness, (float)(2 * halfLength));
        }

        private void EvaluateGroup(IReadOnlyList<Genome> genomes, int first, Measurement[] results,
            Action<Creature, int> afterStep)
        {
            int count = Math.Min(_sim.GroupSize, results.Length - first);
            // A finished creature is destroyed at once and its slot set to null.
            var creatures = new Creature[count];
            var trackers = new FitnessTracker[count];
            bool separate = _sim.Placement == Placement.Scenes;
            try
            {
                for (int i = 0; i < count; i++)
                {
                    var origin = new Vector3(0f, 0f, separate ? 0f : (float)(i * _sim.LaneSpacing));
                    creatures[i] = CreatureBuilder.Build(genomes[first + i], _sim, origin, _scenes[separate ? i : 0]);
                    trackers[i] = new FitnessTracker(_fitness, _sim.TimeStep);
                }

                int running = count;
                for (int n = 0; running > 0; n++)
                {
                    foreach (Creature creature in creatures)
                        creature?.Drive(n * _sim.TimeStep);
                    for (int s = 0; s < Math.Min(_scenes.Length, count); s++)
                    {
                        // A separate scene whose creature has finished has nothing left to move.
                        if (!separate || creatures[s] != null)
                            _scenes[s].GetPhysicsScene().Simulate((float)_sim.TimeStep);
                    }

                    for (int i = 0; i < count; i++)
                    {
                        Creature creature = creatures[i];
                        if (creature == null)
                            continue;

                        FitnessTracker tracker = trackers[i];
                        if (creature.Unstable)
                        {
                            tracker.MarkInvalid();
                        }
                        else
                        {
                            Vector3 position = creature.Position;
                            creature.ReadHeights(_heights);
                            tracker.Step(position.x, position.z, creature.Tilt, creature.Airborne,
                                creature.SlipSpeed, _heights);
                            afterStep?.Invoke(creature, n + 1);
                        }

                        if (!tracker.Done)
                            continue;

                        results[first + i] = tracker.Finish();
                        creature.Destroy();
                        creatures[i] = null;
                        running--;
                    }
                }
            }
            finally
            {
                foreach (Creature creature in creatures)
                    creature?.Destroy();
            }
        }
    }
}
