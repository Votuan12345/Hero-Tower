using System.Collections.Generic;
using HeroTower.Pet;
using NUnit.Framework;
using UnityEngine;

namespace HeroTower.Tests.Pet
{
    public class PetFollowLogicTests
    {
        private const float Dt = 1f / 60f;

        private static PetFollowSettings Settings() => new()
        {
            Distance = 3f,
            Hysteresis = 0.3f,
            RecordStep = 0.2f,
            Speed = 7.75f,
            MaxSpeed = 16f,
            CatchUpGain = 3f,
            ArriveGain = 20f,
            AccelTime = 0.15f,
            TeleportDistance = 6f,
            TurnWait = 0.3f,
        };

        private static PetFollowLogic Create(Vector3 ground, Vector3 player, bool facingRight = true)
        {
            var logic = new PetFollowLogic(Settings());
            logic.Reset(ground, player, facingRight);
            return logic;
        }

        // Player đi thẳng tới `to` với tốc độ player, trả về vị trí cuối.
        private static Vector3 WalkPlayer(PetFollowLogic logic, Vector3 from, Vector3 to, float speed = 7.75f,
            System.Action<Vector3> eachFrame = null)
        {
            var p = from;
            while (p != to)
            {
                p = Vector3.MoveTowards(p, to, speed * Dt);
                logic.Tick(p, to.x >= from.x, Dt);
                eachFrame?.Invoke(logic.Ground);
            }

            return p;
        }

        private static void Wait(PetFollowLogic logic, Vector3 player, bool facingRight, float seconds)
        {
            for (float t = 0f; t < seconds; t += Dt)
                logic.Tick(player, facingRight, Dt);
        }

        [Test]
        public void WithinDistance_StaysIdle()
        {
            var logic = Create(new Vector3(-3f, 0f), Vector3.zero);
            WalkPlayer(logic, Vector3.zero, new Vector3(0.2f, 0f));
            Assert.AreEqual(new Vector3(-3f, 0f), logic.Ground);
            Assert.IsFalse(logic.IsMoving);
        }

        [Test]
        public void BeyondDistance_FollowsAndKeepsDistance()
        {
            var logic = Create(new Vector3(-3f, 0f), Vector3.zero);
            var end = WalkPlayer(logic, Vector3.zero, new Vector3(10f, 0f));
            Wait(logic, end, true, 1f);
            float dist = Vector3.Distance(logic.Ground, end);
            Assert.That(dist, Is.InRange(2.999f, 3.03f));
            Assert.IsFalse(logic.IsMoving);
        }

        [Test]
        public void FastChaseThenStop_NeverCloserThanDistance()
        {
            var logic = Create(new Vector3(-3f, 0f), Vector3.zero);
            float minDist = float.MaxValue;
            var end = WalkPlayer(logic, Vector3.zero, new Vector3(14f, 0f), 14f);
            for (float t = 0f; t < 1.5f; t += Dt)
            {
                logic.Tick(end, true, Dt);
                minDist = Mathf.Min(minDist, Vector3.Distance(logic.Ground, end));
            }

            Assert.That(minDist, Is.GreaterThanOrEqualTo(2.999f));
            Assert.AreEqual(3f, Vector3.Distance(logic.Ground, end), 0.03f);
        }

        [Test]
        public void FarAway_SpeedClampedToMax()
        {
            var logic = Create(new Vector3(-3f, 0f), Vector3.zero);
            float maxSeen = 0f;
            var p = Vector3.zero;
            for (int i = 0; i < 120; i++)
            {
                p += new Vector3(30f * Dt, 0f);
                logic.Tick(p, true, Dt);
                maxSeen = Mathf.Max(maxSeen, logic.Speed);
            }

            Assert.That(maxSeen, Is.GreaterThan(7.75f));
            Assert.That(maxSeen, Is.LessThanOrEqualTo(16f + 0.001f));
        }

        [Test]
        public void LShape_PetStaysOnTrail()
        {
            var logic = Create(new Vector3(-3f, 0f), Vector3.zero);
            var corner = new Vector3(4f, 0f);
            bool offTrail = false;
            System.Action<Vector3> check = g =>
            {
                bool onHorizontal = Mathf.Abs(g.y) < 0.15f && g.x <= corner.x + 0.15f;
                bool onVertical = Mathf.Abs(g.x - corner.x) < 0.15f && g.y >= -0.15f;
                if (!onHorizontal && !onVertical) offTrail = true;
            };
            var p = WalkPlayer(logic, Vector3.zero, corner, eachFrame: check);
            p = WalkPlayer(logic, p, corner + new Vector3(0f, 8f), eachFrame: check);
            for (float t = 0f; t < 1f; t += Dt)
            {
                logic.Tick(p, true, Dt);
                check(logic.Ground);
            }

            Assert.IsFalse(offTrail);
            Assert.That(logic.Ground.y, Is.GreaterThan(4f));
        }

