using NUnit.Framework;

namespace Evo.Core.Tests
{
    public class CoreSmokeTests
    {
        [Test]
        public void Core_assembly_loads_without_engine()
        {
            Assert.AreEqual(1, CoreInfo.Version);
        }
    }
}
