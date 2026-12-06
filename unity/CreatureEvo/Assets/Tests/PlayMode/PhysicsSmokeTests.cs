using NUnit.Framework;
using UnityEngine;

namespace Evo.Sim.Tests
{
    public class PhysicsSmokeTests
    {
        [Test]
        public void Physics_settings_are_deterministic()
        {
            Assert.AreEqual(0.02f, Time.fixedDeltaTime);
        }
    }
}