        [Test]
        public void Retrace_PetWaits_ThenFollowsNewWay()
        {
            var logic = Create(new Vector3(-3f, 0f), Vector3.zero);
            var p = WalkPlayer(logic, Vector3.zero, new Vector3(6f, 0f));
            Wait(logic, p, true, 0.5f);
            float petX = logic.Ground.x;


            float maxPetX = petX;
            p = WalkPlayer(logic, p, new Vector3(petX + 0.5f, 0f), eachFrame: g =>
            {
                maxPetX = Mathf.Max(maxPetX, g.x);
            });
            Assert.That(maxPetX, Is.LessThanOrEqualTo(petX + 0.01f), "pet không đi về phía player đang quay lại");

            p = WalkPlayer(logic, p, new Vector3(petX - 8f, 0f));
            Wait(logic, p, false, 1f);
            Assert.That(logic.Ground.x, Is.LessThan(petX - 4f));
            Assert.That(logic.Ground.x, Is.GreaterThan(p.x));
        }

        [Test]
        public void Facing_MovingFollowsDirection_IdleMatchesPlayer()
        {
            var logic = Create(new Vector3(-3f, 0f), Vector3.zero);
            var p = Vector3.zero;
            for (int i = 0; i < 30; i++)
            {
                p += new Vector3(7.75f * Dt, 0f);
                logic.Tick(p, false, Dt);
            }

            Assert.IsTrue(logic.IsMoving);
            Assert.IsTrue(logic.FacingRight);

            Wait(logic, p, false, 1f);
            Assert.IsFalse(logic.IsMoving);
            Assert.IsFalse(logic.FacingRight);
        }

        [Test]
        public void Teleport_Snaps()
        {
            var logic = Create(new Vector3(-3f, 0f), Vector3.zero);
            Assert.IsTrue(logic.Tick(new Vector3(20f, 5f), true, Dt));
            Assert.AreEqual(new Vector3(17f, 5f), logic.Ground);
            Assert.AreEqual(0, logic.TrailCount);
        }

        [Test]
        public void TurnHop_AfterWait_WhenPlayerFacesPet()
        {
            var logic = Create(new Vector3(-3f, 0f), Vector3.zero);
            Wait(logic, Vector3.zero, false, 0.2f);
            Assert.IsFalse(logic.WantsTurnHop);
            Wait(logic, Vector3.zero, false, 0.15f);
            Assert.IsTrue(logic.WantsTurnHop);
        }

        [Test]
        public void TurnHop_NotWhenPetBehind()
        {
            var logic = Create(new Vector3(-3f, 0f), Vector3.zero);
            Wait(logic, Vector3.zero, true, 1f);
            Assert.IsFalse(logic.WantsTurnHop);
        }

        [Test]
        public void TurnHop_NotWhenPetSlightlyAheadOnVerticalRoad()
        {
            var logic = Create(new Vector3(-1f, -2.8f), Vector3.zero, false);
            Wait(logic, Vector3.zero, false, 1f);
            Assert.IsFalse(logic.WantsTurnHop);
        }

        [Test]
        public void TurnHop_HandledUntilPlayerMoves()
        {
            var logic = Create(new Vector3(-3f, 0f), Vector3.zero);
            Wait(logic, Vector3.zero, false, 0.5f);
            logic.MarkTurnHandled();
            Wait(logic, Vector3.zero, false, 1f);
            Assert.IsFalse(logic.WantsTurnHop);

            logic.Tick(new Vector3(0.05f, 0f), false, Dt);
            Wait(logic, new Vector3(0.05f, 0f), false, 0.5f);
            Assert.IsTrue(logic.WantsTurnHop);
        }

        [Test]
        public void RestSpot_WalksBackAlongTrail()
        {
            var logic = Create(new Vector3(-3f, 0f), Vector3.zero);
            var corner = new Vector3(2f, 0f);
            var p = WalkPlayer(logic, Vector3.zero, corner);
            p = WalkPlayer(logic, p, corner + new Vector3(0f, 2f));
            var rest = logic.RestSpot(p);
            Assert.AreEqual(3f, Vector3.Distance(rest, corner) + Vector3.Distance(corner, p), 0.25f);
            Assert.AreEqual(0f, rest.y, 0.05f);
        }

        [Test]
        public void Resume_PrunesToNearestTrailPoint()
        {
            var logic = Create(new Vector3(-3f, 0f), Vector3.zero);
            var p = WalkPlayer(logic, Vector3.zero, new Vector3(1f, 0f));
            logic.Resume(new Vector3(0.5f, 3f));
            Wait(logic, p, true, 1f);
            Assert.That(logic.Ground.x, Is.GreaterThanOrEqualTo(0.4f), "không quay lại điểm dấu chân cũ phía sau");
        }

        [Test]
        public void BehindSpot_PicksRoadBehindPlayer()
        {
            var roads = new List<Vector3[]>
            {
                new[] { Vector3.zero, new Vector3(-6f, 0f) },
                new[] { Vector3.zero, new Vector3(6f, 0f) },
            };
            var spot = PetFollowMath.BehindSpot(Vector3.zero, false, 3f, roads);
            Assert.IsTrue(spot.HasValue);
            Assert.AreEqual(3f, spot.Value.x, 0.35f);
            Assert.AreEqual(0f, spot.Value.y, 0.001f);
        }

        [Test]
        public void BehindSpot_NoRoadBehind_Null()
        {
            var roads = new List<Vector3[]> { new[] { Vector3.zero, new Vector3(-6f, 0f) } };
            Assert.IsFalse(PetFollowMath.BehindSpot(Vector3.zero, false, 3f, roads).HasValue);
            Assert.IsFalse(PetFollowMath.BehindSpot(Vector3.zero, false, 3f, null).HasValue);
        }
    }
}
