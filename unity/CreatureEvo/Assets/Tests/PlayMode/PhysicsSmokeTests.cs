using System.IO;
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
            // Unity has no scripting API for this setting.
            StringAssert.Contains("m_EnableEnhancedDeterminism: 1",
                File.ReadAllText("ProjectSettings/DynamicsManager.asset"));
        }
    }
}
