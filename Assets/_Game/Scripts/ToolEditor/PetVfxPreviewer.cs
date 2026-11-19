#if UNITY_EDITOR
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using Game.Core;
using HeroTower.Pet;
using Spine.Unity;
using UnityEngine;
using UnityEngine.Serialization;

namespace HeroTower.ToolEditor
{
    // Scene test: Play để xem pet chạy (trail, bước chân) rồi diễn skill lặp lại, không cần vào level.
    public class PetVfxPreviewer : MonoBehaviour
    {
        [FormerlySerializedAs("fox")]
        [SerializeField] private PetDataSO pet;
        [SerializeField] private SkeletonDataAsset heroSkeleton;
        [SerializeField] private string heroSkin = "clothes/original";
        [SerializeField] private float heroScale = 0.7f;
        [SerializeField] private float heroCenterHeight = 2.3f;
        [SerializeField] private float runDistance = 8f;
        [SerializeField] private float runSpeed = 10f;
        [SerializeField, Min(0f)] private float loopGap = 1f;
        [SerializeField, Range(0.05f, 2f)] private float timeScale = 1f;
        [Tooltip("Sau skill: diễn anim win trong khoảng này (0 = bỏ).")]
        [SerializeField, Min(0f)] private float winDuration = 3f;
        [Tooltip("Knight Slime: vị trí quái giả (so với hero) để viên sáng bay từ đó.")]
        [SerializeField] private Vector3[] killOffsets = { new(3f, 1.5f, 0f), new(5f, 2.5f, 0f), new(4f, 0.5f, 0f) };

        private SkeletonAnimation _hero;
        private Transform _pet;
        private SkeletonAnimation _petSkeleton;
        private MeshRenderer _petRenderer;
        private ParticleSystem[] _trail;
        private string _status;

        private void Start()
        {
            Time.timeScale = timeScale;
            SpawnHero();
            SpawnPet();
            LoopAsync(this.GetCancellationTokenOnDestroy()).Forget();
        }

        private void OnValidate()
        {
            if (Application.isPlaying) Time.timeScale = timeScale;
        }

        private void OnDestroy() => Time.timeScale = 1f;

        private Vector3 HeroCenter => _hero.transform.position + Vector3.up * heroCenterHeight;

        private void SpawnHero()
        {
            _hero = SkeletonAnimation.NewSkeletonAnimationGameObject(heroSkeleton);
            _hero.name = "HeroDummy";
            _hero.transform.SetParent(transform, false);
            _hero.transform.localScale = Vector3.one * heroScale;
            if (!string.IsNullOrEmpty(heroSkin) && _hero.Skeleton.Data.FindSkin(heroSkin) != null)
            {
                _hero.Skeleton.SetSkin(heroSkin);
                _hero.Skeleton.SetSlotsToSetupPose();
            }

            var meshRenderer = _hero.GetComponent<MeshRenderer>();
            meshRenderer.sortingLayerName = GameConst.EntitySortingLayer;
            meshRenderer.sortingOrder = 100;
            SpineAnimationUtility.TryPlayLoop(_hero, "idle");
        }

        private void SpawnPet()
        {
            _pet = Instantiate(pet.visualPrefab, transform).transform;
            _petSkeleton = _pet.GetComponentInChildren<SkeletonAnimation>();
            _petRenderer = _petSkeleton.GetComponent<MeshRenderer>();
            _petRenderer.sortingLayerName = GameConst.EntitySortingLayer;
            _petRenderer.sortingOrder = 101;

            if (pet.moveTrailVfx != null)
            {
                var trail = Instantiate(pet.moveTrailVfx, _pet);
                PetVfx.MatchSorting(trail, _petRenderer);
                trail.transform.localPosition = pet.trailOffset;
                _trail = trail.GetComponentsInChildren<ParticleSystem>(true);
                SetTrail(false);
            }
        }

        private async UniTaskVoid LoopAsync(CancellationToken ct)
        {
            var home = _hero.transform.position + (Vector3)pet.followOffset;
            _pet.position = home;
            while (!ct.IsCancellationRequested)
            {
                if (runDistance > 0f)
                {
                    _status = "Run";
                    await RunToAsync(home + Vector3.left * runDistance, ct);
                    await RunToAsync(home, ct);
                }

                _status = "Skill";
                if (pet is FrostFoxPetSO fox) await RoarAsync(fox, ct);
                else if (pet is KnightSlimePetSO slime) await SwallowAsync(slime, ct);
                if (winDuration > 0f)
                {
                    _status = "Win";
                    await WinAsync(ct);
                }
                await UniTask.Delay(System.TimeSpan.FromSeconds(loopGap), cancellationToken: ct);
            }
        }

        private async UniTask RunToAsync(Vector3 target, CancellationToken ct)
        {
            SetFacing(target.x >= _pet.position.x);
            var entry = Play(pet.anims.move, true, Mathf.Clamp(runSpeed / Mathf.Max(0.01f, pet.moveAnimSpeed), 0.6f, 2.5f));
            SetTrail(true);
            float last = 0f;
            while ((_pet.position - target).sqrMagnitude > 0.0001f)
            {
                _pet.position = Vector3.MoveTowards(_pet.position, target, runSpeed * Time.deltaTime);
                if (entry != null && pet.stepVfx != null)
                {
                    float time = entry.TrackTime % entry.Animation.Duration;
                    if (PetStepClock.CountCrossed(last, time, entry.Animation.Duration, pet.moveStepTimes) > 0)
                        PetVfx.MatchSorting(PetVfx.Spawn(pet.stepVfx, _pet.position + (Vector3)pet.stepOffset), _petRenderer);
                    last = time;
                }

                await UniTask.Yield(PlayerLoopTiming.Update, ct);
            }

            SetTrail(false);
            Play(pet.anims.idle, true, 1f);
        }

