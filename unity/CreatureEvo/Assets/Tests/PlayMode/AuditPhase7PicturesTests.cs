using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Evo.Core.Config;
using Evo.Core.Genomes;
using Evo.Core.IO;
using Evo.Runner;
using NUnit.Framework;
using UnityEngine;

namespace Evo.Sim.Tests
{
    // Looks at the replay's scene from Unity's own render callback, and at the pictures it wrote.
    public class AuditPhase7PicturesTests
    {
        private sealed class Shot
        {
            public Vector3 Camera, Right, Torso;
            public Func<Vector3, Vector2> Project;
        }

        private sealed class Part
        {
            public int Leg; // -1 for the torso
            public Vector3 ColliderSize, ColliderCentre, VisualSize;
            public Quaternion ColliderRotation, VisualRotation;
            public Color Colour;
            public bool HasVisual;
        }

        private string _root, _config, _genome;
        private readonly List<Shot> _shots = new List<Shot>();
        private readonly List<Part> _parts = new List<Part>();
        private int _collidersInReplay = -1;
        private Vector2Int _target;

        [OneTimeSetUp]
        public void ReplayOnce()
        {
            _root = Path.Combine(Path.GetTempPath(), "audit7p-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_root);
            const string config = "{\"id\": \"audit7p\", \"seed\": 1, \"generations\": 1, \"population_size\": 40, " +
                "\"early_stop\": {\"enabled\": false}, \"fitness\": {\"duration\": 4, \"warmup\": 0.5}}";
            string run = ExperimentRunner.Run(config, Path.Combine(_root, "out"));
            string genome = File.ReadAllText(Path.Combine(run, "best", "gen_0000.json"));
            _config = config;
            _genome = genome;

            Camera.onPostRender += Look;
            try
            {
                Replay.Run(genome, config, Path.Combine(_root, "frames"));
            }
            finally
            {
                Camera.onPostRender -= Look;
            }
            Assert.AreEqual(100, _shots.Count, "one render per picture");
        }

        [OneTimeTearDown]
        public void CleanUp() => Directory.Delete(_root, true);

        private void Look(Camera camera)
        {
            ArticulationBody torso = UnityEngine.Object
                .FindObjectsByType<ArticulationBody>(FindObjectsSortMode.None).First(b => b.isRoot);
            Matrix4x4 view = camera.projectionMatrix * camera.worldToCameraMatrix;
            _shots.Add(new Shot
            {
                Camera = camera.transform.position,
                Right = camera.transform.right,
                Torso = torso.transform.position,
                Project = world =>
                {
                    Vector4 clip = view * new Vector4(world.x, world.y, world.z, 1f);
                    return clip.w <= 0
                        ? new Vector2(-1, -1)
                        : new Vector2((clip.x / clip.w + 1f) / 2f * 1280f, (clip.y / clip.w + 1f) / 2f * 720f);
                }
            });
            if (_shots.Count != 50)
                return;

            _target = new Vector2Int(camera.pixelWidth, camera.pixelHeight);
            GameObject replay = GameObject.Find("Replay");
            _collidersInReplay = replay == null ? -1 : replay.GetComponentsInChildren<Collider>(true).Length;
            Renderer[] renderers = UnityEngine.Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None);
            int leg = 0;
            Record(torso, -1, renderers);
            foreach (Transform child in torso.transform)
            {
                var upper = child.GetComponent<ArticulationBody>();
                if (upper == null)
                    continue;
                foreach (ArticulationBody body in child.GetComponentsInChildren<ArticulationBody>())
                    Record(body, leg, renderers);
                leg++;
            }
        }

