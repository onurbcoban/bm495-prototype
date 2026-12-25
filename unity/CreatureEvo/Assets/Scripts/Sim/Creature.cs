using System.Collections.Generic;
using Evo.Core.Controllers;
using Evo.Core.Genomes;
using UnityEngine;

namespace Evo.Sim
{
    public sealed class Creature
    {
        private readonly ArticulationBody[] _parts;
        private readonly IController _controller;
        private readonly float[] _sensors = new float[QuadrupedTemplate.SensorCount];
        private readonly float[] _targets = new float[QuadrupedTemplate.JointCount];

        // Indexed by part id; 0 is the torso.
        public IReadOnlyList<ArticulationBody> Parts => _parts;

        internal Creature(ArticulationBody[] parts, IController controller)
        {
            _parts = parts;
            _controller = controller;
        }

        // Call once before each physics step. time: seconds since the creature was built.
        public void Drive(double time)
        {
            _controller.ComputeTargets(time, _sensors, _targets);
            // Joint j belongs to part j + 1; part 0 is the torso.
            for (int joint = 0; joint < _targets.Length; joint++)
                _parts[joint + 1].SetDriveTarget(ArticulationDriveAxis.X, _targets[joint] * Mathf.Rad2Deg);
        }

        // Radians.
        public float JointAngle(int joint) => _parts[joint + 1].jointPosition[0];

        public void Destroy()
        {
            // Immediate: the manual stepping loop never ends the frame that Destroy waits for.
            if (_parts[0] != null)
                Object.DestroyImmediate(_parts[0].gameObject);
        }
    }
}
