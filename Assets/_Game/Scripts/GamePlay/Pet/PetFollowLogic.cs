using System.Collections.Generic;
using UnityEngine;

namespace HeroTower.Pet
{
    public struct PetFollowSettings
    {
        public float Distance;
        public float Hysteresis;
        public float RecordStep;
        public float Speed;
        public float MaxSpeed;
        public float CatchUpGain;
        public float ArriveGain;
        public float AccelTime;
        public float TeleportDistance;
        public float TurnWait;
    }

    // Pet đi theo dấu chân player (toạ độ chân, chưa cộng độ cao bay).
    public sealed class PetFollowLogic
    {
        private const int MaxTrail = 256;
        private const float FrontMargin = 0.2f;
        private const float FrontRatio = 0.5f;
        private const float StillEpsilon = 0.001f;
        private const float BrakeMultiplier = 3f;
        private const float ArriveEpsilon = 0.02f;

        private readonly List<Vector3> _trail = new();
        private PetFollowSettings _s;
        private Vector3 _lastPlayer;
        private Vector3 _lastRecorded;
        private bool _lastPlayerFacing;
        private bool _following;
        private float _frontTime;
        private bool _turnHandled;

        public PetFollowLogic(PetFollowSettings settings) => _s = settings;

        public Vector3 Ground { get; private set; }
        public float Speed { get; private set; }
        public bool FacingRight { get; private set; }
        public bool IsMoving => Speed > 0f;
        public bool WantsTurnHop => !_turnHandled && _frontTime >= _s.TurnWait;
        public int TrailCount => _trail.Count;

        public void Reset(Vector3 ground, Vector3 player, bool facingRight)
        {
            Ground = ground;
            FacingRight = facingRight;
            Speed = 0f;
            _trail.Clear();
            _following = false;
            _frontTime = 0f;
            _turnHandled = false;
            _lastPlayer = player;
            _lastRecorded = player;
            _lastPlayerFacing = facingRight;
        }

        public void Snap(Vector3 player, bool facingRight)
            => Reset(player + new Vector3(facingRight ? -_s.Distance : _s.Distance, 0f, 0f), player, facingRight);

        // Hết bận: talent có thể đã dời pet đi → bỏ các điểm dấu chân phía trước điểm gần pet nhất.
        public void Resume(Vector3 ground)
        {
            Ground = ground;
            Speed = 0f;
            _following = false;
            _frontTime = 0f;

            int nearest = -1;
            float best = Dist2(ground, _lastPlayer);
            for (int i = 0; i < _trail.Count; i++)
            {
                float d = Dist2(ground, _trail[i]);
                if (d < best)
                {
                    best = d;
                    nearest = i;
                }
            }

            if (nearest < 0) _trail.Clear();
            else _trail.RemoveRange(0, nearest);
        }

        // Khi pet bận: vẫn ghi dấu chân để hết bận đi theo đúng đường player đã đi.
        public void Observe(Vector3 player, bool playerFacingRight)
        {
            if (Dist2(player, _lastPlayer) > _s.TeleportDistance * _s.TeleportDistance)
            {
                _trail.Clear();
                _lastRecorded = player;
            }
            else
            {
                Record(player);
            }

            _lastPlayer = player;
            _lastPlayerFacing = playerFacingRight;
            _frontTime = 0f;
        }

        public void MarkTurnHandled()
        {
            _turnHandled = true;
            _frontTime = 0f;
        }

