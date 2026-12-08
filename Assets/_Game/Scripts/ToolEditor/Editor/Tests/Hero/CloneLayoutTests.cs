using HeroTower.Hero;
using NUnit.Framework;
using UnityEngine;

namespace HeroTower.Tests.Hero
{
    public class CloneLayoutTests
    {
        [Test]
        public void Position_LerpsXKeepsFeetY()
        {
            var feet = new Vector3(2f, 1f, 3f);
            var target = new Vector3(12f, 4f, 9f);

            Assert.AreEqual(new Vector3(7f, 1f, 3f), CloneLayout.Position(feet, target, 0.5f));
            Assert.AreEqual(new Vector3(14f, 1f, 3f), CloneLayout.Position(feet, target, 1.2f));
        }

        [Test]
        public void FacesRight_TargetRight_True() =>
            Assert.IsTrue(CloneLayout.FacesRight(Vector3.zero, Vector3.right, false));

        [Test]
        public void FacesRight_TargetLeft_False() =>
            Assert.IsFalse(CloneLayout.FacesRight(Vector3.zero, Vector3.left, true));

        [Test]
        public void FacesRight_Equal_Fallback()
        {
            Assert.IsTrue(CloneLayout.FacesRight(Vector3.zero, Vector3.up, true));
            Assert.IsFalse(CloneLayout.FacesRight(Vector3.zero, Vector3.up, false));
        }
    }
}