        private async UniTask WinAsync(CancellationToken ct)
        {
            var entry = Play(pet.anims.win, true, 1f);
            if (entry == null) return;

            var vfx = pet.winStepVfx != null ? pet.winStepVfx : pet.stepVfx;
            float last = 0f;
            for (float t = 0f; t < winDuration; t += Time.deltaTime)
            {
                float time = entry.TrackTime % entry.Animation.Duration;
                if (vfx != null && PetStepClock.CountCrossed(last, time, entry.Animation.Duration, pet.winStepTimes) > 0)
                    PetVfx.MatchSorting(PetVfx.Spawn(vfx, _pet.position + (Vector3)pet.stepOffset), _petRenderer);
                last = time;
                await UniTask.Yield(PlayerLoopTiming.Update, ct);
            }

            Play(pet.anims.idle, true, 1f);
        }

        private async UniTask RoarAsync(FrostFoxPetSO fox, CancellationToken ct)
        {
            SetFacing(_hero.transform.position.x >= _pet.position.x);
            var vfx = new FrostRoarVfx(fox, _hero.GetComponent<MeshRenderer>());
            var burst = UniTask.CompletedTask;
            var done = new UniTaskCompletionSource();
            var entry = Play(fox.anims.skill, false, 1f);
            if (entry == null) return;

            Spine.AnimationState.TrackEntryEventDelegate onEvent = (e, ev) =>
            {
                if (ev.Data.Name == fox.breathEvent)
                    vfx.Breath(BonePoint(fox.mouthBone, fox.mouthOffset), HeroCenter, ct);
                else if (ev.Data.Name == fox.skillFeedback.hitEvent)
                    burst = BurstAsync(fox, vfx, ct).Preserve();
            };
            entry.Event += onEvent;
            entry.Complete += _ => done.TrySetResult();
            try
            {
                await done.Task.AttachExternalCancellation(ct);
                await burst;
            }
            finally
            {
                entry.Event -= onEvent;
                vfx.Dispose();
                Play(fox.anims.idle, true, 1f);
            }
        }

        private async UniTask BurstAsync(FrostFoxPetSO fox, FrostRoarVfx vfx, CancellationToken ct)
        {
            await vfx.CollapseAsync(HeroCenter, ct);
            _status = $"+{fox.powerBonus}";
        }

        private async UniTask SwallowAsync(KnightSlimePetSO slime, CancellationToken ct)
        {
            var kills = new List<Vector3>();
            foreach (var offset in killOffsets)
                kills.Add(_hero.transform.position + offset);

            var vfx = new SlimeSwallowVfx(slime, _petRenderer);
            Vector3 Mouth() => BonePoint(slime.mouthBone, slime.mouthOffset);
            var entry = Play(slime.anims.skill, false, 1f);
            try
            {
                vfx.StartSuck(Mouth, ct);
                var orbs = vfx.FlyOrbsAsync(kills, Mouth, ct);
                await UniTask.Delay(System.TimeSpan.FromSeconds(slime.skillFeedback.fallbackHitDelay), cancellationToken: ct);
                vfx.Gulp(Mouth());
                _status = $"+{slime.bonusPerKill} x{kills.Count}";
                await orbs;
                if (entry != null)
                    await UniTask.WaitUntil(() => entry.IsComplete, cancellationToken: ct);
            }
            finally
            {
                vfx.StopSuck();
                Play(slime.anims.idle, true, 1f);
            }
        }

        private Vector3 BonePoint(string boneName, Vector2 offset)
        {
            var bone = string.IsNullOrEmpty(boneName) ? null : _petSkeleton.Skeleton.FindBone(boneName);
            if (bone == null) return _pet.position;

            bone.LocalToWorld(offset.x, offset.y, out float x, out float y);
            return _petSkeleton.transform.TransformPoint(x, y, 0f);
        }

        private Spine.TrackEntry Play(string anim, bool loop, float speed)
        {
            if (string.IsNullOrEmpty(anim) || _petSkeleton.Skeleton.Data.FindAnimation(anim) == null) return null;

            _petSkeleton.timeScale = speed;
            return _petSkeleton.AnimationState.SetAnimation(0, anim, loop);
        }

        private void SetFacing(bool faceRight)
        {
            var s = _pet.localScale;
            s.x = Mathf.Abs(s.x) * (faceRight ? -1f : 1f);
            _pet.localScale = s;
        }

        private void SetTrail(bool on)
        {
            if (_trail == null) return;
            foreach (var system in _trail)
            {
                if (on) system.Play(false);
                else system.Stop(false, ParticleSystemStopBehavior.StopEmitting);
            }
        }

        private void OnGUI() => GUI.Label(new Rect(10, 10, 300, 30), _status);
    }
}
#endif
