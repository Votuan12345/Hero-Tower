#if UNITY_EDITOR
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using DG.Tweening;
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

        [Tooltip("Mushroom: đạn giả bay thẳng từ killOffsets vào mũ nấm.")]
        [SerializeField] private GameObject previewBullet;
        [SerializeField, Min(0.1f)] private float bulletSpeed = 18f;
        [SerializeField, Min(0f)] private float bulletStagger = 0.15f;
        [Tooltip("Mushroom: đạn bắn sau khi nấm bắt đầu nhảy ra bao lâu.")]
        [SerializeField, Min(0f)] private float bulletLeadTime = 0.5f;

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

            if (pet.auraVfx != null)
            {
                var aura = Instantiate(pet.auraVfx, _pet);
                aura.transform.localPosition = pet.auraOffset;
                PetVfx.MatchSorting(aura, _petRenderer);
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
                else if (pet is MushroomBuddyPetSO mushroom) await GuardAsync(mushroom, ct);
                else if (pet is MiniReaperPetSO reaper) await HarvestAsync(reaper, ct);
                else if (pet is DominanceDragonPetSO dragon) await DragonRoarAsync(dragon, ct);
                else if (pet is RedPhoenixPetSO phoenix) await RebirthAsync(phoenix, ct);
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
            if (pet.winVisualPrefab != null)
            {
                await WinVisualAsync(ct);
                return;
            }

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

        private async UniTask GuardAsync(MushroomBuddyPetSO mushroom, CancellationToken ct)
        {
            var home = _pet.position;
            var heroPos = _hero.transform.position;
            var xs = new List<float>();
            foreach (var offset in killOffsets)
                xs.Add(heroPos.x + offset.x);

            float side = MushroomGuardMath.GuardSide(heroPos.x, xs, 1f);
            var spot = MushroomGuardMath.GuardSpot(heroPos, side, mushroom.guardDistance);
            var vfx = new MushroomGuardVfx(mushroom, _petRenderer);
            Vector3 Hat() => BonePoint(mushroom.hatBone, mushroom.hatOffset);

            SetFacing(side > 0f);
            var shots = new List<UniTask>();
            for (int i = 0; i < killOffsets.Length; i++)
                shots.Add(ShootAtHatAsync(heroPos + killOffsets[i], bulletLeadTime + i * bulletStagger, mushroom, vfx, Hat, ct));

            await HopAsync(home, spot, mushroom, ct);
            vfx.Land(spot);
            Play(mushroom.anims.protect, false, 1f);
            vfx.StartAura(Hat, ct);
            try
            {
                await UniTask.WhenAll(shots);
                await UniTask.Delay(System.TimeSpan.FromSeconds(0.3f), cancellationToken: ct);
            }
            finally
            {
                vfx.StopAura();
            }

            var idle = Play(mushroom.anims.idle, true, 1f);
            if (idle != null) idle.MixDuration = mushroom.deflateDuration;
            await UniTask.Delay(System.TimeSpan.FromSeconds(mushroom.deflateDuration), cancellationToken: ct);
            SetFacing(home.x >= _pet.position.x);
            await HopAsync(spot, home, mushroom, ct);
            Play(mushroom.anims.idle, true, 1f);
        }

        private async UniTask HopAsync(Vector3 from, Vector3 to, MushroomBuddyPetSO mushroom, CancellationToken ct)
        {
            Play(mushroom.anims.move, true, 1f);
            for (float t = 0f; t < mushroom.guardHopDuration; t += Time.deltaTime)
            {
                _pet.position = PetArc.Evaluate(from, to, mushroom.guardHopHeight, t / mushroom.guardHopDuration);
                await UniTask.Yield(PlayerLoopTiming.Update, ct);
            }

            _pet.position = to;
        }

        private async UniTask ShootAtHatAsync(Vector3 from, float delay, MushroomBuddyPetSO mushroom, MushroomGuardVfx vfx,
            System.Func<Vector3> hat, CancellationToken ct)
        {
            await UniTask.Delay(System.TimeSpan.FromSeconds(delay), cancellationToken: ct);
            if (previewBullet != null)
            {
                var bullet = Instantiate(previewBullet, from, Quaternion.identity);
                PetVfx.MatchSorting(bullet, _petRenderer);
                try
                {
                    while ((bullet.transform.position - hat()).sqrMagnitude > 0.01f)
                    {
                        bullet.transform.position = Vector3.MoveTowards(bullet.transform.position, hat(), bulletSpeed * Time.deltaTime);
                        await UniTask.Yield(PlayerLoopTiming.Update, ct);
                    }
                }
                finally
                {
                    Destroy(bullet);
                }
            }

            vfx.Impact(hat(), from);
            _status = "BLOCK";
            await BounceAsync(mushroom, from, ct);
        }

        private async UniTask BounceAsync(MushroomBuddyPetSO mushroom, Vector3 from, CancellationToken ct)
        {
            var baseScale = new Vector3(Mathf.Abs(_pet.localScale.x), _pet.localScale.y, _pet.localScale.z);
            var basePos = _pet.position;
            float push = Mathf.Sign(basePos.x - from.x) * mushroom.bounceKnockback;
            for (float t = 0f; t < mushroom.bounceDuration; t += Time.deltaTime)
            {
                float k = Mathf.Sin(t / mushroom.bounceDuration * Mathf.PI);
                var scale = Vector2.Lerp(Vector2.one, mushroom.bounceScale, k);
                _pet.localScale = new Vector3(Mathf.Sign(_pet.localScale.x) * baseScale.x * scale.x, baseScale.y * scale.y, baseScale.z);
                _pet.position = basePos + Vector3.right * (push * k);
                await UniTask.Yield(PlayerLoopTiming.Update, ct);
            }

            _pet.localScale = new Vector3(Mathf.Sign(_pet.localScale.x) * baseScale.x, baseScale.y, baseScale.z);
            _pet.position = basePos;
        }

        // Reaper: quái giả = hero nhuộm tối ở killOffsets. Phase đầu (không camera) rồi bản gọn.
        private async UniTask HarvestAsync(MiniReaperPetSO reaper, CancellationToken ct)
        {
            var vfx = new ReaperHarvestVfx(reaper, _hero.GetComponent<MeshRenderer>());
            var home = _pet.position;
            var dummies = new List<SkeletonAnimation>();
            Vector3 Body() => _pet.position + (Vector3)reaper.bodyOffset;
            Vector3 Aim(SkeletonAnimation d) => d.transform.position + Vector3.up * heroCenterHeight * 0.6f;
            try
            {
                foreach (var offset in killOffsets)
                    dummies.Add(SpawnDummy(_hero.transform.position + offset));

                _status = "Harvest phase 1";
                SetFacing(dummies[0].transform.position.x >= _pet.position.x);
                vfx.Summon(Body());
                await UniTask.Delay(System.TimeSpan.FromSeconds(reaper.summonDuration), cancellationToken: ct);
                vfx.Puff(Body());
                _pet.gameObject.SetActive(false);

                using var orbitCts = CancellationTokenSource.CreateLinkedTokenSource(ct);
                vfx.OrbitLoopAsync(Body, orbitCts.Token).Forget();
                var captures = new List<UniTask>();
                foreach (var dummy in dummies)
                {
                    var target = dummy.transform.position;
                    await UniTask.Delay(System.TimeSpan.FromSeconds(reaper.cameraMoveDuration), cancellationToken: ct);
                    _pet.position = ReaperMath.StandPoint(target, _hero.transform.position.x, 0.4f, reaper.standDistance, reaper.standHeight);
                    _pet.gameObject.SetActive(true);
                    SetFacing(target.x >= _pet.position.x);
                    vfx.Puff(Body());

                    var entry = Play(reaper.anims.skill, false, 1f);
                    await UniTask.Delay(System.TimeSpan.FromSeconds(reaper.skillFeedback.fallbackHitDelay), cancellationToken: ct);
                    vfx.Beam(Body(), Aim(dummy));
                    vfx.Hit(Aim(dummy));
                    captures.Add(UniTask.WhenAll(DummyDieAsync(dummy, ct), vfx.CaptureSoulAsync(Aim(dummy), Body, ct)));
                    if (entry != null)
                        await UniTask.WaitUntil(() => entry.IsComplete, cancellationToken: ct);
                    await UniTask.Delay(System.TimeSpan.FromSeconds(reaper.perEnemyGap), cancellationToken: ct);
                    vfx.Puff(Body());
                    _pet.gameObject.SetActive(false);
                }

                await UniTask.Delay(System.TimeSpan.FromSeconds(reaper.cameraMoveDuration), cancellationToken: ct);
                _pet.position = home;
                _pet.gameObject.SetActive(true);
                SetFacing(_hero.transform.position.x >= home.x);
                vfx.Puff(Body());
                Play(reaper.anims.idle, true, 1f);
                await UniTask.WhenAll(captures);
                orbitCts.Cancel();
                await vfx.ReleaseOrbitAsync(() => HeroCenter, ct);
                _status = "+N";
                await UniTask.Delay(System.TimeSpan.FromSeconds(1f), cancellationToken: ct);

                _status = "Harvest phase 2+";
                foreach (var dummy in dummies)
                {
                    dummy.gameObject.SetActive(true);
                    dummy.transform.localScale = Vector3.one * heroScale * 0.8f;
                }

                SetFacing(dummies[0].transform.position.x >= _pet.position.x);
                Play(reaper.anims.skill, false, 1f);
                await UniTask.Delay(System.TimeSpan.FromSeconds(reaper.skillFeedback.fallbackHitDelay), cancellationToken: ct);
                var flights = new List<UniTask>();
                for (int i = 0; i < dummies.Count; i++)
                    flights.Add(QuickHarvestAsync(dummies[i], i * reaper.soulStagger, vfx, Body, Aim(dummies[i]), ct));
                await UniTask.WhenAll(flights);
                Play(reaper.anims.idle, true, 1f);
            }
            finally
            {
                vfx.Dispose();
                foreach (var dummy in dummies)
                    if (dummy != null) Destroy(dummy.gameObject);
                if (_pet != null) _pet.gameObject.SetActive(true);
            }
        }

        private async UniTask WinVisualAsync(CancellationToken ct)
        {
            var win = Instantiate(pet.winVisualPrefab, transform).transform;
            try
            {
                win.position = _pet.position;
                var s = win.localScale;
                win.localScale = new Vector3(Mathf.Abs(s.x) * Mathf.Sign(_pet.localScale.x), s.y, s.z);
                var skeleton = win.GetComponentInChildren<SkeletonAnimation>();
                var meshRenderer = skeleton.GetComponent<MeshRenderer>();
                meshRenderer.sortingLayerName = GameConst.EntitySortingLayer;
                meshRenderer.sortingOrder = _petRenderer.sortingOrder;
                if (pet.winVfx != null)
                {
                    var vfx = Instantiate(pet.winVfx, win);
                    vfx.transform.localPosition = pet.winVfxOffset;
                    PetVfx.MatchSorting(vfx, meshRenderer);
                }

                _pet.gameObject.SetActive(false);
                if (!string.IsNullOrEmpty(pet.anims.win) && skeleton.Skeleton.Data.FindAnimation(pet.anims.win) != null)
                    skeleton.AnimationState.SetAnimation(0, pet.anims.win, true);
                await UniTask.Delay(System.TimeSpan.FromSeconds(winDuration), cancellationToken: ct);
            }
            finally
            {
                if (win != null) Destroy(win.gameObject);
                if (_pet != null) _pet.gameObject.SetActive(true);
            }
        }

        // Dragon: thùng giả = hero nhuộm tối ở killOffsets. Phase đầu (bay lên, sóng âm chậm, không camera) rồi bản gọn.
        private async UniTask DragonRoarAsync(DominanceDragonPetSO dragon, CancellationToken ct)
        {
            var vfx = new DragonRoarVfx(dragon, _hero.GetComponent<MeshRenderer>());
            var home = _pet.position;
            var dummies = new List<SkeletonAnimation>();
            try
            {
                foreach (var offset in killOffsets)
                    dummies.Add(SpawnDummy(_hero.transform.position + offset));

                for (int phase = 0; phase < 2; phase++)
                {
                    bool full = phase == 0;
                    _status = full ? "Roar phase 1" : "Roar phase 2+";
                    var aim = dummies[0].transform.position;
                    foreach (var d in dummies)
                        if ((d.transform.position - _hero.transform.position).sqrMagnitude > (aim - _hero.transform.position).sqrMagnitude)
                            aim = d.transform.position;

                    bool faceRight = aim.x >= _hero.transform.position.x;
                    var stand = full ? DragonMath.StandPoint(_hero.transform.position, faceRight, dragon.standOffset) : home;
                    SetFacing(faceRight);
                    var cam = full ? UnityEngine.Camera.main : null;
                    var camHome = cam != null ? cam.transform.position : Vector3.zero;
                    if (cam != null)
                        cam.transform.DOMove(new Vector3(stand.x, stand.y, camHome.z), dragon.cameraCloseDuration).SetEase(dragon.cameraPanEase);
                    if (full)
                        await MovePetAsync(home, stand, dragon.flyDuration, ct);

                    var mouth = BonePoint(dragon.mouthBone, dragon.mouthOffset);
                    vfx.Charge(mouth);
                    var entry = Play(dragon.anims.skill, false, 1f);
                    await UniTask.Delay(System.TimeSpan.FromSeconds(dragon.skillFeedback.fallbackHitDelay), cancellationToken: ct);

                    mouth = BonePoint(dragon.mouthBone, dragon.mouthOffset);
                    float duration = full ? dragon.waveTravelDuration : dragon.quickWaveDuration;
                    vfx.Burst(mouth, aim);
                    var points = new List<Vector2>();
                    foreach (var d in dummies)
                        points.Add(d.transform.position);
                    if (!full)
                        vfx.Buff(HeroCenter);
                    if (cam != null)
                        cam.transform.DOMove(new Vector3(aim.x, aim.y, camHome.z), duration).SetEase(dragon.cameraPanEase);
                    await vfx.SweepAsync(mouth, aim, duration, dragon.cameraPanEase,
                        cam != null ? () => cam.transform.position : null, points, i =>
                    {
                        vfx.Impact(dummies[i].transform.position);
                        DragonHitDummyAsync(dummies[i], 0f, ct).Forget();
                    }, ct);
                    if (cam != null)
                    {
                        await UniTask.Delay(System.TimeSpan.FromSeconds(dragon.cameraEndHold), cancellationToken: ct);
                        await cam.transform.DOMove(camHome, dragon.cameraReturnDuration).SetEase(dragon.cameraReturnEase)
                            .ToUniTask(cancellationToken: ct);
                    }
                    if (entry != null)
                        await UniTask.WaitUntil(() => entry.IsComplete, cancellationToken: ct);
                    Play(dragon.anims.idle, true, 1f);

                    if (full)
                    {
                        vfx.Buff(HeroCenter);
                        await MovePetAsync(stand, home, dragon.flyDuration, ct);
                    }
                    await UniTask.Delay(System.TimeSpan.FromSeconds(1f), cancellationToken: ct);
                }
            }
            finally
            {
                foreach (var dummy in dummies)
                    if (dummy != null) Destroy(dummy.gameObject);
                if (_pet != null) _pet.position = home;
            }
        }

        // Phoenix: hero giả ngã → phượng hoàng bay tới, dang cánh, hero được nâng lên rồi đáp (không camera, timeScale theo previewer).
        private async UniTask RebirthAsync(RedPhoenixPetSO phoenix, CancellationToken ct)
        {
            var vfx = new PhoenixRebirthVfx(phoenix, _hero.GetComponent<MeshRenderer>());
            var home = _pet.position;
            var heroBase = _hero.transform.localPosition;
            try
            {
                _status = "Rebirth";
                SpineAnimationUtility.TryPlayLoop(_hero, "die");
                await UniTask.Delay(System.TimeSpan.FromSeconds(0.6f), cancellationToken: ct);

                var feet = _hero.transform.position;
                SetFacing(feet.x >= _pet.position.x);
                vfx.Gather(_pet.position + (Vector3)phoenix.bodyOffset);
                Play(phoenix.anims.move, true, 1f);
                await MovePetAsync(home, feet + (Vector3)phoenix.hoverOffset, phoenix.hoverFlyDuration, ct);

                vfx.FeatherRain(_pet.position);
                var entry = Play(phoenix.anims.revive, false, 1f);
                await UniTask.Delay(System.TimeSpan.FromSeconds(phoenix.reviveFeedback.fallbackHitDelay), cancellationToken: ct);
                vfx.Rebirth(feet);
                for (float t = 0f; t < phoenix.liftDuration; t += Time.deltaTime)
                {
                    _hero.transform.localPosition = heroBase + Vector3.up * PhoenixMath.LiftAt(t / phoenix.liftDuration, phoenix.liftHeight);
                    await UniTask.Yield(PlayerLoopTiming.Update, ct);
                }

                SpineAnimationUtility.TryPlayLoop(_hero, "idle");
                vfx.Revived(HeroCenter);
                for (float t = 0f; t < phoenix.dropDuration; t += Time.deltaTime)
                {
                    _hero.transform.localPosition = heroBase + Vector3.up * PhoenixMath.DropAt(t / phoenix.dropDuration, phoenix.liftHeight);
                    await UniTask.Yield(PlayerLoopTiming.Update, ct);
                }
                _hero.transform.localPosition = heroBase;
                vfx.Land(feet);

                if (entry != null)
                    await UniTask.WaitUntil(() => entry.IsComplete, cancellationToken: ct);
                SetFacing(home.x >= _pet.position.x);
                Play(phoenix.anims.move, true, 1f);
                await MovePetAsync(_pet.position, home, phoenix.hoverFlyDuration, ct);
                Play(phoenix.anims.idle, true, 1f);
            }
            finally
            {
                if (_hero != null)
                {
                    _hero.transform.localPosition = heroBase;
                    SpineAnimationUtility.TryPlayLoop(_hero, "idle");
                }
                if (_pet != null) _pet.position = home;
            }
        }

        private async UniTask MovePetAsync(Vector3 from, Vector3 to, float duration, CancellationToken ct)
        {
            for (float t = 0f; t < duration; t += Time.deltaTime)
            {
                float k = t / duration;
                _pet.position = Vector3.Lerp(from, to, k * k * (3f - 2f * k));
                await UniTask.Yield(PlayerLoopTiming.Update, ct);
            }
            _pet.position = to;
        }

        private async UniTask DragonHitDummyAsync(SkeletonAnimation dummy, float delay, CancellationToken ct)
        {
            if (delay > 0f)
                await UniTask.Delay(System.TimeSpan.FromSeconds(delay), cancellationToken: ct);
            dummy.transform.localScale = Vector3.one * heroScale * 0.72f;
            await UniTask.Delay(System.TimeSpan.FromSeconds(0.12f), cancellationToken: ct);
            dummy.transform.localScale = Vector3.one * heroScale * 0.8f;
        }

        private async UniTask QuickHarvestAsync(SkeletonAnimation dummy, float delay, ReaperHarvestVfx vfx,
            System.Func<Vector3> body, Vector3 aim, CancellationToken ct)
        {
            await UniTask.Delay(System.TimeSpan.FromSeconds(delay), cancellationToken: ct);
            vfx.Beam(body(), aim);
            vfx.Hit(aim);
            await UniTask.WhenAll(DummyDieAsync(dummy, ct), vfx.FlySoulAsync(aim, () => HeroCenter, ct));
        }

        private SkeletonAnimation SpawnDummy(Vector3 at)
        {
            var dummy = SkeletonAnimation.NewSkeletonAnimationGameObject(heroSkeleton);
            dummy.name = "EnemyDummy";
            dummy.transform.SetParent(transform, false);
            dummy.transform.position = at;
            dummy.transform.localScale = Vector3.one * heroScale * 0.8f;
            dummy.Skeleton.SetColor(new Color(0.45f, 0.35f, 0.5f, 1f));
            var meshRenderer = dummy.GetComponent<MeshRenderer>();
            meshRenderer.sortingLayerName = GameConst.EntitySortingLayer;
            meshRenderer.sortingOrder = 99;
            SpineAnimationUtility.TryPlayLoop(dummy, "idle");
            return dummy;
        }

        private static async UniTask DummyDieAsync(SkeletonAnimation dummy, CancellationToken ct)
        {
            var start = dummy.transform.localScale;
            for (float t = 0f; t < 0.4f; t += Time.deltaTime)
            {
                dummy.transform.localScale = new Vector3(start.x, start.y * (1f - t / 0.4f), start.z);
                await UniTask.Yield(PlayerLoopTiming.Update, ct);
            }

            dummy.gameObject.SetActive(false);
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
