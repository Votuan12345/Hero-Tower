using HeroTower.Pet;
using NUnit.Framework;
using UnityEngine;

namespace HeroTower.Tests.Pet
{
    public class PetTrialPathTests
    {
        private static readonly Vector3[] LShape = { Vector3.zero, new(4f, 0f, 0f), new(4f, 3f, 0f) };

        private static void AreClose(Vector3 expected, Vector3 actual) =>
            Assert.Less(Vector3.Distance(expected, actual), 0.0001f, $"expected {expected}, got {actual}");

        private static readonly System.Collections.Generic.Dictionary<string, string[]> Graph = new()
        {
            ["door"] = new[] { "boss" },
            ["boss"] = new[] { "door", "a" },
            ["a"] = new[] { "boss", "b", "c" },
            ["b"] = new[] { "a", "c" },
            ["c"] = new[] { "a", "b" },
            ["island"] = new string[0],
        };

        private static System.Collections.Generic.IEnumerable<string> Next(string node) => Graph[node];

        [Test]
        public void FindNodePath_ShortestByEdges()
        {
            var path = PetTrialPath.FindNodePath("door", "c", Next);

            CollectionAssert.AreEqual(new[] { "door", "boss", "a", "c" }, path);
        }

        [Test]
        public void FindNodePath_SameNode_SingleItem()
        {
            CollectionAssert.AreEqual(new[] { "a" }, PetTrialPath.FindNodePath("a", "a", Next));
        }

        [Test]
        public void FindNodePath_NotConnected_Null()
        {
            Assert.IsNull(PetTrialPath.FindNodePath("door", "island", Next));
            Assert.IsNull(PetTrialPath.FindNodePath(null, "a", Next));
        }

        [Test]
        public void TrimEnd_StopsStopDistanceBeforeEnd()
        {
            var path = PetTrialPath.TrimEnd(LShape, 1f);

            Assert.AreEqual(3, path.Count);
            AreClose(new Vector3(4f, 2f, 0f), path[2]);
            Assert.AreEqual(6f, PetTrialPath.Length(path), 0.0001f);
        }

        [Test]
        public void TrimEnd_CutInsideEarlierSegment_DropsLaterPoints()
        {
            var path = PetTrialPath.TrimEnd(LShape, 4f);

            Assert.AreEqual(2, path.Count);
            AreClose(new Vector3(3f, 0f, 0f), path[1]);
        }

        [Test]
        public void TrimEnd_RouteShorterThanStop_StaysAtStart()
        {
            var path = PetTrialPath.TrimEnd(LShape, 10f);

            Assert.AreEqual(1, path.Count);
            AreClose(Vector3.zero, path[0]);
        }

        [Test]
        public void TrimEnd_EmptyOrNull_ReturnsEmpty()
        {
            Assert.AreEqual(0, PetTrialPath.TrimEnd(null, 1f).Count);
            Assert.AreEqual(0, PetTrialPath.TrimEnd(new Vector3[0], 1f).Count);
        }

        [Test]
        public void TrimEnd_SkipsDuplicatePoints()
        {
            var route = new[] { Vector3.zero, Vector3.zero, new Vector3(5f, 0f, 0f) };

            var path = PetTrialPath.TrimEnd(route, 2f);

            AreClose(new Vector3(3f, 0f, 0f), path[path.Count - 1]);
        }

        [Test]
        public void Evaluate_WalksAcrossCorner()
        {
            var point = PetTrialPath.Evaluate(LShape, 5f, out var direction);

            AreClose(new Vector3(4f, 1f, 0f), point);
            AreClose(Vector3.up, direction);
        }

        [Test]
        public void Evaluate_PastEnd_ClampsToLastPoint()
        {
            var point = PetTrialPath.Evaluate(LShape, 100f, out _);

            AreClose(new Vector3(4f, 3f, 0f), point);
        }

        [Test]
        public void Evaluate_SinglePoint_ReturnsIt()
        {
            var point = PetTrialPath.Evaluate(new[] { new Vector3(1f, 2f, 0f) }, 3f, out var direction);

            AreClose(new Vector3(1f, 2f, 0f), point);
            AreClose(Vector3.zero, direction);
        }
    }
}