        // true = player dịch chuyển tức thời, pet đã được đặt lại sau lưng player.
        public bool Tick(Vector3 player, bool playerFacingRight, float dt)
        {
            if (Dist2(player, _lastPlayer) > _s.TeleportDistance * _s.TeleportDistance)
            {
                Snap(player, playerFacingRight);
                return true;
            }

            bool playerMoved = Dist2(player, _lastPlayer) > StillEpsilon * StillEpsilon;
            if (playerMoved || playerFacingRight != _lastPlayerFacing)
                _turnHandled = false;
            _lastPlayer = player;
            _lastPlayerFacing = playerFacingRight;
            Record(player);

            float dist = Dist(Ground, player);
            float gap = dist - _s.Distance;
            if (!_following && gap > _s.Hysteresis) _following = true;
            else if (_following && gap <= ArriveEpsilon) _following = false;

            // Gần tới khoảng cách giữ thì giảm tốc dần (gap × ArriveGain) để dừng đúng Distance, không trượt quá.
            float target = _following
                ? Mathf.Min(Mathf.Clamp(_s.Speed + _s.CatchUpGain * gap, _s.Speed, _s.MaxSpeed), gap * _s.ArriveGain)
                : 0f;
            float accel = _s.MaxSpeed / Mathf.Max(0.01f, _s.AccelTime);
            Speed = Mathf.MoveTowards(Speed, target, accel * (target < Speed ? BrakeMultiplier : 1f) * dt);

            // Đi dọc dấu chân thì khoảng cách thẳng giảm tối đa bằng quãng đi → kẹp quãng đi ≤ gap là không vào gần hơn Distance.
            float step = Mathf.Min(Speed * dt, Mathf.Max(0f, gap));
            if (step <= 0f)
            {
                Speed = 0f;
            }
            else
            {
                var before = Ground;
                Advance(player, step);
                float dx = Ground.x - before.x;
                if (Mathf.Abs(dx) > 0.0001f)
                    FacingRight = dx > 0f;
            }

            if (Speed <= 0f)
                FacingRight = playerFacingRight;

            float side = playerFacingRight ? 1f : -1f;
            // Đường dọc: pet đứng sau theo dấu chân vẫn hay lệch X một chút → chỉ coi là "trước mặt" khi lệch rõ.
            bool petInFront = (Ground.x - player.x) * side > Mathf.Max(FrontMargin, _s.Distance * FrontRatio);
            _frontTime = !IsMoving && !playerMoved && petInFront ? _frontTime + dt : 0f;
            return false;
        }

        // Điểm trên dấu chân cách player một khoảng Distance (đo dọc đường).
        public Vector3 RestSpot(Vector3 player)
        {
            var prev = player;
            float left = _s.Distance;
            for (int i = _trail.Count - 1; i >= -1; i--)
            {
                var p = i >= 0 ? _trail[i] : Ground;
                float d = Dist(prev, p);
                if (d >= left)
                    return Vector3.MoveTowards(prev, p, left);
                left -= d;
                prev = p;
            }

            return Ground;
        }

        // Player đi ngược lại dấu chân cũ → xoá đoạn đã đi ngược, để pet không phải đi ra rồi quay về.
        private void Record(Vector3 player)
        {
            if (Dist2(player, _lastRecorded) < _s.RecordStep * _s.RecordStep) return;

            _lastRecorded = player;
            float erase = _s.RecordStep * 1.5f;
            if (Dist(player, Ground) <= erase)
            {
                _trail.Clear();
                return;
            }

            for (int i = 0; i < _trail.Count - 1; i++)
            {
                if (Dist(_trail[i], player) > erase) continue;

                _trail.RemoveRange(i + 1, _trail.Count - i - 1);
                return;
            }

            _trail.Add(player);
            if (_trail.Count > MaxTrail)
                _trail.RemoveAt(0);
        }

        private void Advance(Vector3 player, float step)
        {
            var pos = Ground;
            while (step > 0f)
            {
                bool toPlayer = _trail.Count == 0;
                var next = toPlayer ? player : _trail[0];
                float d = Dist(pos, next);
                if (d > step)
                {
                    pos = Vector3.MoveTowards(pos, next, step);
                    break;
                }

                pos = next;
                step -= d;
                if (toPlayer) break;
                _trail.RemoveAt(0);
            }

            Ground = pos;
        }

        private static float Dist(Vector3 a, Vector3 b) => Vector2.Distance(a, b);
        private static float Dist2(Vector3 a, Vector3 b) => ((Vector2)(a - b)).sqrMagnitude;
    }

    public static class PetFollowMath
    {
        private const int SamplesPerSegment = 10;

        // Điểm trên đường (các polyline nối node) nằm sau lưng player, gần khoảng `distance` nhất. Không có → null.
        public static Vector3? BehindSpot(Vector3 player, bool facingRight, float distance,
            IReadOnlyList<Vector3[]> roads, float minBehind = 0.5f)
        {
            if (roads == null) return null;

            float back = facingRight ? -1f : 1f;
            Vector3? best = null;
            float bestScore = float.MaxValue;
            foreach (var road in roads)
            {
                if (road == null) continue;

                for (int i = 0; i + 1 < road.Length; i++)
                {
                    for (int k = 0; k <= SamplesPerSegment; k++)
                    {
                        var q = Vector3.Lerp(road[i], road[i + 1], k / (float)SamplesPerSegment);
                        if ((q.x - player.x) * back < minBehind) continue;

                        float score = Mathf.Abs(Vector2.Distance(q, player) - distance);
                        if (score >= bestScore) continue;

                        bestScore = score;
                        best = q;
                    }
                }
            }

            return best;
        }
    }
}