        private void Record(ArticulationBody body, int leg, Renderer[] renderers)
        {
            BoxCollider box = body.GetComponentsInChildren<BoxCollider>()
                .First(c => c.attachedArticulationBody == body);
            var part = new Part
            {
                Leg = leg,
                ColliderSize = Vector3.Scale(box.size, box.transform.lossyScale),
                ColliderCentre = box.transform.TransformPoint(box.center),
                ColliderRotation = box.transform.rotation
            };
            Renderer visual = renderers.OrderBy(r => (r.bounds.center - part.ColliderCentre).sqrMagnitude).First();
            part.HasVisual = (visual.bounds.center - part.ColliderCentre).magnitude < 1e-3f;
            part.VisualSize = Vector3.Scale(
                visual.GetComponent<MeshFilter>().sharedMesh.bounds.size, visual.transform.lossyScale);
            part.VisualRotation = visual.transform.rotation;
            part.Colour = visual.sharedMaterial.color;
            _parts.Add(part);
        }

        private Texture2D Picture(int index)
        {
            var texture = new Texture2D(2, 2);
            texture.LoadImage(File.ReadAllBytes(Path.Combine(_root, "frames", $"frame_{index:0000}.png")));
            return texture;
        }

        [Test]
        public void TheCameraLooksFromTheSideWithPlusXToTheRight()
        {
            Assert.AreEqual(new Vector2Int(1280, 720), _target);
            foreach (Shot shot in _shots)
            {
                Assert.Greater(shot.Right.x, 0.99f);
                Vector2 near = shot.Project(shot.Torso), ahead = shot.Project(shot.Torso + Vector3.right);
                Assert.Greater(ahead.x, near.x + 50f);
                Assert.That(near.x, Is.InRange(0f, 1280f));
                Assert.That(near.y, Is.InRange(0f, 720f));
            }
        }

        // Picture i shows the pose after step 2 (i + 1), taken from a separate evaluation of the same genome.
        [Test]
        public void EveryPictureShowsThePoseOfItsOwnStep()
        {
            ExperimentConfig config = ConfigLoader.Parse(_config);
            var expected = new List<Vector3>();
            using (var evaluator = new Evaluator(config.Sim, config.Fitness))
                evaluator.Evaluate(new[] { GenomeFile.FromJson(_genome) }, (creature, step) =>
                {
                    if (step % 2 == 0)
                        expected.Add(creature.Parts[0].transform.position);
                });

            Assert.AreEqual(expected.Count, _shots.Count);
            for (int i = 0; i < expected.Count; i++)
            {
                Assert.AreEqual(expected[i].x, _shots[i].Torso.x, $"picture {i}");
                Assert.AreEqual(expected[i].y, _shots[i].Torso.y, $"picture {i}");
                Assert.AreEqual(expected[i].z, _shots[i].Torso.z, $"picture {i}");
            }
        }

        [Test]
        public void TheCameraFollowsTheTorsoInXAndZButNotItsHeight()
        {
            Assert.Greater(_shots.Max(s => s.Torso.x) - _shots.Min(s => s.Torso.x), 0.01f, "setup: must move");
            Assert.Greater(_shots.Max(s => s.Torso.y) - _shots.Min(s => s.Torso.y), 0.001f, "setup: must bob");
            foreach (Shot shot in _shots)
            {
                Assert.AreEqual(_shots[0].Camera.x - _shots[0].Torso.x, shot.Camera.x - shot.Torso.x, 1e-4f);
                Assert.AreEqual(_shots[0].Camera.z - _shots[0].Torso.z, shot.Camera.z - shot.Torso.z, 1e-4f);
                Assert.AreEqual(_shots[0].Camera.y, shot.Camera.y);
            }
        }

        [Test]
        public void EveryPartIsDrawnAsACubeOfItsColliderSize()
        {
            Assert.AreEqual(9, _parts.Count);
            foreach (Part part in _parts)
            {
                Assert.IsTrue(part.HasVisual, "no visual at a collider's centre");
                Assert.AreEqual(0f, (part.ColliderSize - part.VisualSize).magnitude, 1e-5f);
                Assert.Less(Quaternion.Angle(part.ColliderRotation, part.VisualRotation), 0.1f);
            }
        }

