using System;
using System.Collections.Generic;
using System.IO;
using Evo.Core.Config;
using Evo.Core.Genomes;
using Evo.Sim;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace Evo.Runner
{
    // Draws one creature from the side and writes the pictures as PNG files.
    internal sealed class FrameRecorder : IDisposable
    {
        private const int Width = 1280, Height = 720, FrameRate = 25, Samples = 4;

        private const float FieldOfView = 35f;
        // The camera sits at this height and distance and looks at a point above the ground under the torso.
        private const float CameraHeight = 1.1f, CameraDistance = 2.6f, LookHeight = 0.4f;

        // Far more than a creature covers in one evaluation. One checker square is 1 m.
        private const float GroundSize = 400f;
        private const float StartLineWidth = 0.04f, StartLineHeight = 0.002f;

        // Short, so that the shadow under a small foot stays sharp.
        private const float ShadowDistance = 15f, ShadowBias = 0.01f, ShadowNormalBias = 0.1f;

        // Part of the default "Always Included Shaders", so a player has it.
        private const string ShaderName = "Legacy Shaders/Diffuse";

        private static readonly Color Sky = new Color(0.65f, 0.8f, 0.95f);
        private static readonly Color Ambient = new Color(0.4f, 0.4f, 0.4f);
        private static readonly Color LightSquare = new Color(0.75f, 0.75f, 0.72f);
        private static readonly Color DarkSquare = new Color(0.55f, 0.55f, 0.52f);
        private static readonly Color StartColor = new Color(0.9f, 0.1f, 0.1f);
        private static readonly Color TorsoColor = new Color(0.6f, 0.6f, 0.6f);
        private static readonly Color[] LegColors =
        {
            new Color(0.85f, 0.25f, 0.2f), new Color(0.2f, 0.45f, 0.85f),
            new Color(0.2f, 0.7f, 0.3f), new Color(0.95f, 0.7f, 0.1f)
        };

        private readonly string _directory;
        private readonly int _stepsPerFrame;
        private readonly List<Object> _assets = new List<Object>();
        private readonly GameObject _root = new GameObject("Replay");
        private readonly Camera _camera;
        private readonly RenderTexture _target;
        private readonly Texture2D _picture;
        private readonly AmbientMode _previousAmbientMode = RenderSettings.ambientMode;
        private readonly Color _previousAmbientLight = RenderSettings.ambientLight;
        private readonly float _previousShadowDistance = QualitySettings.shadowDistance;
        private bool _dressed;
        private int _frames;

        public FrameRecorder(SimSettings sim, string directory)
        {
            _directory = directory;
            // shortcut: playback speed is exact only when the time step divides 0.04 s; resample if it must be.
            _stepsPerFrame = Math.Max(1, (int)Math.Round(1 / (FrameRate * sim.TimeStep)));

            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = Ambient;
            QualitySettings.shadowDistance = ShadowDistance;

            _target = Own(new RenderTexture(Width, Height, 24) { antiAliasing = Samples });
            _picture = Own(new Texture2D(Width, Height, TextureFormat.RGB24, false));

            _camera = Child("Camera").AddComponent<Camera>();
            _camera.enabled = false;
            _camera.targetTexture = _target;
            _camera.fieldOfView = FieldOfView;
            _camera.clearFlags = CameraClearFlags.SolidColor;
            _camera.backgroundColor = Sky;

            var light = Child("Light").AddComponent<Light>();
            light.type = LightType.Directional;
            light.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
            light.shadows = LightShadows.Soft;
            light.shadowResolution = LightShadowResolution.VeryHigh;
            light.shadowBias = ShadowBias;
            light.shadowNormalBias = ShadowNormalBias;

            AddGround();
        }

        // For Evaluator.Evaluate.
        public void AfterStep(Creature creature, int step)
        {
            if (!_dressed)
                Dress(creature);
            if (step % _stepsPerFrame != 0)
                return;

            // The height is not followed, so that a jump shows.
            Vector3 torso = creature.Position;
            _camera.transform.position = new Vector3(torso.x, CameraHeight, torso.z - CameraDistance);
            _camera.transform.LookAt(new Vector3(torso.x, LookHeight, torso.z));
            _camera.Render();

            RenderTexture previous = RenderTexture.active;
            RenderTexture.active = _target;
            _picture.ReadPixels(new Rect(0, 0, Width, Height), 0, 0);
            RenderTexture.active = previous;
            File.WriteAllBytes(Path.Combine(_directory, $"frame_{_frames++:0000}.png"), _picture.EncodeToPNG());
        }

        public void Dispose()
        {
            _camera.targetTexture = null;
            Object.DestroyImmediate(_root);
            foreach (Object asset in _assets)
                Object.DestroyImmediate(asset);
            _assets.Clear();
            RenderSettings.ambientMode = _previousAmbientMode;
            RenderSettings.ambientLight = _previousAmbientLight;
            QualitySettings.shadowDistance = _previousShadowDistance;
        }

        // The cubes belong to the creature and are destroyed with it.
        private void Dress(Creature creature)
        {
            _dressed = true;
            var colors = new Color[QuadrupedTemplate.PartCount];
            colors[0] = TorsoColor;
            for (int leg = 0; leg < QuadrupedTemplate.LegCount; leg++)
                colors[QuadrupedTemplate.UpperPart(leg)] = colors[QuadrupedTemplate.LowerPart(leg)] = LegColors[leg];

            for (int i = 0; i < creature.Parts.Count; i++)
            {
                Transform part = creature.Parts[i].transform;
                GameObject cube = Primitive(PrimitiveType.Cube, Paint(colors[i]));
                cube.transform.SetParent(part, false);
                cube.transform.localScale = part.GetComponent<BoxCollider>().size;
            }
        }

        private void AddGround()
        {
            var checker = Own(new Texture2D(2, 2) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Repeat });
            checker.SetPixels(new[] { DarkSquare, LightSquare, LightSquare, DarkSquare });
            checker.Apply();

            Material material = Paint(Color.white);
            material.mainTexture = checker;
            // Two squares per repeat; the even size puts the square edges on whole x values.
            material.mainTextureScale = Vector2.one * (GroundSize / 2f);

            GameObject ground = Primitive(PrimitiveType.Quad, material);
            ground.transform.SetParent(_root.transform, false);
            ground.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            ground.transform.localScale = new Vector3(GroundSize, GroundSize, 1f);

            GameObject start = Primitive(PrimitiveType.Cube, Paint(StartColor));
            start.transform.SetParent(_root.transform, false);
            start.transform.position = new Vector3(0f, StartLineHeight / 2f, 0f);
            start.transform.localScale = new Vector3(StartLineWidth, StartLineHeight, GroundSize);
        }

        private static GameObject Primitive(PrimitiveType type, Material material)
        {
            GameObject primitive = GameObject.CreatePrimitive(type);
            // The pictures must not touch the physics.
            Object.DestroyImmediate(primitive.GetComponent<Collider>());
            primitive.GetComponent<MeshRenderer>().sharedMaterial = material;
            return primitive;
        }

        private Material Paint(Color color) => Own(new Material(Shader.Find(ShaderName)) { color = color });

        private GameObject Child(string name)
        {
            var child = new GameObject(name);
            child.transform.SetParent(_root.transform, false);
            return child;
        }

        private T Own<T>(T asset) where T : Object
        {
            _assets.Add(asset);
            return asset;
        }
    }
}
