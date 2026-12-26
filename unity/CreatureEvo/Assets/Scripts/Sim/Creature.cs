using System;
using System.Collections.Generic;
using Evo.Core.Config;
using Evo.Core.Controllers;
using Evo.Core.Genomes;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Evo.Sim
{
    public sealed class Creature
    {
        private readonly ArticulationBody[] _parts;
        private readonly BoxCollider[] _colliders;
        private readonly float[] _jointLimits = new float[QuadrupedTemplate.JointCount];
        private readonly IController _controller;
        private readonly float _maxSpeed;
        private readonly float[] _sensors = new float[QuadrupedTemplate.SensorCount];
        private readonly float[] _targets = new float[QuadrupedTemplate.JointCount];

        // Indexed by part id; 0 is the torso.
        public IReadOnlyList<ArticulationBody> Parts => _parts;

        // Torso centre.
        public Vector3 Position => _parts[0].transform.position;

        // Radians between the torso's up and the world's up.
        public double Tilt => Vector3.Angle(_parts[0].transform.up, Vector3.up) * Mathf.Deg2Rad;

        public bool Airborne
        {
            get
            {
                for (int i = 0; i < _colliders.Length; i++)
                    if (TouchesGround(i))
                        return false;
                return true;
            }
        }

        // Sum of the horizontal speeds of the lowest points of the parts below GroundedHeight, m/s.
        public double SlipSpeed
        {
            get
            {
                double sum = 0;
                for (int i = 0; i < _parts.Length; i++)
                {
                    Vector3 lowest = LowestPoint(i);
                    if (lowest.y >= QuadrupedTemplate.GroundedHeight)
                        continue;
                    Vector3 velocity = _parts[i].GetPointVelocity(lowest);
                    sum += new Vector2(velocity.x, velocity.z).magnitude;
                }

                return sum;
            }
        }

        public bool Unstable
        {
            get
            {
                foreach (ArticulationBody part in _parts)
                {
                    Vector3 position = part.transform.position;
                    // Negated so that a NaN speed, which fails every comparison, counts as unstable.
                    if (!float.IsFinite(position.x) || !float.IsFinite(position.y) || !float.IsFinite(position.z)
                        || !(part.linearVelocity.magnitude <= _maxSpeed))
                        return true;
                }

                return false;
            }
        }

        internal Creature(Genome genome, ArticulationBody[] parts, SimSettings settings)
        {
            _parts = parts;
            _colliders = new BoxCollider[parts.Length];
            for (int i = 0; i < parts.Length; i++)
                _colliders[i] = parts[i].GetComponent<BoxCollider>();
            for (int joint = 0; joint < _jointLimits.Length; joint++)
                _jointLimits[joint] = genome.Parts[joint + 1].JointLimit;
            _controller = ControllerFactory.Create(genome);
            _maxSpeed = (float)settings.MaxSpeed;
        }

        // Call once before each physics step. time: seconds since the creature was built.
        public void Drive(double time)
        {
            ReadSensors(_sensors);
            _controller.ComputeTargets(time, _sensors, _targets);
            // Joint j belongs to part j + 1; part 0 is the torso.
            for (int joint = 0; joint < _targets.Length; joint++)
                _parts[joint + 1].SetDriveTarget(ArticulationDriveAxis.X, _targets[joint] * Mathf.Rad2Deg);
        }

        // Radians.
        public float JointAngle(int joint) => _parts[joint + 1].jointPosition[0];

        // Order: joint angle / limit [0..7], foot contact per leg [8..11], torso up [12..14], torso right [15..17].
        public void ReadSensors(float[] sensors)
        {
            if (sensors.Length != QuadrupedTemplate.SensorCount)
                throw new ArgumentException(
                    $"Expected {QuadrupedTemplate.SensorCount} sensors, got {sensors.Length}.", nameof(sensors));

            int next = 0;
            for (int joint = 0; joint < _jointLimits.Length; joint++)
                sensors[next++] = JointAngle(joint) / _jointLimits[joint];
            for (int leg = 0; leg < QuadrupedTemplate.LegCount; leg++)
                sensors[next++] = TouchesGround(QuadrupedTemplate.LowerPart(leg)) ? 1f : 0f;

            Transform torso = _parts[0].transform;
            Write(torso.up, sensors, ref next);
            // The creature's forward is its local +x: fitness measures the world's +x.
            Write(torso.right, sensors, ref next);
        }

        // Height of the lowest point of each part, indexed by part id. The ground is the plane y = 0.
        public void ReadHeights(float[] heights)
        {
            if (heights.Length != _parts.Length)
                throw new ArgumentException($"Expected {_parts.Length} heights, got {heights.Length}.", nameof(heights));

            for (int i = 0; i < _parts.Length; i++)
                heights[i] = LowestPoint(i).y;
        }

        public void Destroy()
        {
            // Immediate: the manual stepping loop never ends the frame that Destroy waits for.
            if (_parts[0] != null)
                Object.DestroyImmediate(_parts[0].gameObject);
        }

        // The ground is the plane y = 0.
        private bool TouchesGround(int part) => _colliders[part].bounds.min.y < QuadrupedTemplate.ContactHeight;

        // Half a box size along each local axis, on the side that points down. The box is centred and unscaled.
        private Vector3 LowestPoint(int part)
        {
            Transform body = _parts[part].transform;
            Vector3 half = _colliders[part].size / 2f;
            return body.position + Downward(body.right, half.x) + Downward(body.up, half.y)
                + Downward(body.forward, half.z);
        }

        private static Vector3 Downward(Vector3 axis, float length) => axis * (axis.y > 0f ? -length : length);

        private static void Write(Vector3 value, float[] sensors, ref int next)
        {
            sensors[next++] = value.x;
            sensors[next++] = value.y;
            sensors[next++] = value.z;
        }
    }
}