        [Test]
        public void TheTorsoIsGreyAndEveryLegHasItsOwnColour()
        {
            Color torso = _parts.Single(p => p.Leg == -1).Colour;
            Assert.Less(Mathf.Max(torso.r, torso.g, torso.b) - Mathf.Min(torso.r, torso.g, torso.b), 0.05f);

            var legs = _parts.Where(p => p.Leg >= 0).GroupBy(p => p.Leg).ToList();
            Assert.AreEqual(4, legs.Count);
            foreach (var leg in legs)
                Assert.AreEqual(1, leg.Select(p => p.Colour).Distinct().Count(), "one leg, one colour");
            Assert.AreEqual(4, legs.Select(l => l.First().Colour).Distinct().Count());
            Assert.IsFalse(legs.Any(l => l.First().Colour == torso));
        }

        [Test]
        public void TheVisualsHaveNoColliders() => Assert.AreEqual(0, _collidersInReplay);

        // Between x = k and k + 1 one colour, the neighbours another one, on several rows of the board.
        [Test]
        public void TheGroundIsACheckerboardWithEdgesOnWholeX()
        {
            Shot shot = _shots[0];
            Texture2D picture = Picture(0);
            int rows = 0;
            foreach (float z in new[] { -1.8f, -1.4f, -0.9f, 1.3f, 1.7f, 2.3f, 2.7f })
            {
                float At(float x)
                {
                    Vector2 pixel = shot.Project(new Vector3(x, 0f, shot.Torso.z + z));
                    if (pixel.x < 2 || pixel.x > 1277 || pixel.y < 2 || pixel.y > 717)
                        return float.NaN;
                    return picture.GetPixel((int)pixel.x, (int)pixel.y).grayscale;
                }

                var cells = new List<(int K, float Left, float Right)>();
                for (int k = -4; k < 4; k++)
                {
                    // Behind the creature these two squares are hidden by its body.
                    if (z > 0 && (k == -1 || k == 0))
                        continue;
                    float left = At(k + 0.08f), right = At(k + 0.92f);
                    if (!float.IsNaN(left) && !float.IsNaN(right))
                        cells.Add((k, left, right));
                }
                if (cells.Count < 2)
                    continue;
                rows++;
                foreach (var cell in cells)
                    Assert.AreEqual(cell.Left, cell.Right, 0.02f, $"z {z}, square {cell.K} has one colour");
                for (int i = 1; i < cells.Count; i++)
                    if (cells[i].K == cells[i - 1].K + 1)
                        Assert.Greater(Mathf.Abs(cells[i].Left - cells[i - 1].Right), 0.04f,
                            $"z {z}, squares {cells[i - 1].K} and {cells[i].K} differ");
            }
            UnityEngine.Object.Destroy(picture);
            Assert.GreaterOrEqual(rows, 2, "too little ground in view for this test");
        }

        [Test]
        public void AThinLineMarksTheStart()
        {
            Shot shot = _shots[0];
            Texture2D picture = Picture(0);
            int found = 0, seen = 0;
            // In front of the creature; behind it the body hides the line.
            foreach (float z in new[] { -1.4f, -1.2f, -1f, -0.8f })
            {
                Vector3 row = new Vector3(0f, 0f, shot.Torso.z + z);
                Vector2 line = shot.Project(row);
                if (line.x < 2 || line.x > 1277 || line.y < 2 || line.y > 717)
                    continue;
                seen++;
                Color At(float x)
                {
                    Vector2 p = shot.Project(row + Vector3.right * x);
                    return picture.GetPixel((int)p.x, (int)p.y);
                }
                float Distance(Color a, Color b) =>
                    Mathf.Abs(a.r - b.r) + Mathf.Abs(a.g - b.g) + Mathf.Abs(a.b - b.b);
                Color centre = At(0f);
                if (Distance(centre, At(-0.2f)) > 0.1f && Distance(centre, At(0.2f)) > 0.1f)
                    found++;
            }
            UnityEngine.Object.Destroy(picture);
            Assert.Greater(seen, 0, "the start is not in view");
            Assert.AreEqual(seen, found);
        }
    }
}
