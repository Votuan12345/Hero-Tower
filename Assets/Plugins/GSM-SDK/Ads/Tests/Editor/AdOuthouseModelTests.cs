using NUnit.Framework;
using GSM.Ads.AdOuthouse;

namespace GSM.Ads.Tests
{
    [TestFixture]
    public class AdOuthouseModelTests
    {
        private AdOuthouseModel _model;

        [SetUp]
        public void SetUp()
        {
            _model = new AdOuthouseModel();
        }

        [Test]
        public void Constructor_InitializesEmptyOutHouseControllersList()
        {
            Assert.That(_model.GetOutHouseControllers(), Is.Not.Null);
            Assert.That(_model.GetOutHouseControllers().Count, Is.EqualTo(0));
        }
    }
}
