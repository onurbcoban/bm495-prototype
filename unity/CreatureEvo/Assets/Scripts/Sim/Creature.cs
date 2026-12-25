using System.Collections.Generic;
using UnityEngine;

namespace Evo.Sim
{
    public sealed class Creature
    {
        private readonly ArticulationBody[] _parts;

        // Indexed by part id; 0 is the torso.
        public IReadOnlyList<ArticulationBody> Parts => _parts;

        internal Creature(ArticulationBody[] parts)
        {
            _parts = parts;
        }

        public void Destroy()
        {
            // Immediate: the manual stepping loop never ends the frame that Destroy waits for.
            if (_parts[0] != null)
                Object.DestroyImmediate(_parts[0].gameObject);
        }
    }
}
