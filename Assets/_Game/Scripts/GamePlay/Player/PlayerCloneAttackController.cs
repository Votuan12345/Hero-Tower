using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using HeroTower.Core;
using HeroTower.Entities;
using HeroTower.Hero;
using HeroTower.Shared;
using Spine;
using Spine.Unity;
using UnityEngine;
using Object = UnityEngine.Object;

namespace HeroTower.Player
{
    // Chỉ dựng hình phân thân theo ClonePlan; hit của phân thân do PlayerAttackPipeline lên lịch.
    public sealed class PlayerCloneAttackController : IDisposable
    {
        private const string TintShaderName = "Spine/Skeleton Tint";
        private const float SmokeLifetime = 2f;
        private const float DefaultVfxLifetime = 2f;
        private static readonly int ColorId = Shader.PropertyToID("_Color");
        private static readonly int BlackId = Shader.PropertyToID("_Black");

        private readonly PlayerSpineAnimator _spine;
        private readonly PlayerAppearanceController _appearance;
        private readonly Transform _vfxSlot;
        private readonly Dictionary<Material, Material> _goldMaterials = new();
        private readonly HashSet<GameObject> _alive = new();
        private readonly CancellationTokenSource _disposeCts = new();
        private bool _shaderMissingLogged;

        public PlayerCloneAttackController(PlayerSpineAnimator spine, PlayerAppearanceController appearance, Transform vfxSlot)
        {
            _spine = spine;
            _appearance = appearance;
            _vfxSlot = vfxSlot;
        }

        public void Play(IReadOnlyList<ClonePlan> plans, CloneAttackConfigSO config, Vector3 target, CancellationToken ct)
        {
            var heroSkel = _spine != null ? _spine.SkeletonAnimation : null;
            if (heroSkel == null || plans == null || plans.Count == 0 || config == null) return;
            if (_disposeCts.IsCancellationRequested) return;

            PrepareGoldMaterials(heroSkel.SkeletonDataAsset, config);

            var heroTransform = heroSkel.transform;
            var context = new CloneContext
            {
                HeroSkeleton = heroSkel,
                Feet = heroTransform.position,
                Target = target,
                HeroFacesRight = heroTransform.lossyScale.x < 0f,
                VfxSlotRelative = _vfxSlot != null
                    ? heroTransform.worldToLocalMatrix * _vfxSlot.localToWorldMatrix
                    : Matrix4x4.identity,
                HeroRenderer = heroSkel.GetComponent<MeshRenderer>(),
                Config = config,
            };

            var linked = CancellationTokenSource.CreateLinkedTokenSource(ct, _disposeCts.Token);
            foreach (var plan in plans)
                RunCloneAsync(plan, context, linked.Token).Forget();
            DisposeAfterAsync(linked, plans).Forget();
        }

        public void Dispose()
        {
            if (!_disposeCts.IsCancellationRequested) _disposeCts.Cancel();
            _disposeCts.Dispose();

            foreach (var go in _alive)
                if (go != null) Object.Destroy(go);
            _alive.Clear();

            foreach (var material in _goldMaterials.Values)
                if (material != null) Object.Destroy(material);
            _goldMaterials.Clear();
        }

        private struct CloneContext
        {
            public SkeletonAnimation HeroSkeleton;
            public Vector3 Feet;
            public Vector3 Target;
            public bool HeroFacesRight;
            public Matrix4x4 VfxSlotRelative;
            public MeshRenderer HeroRenderer;
            public CloneAttackConfigSO Config;
        }

        private async UniTaskVoid RunCloneAsync(ClonePlan plan, CloneContext context, CancellationToken ct)
        {
            GameObject cloneObject = null;
            var config = context.Config;
            var speed = Mathf.Max(0.01f, config.animSpeed);

            try
            {
                await DelayAsync(plan.AppearTime, ct);

                var clone = SkeletonAnimation.NewSkeletonAnimationGameObject(context.HeroSkeleton.SkeletonDataAsset, true);
                cloneObject = clone.gameObject;
                cloneObject.name = $"HeroClone_{plan.Index + 1}";
                _alive.Add(cloneObject);

                var position = CloneLayout.Position(context.Feet, context.Target, plan.Entry.positionFraction);
                var facesRight = CloneLayout.FacesRight(position, context.Target, context.HeroFacesRight);
                var heroScale = context.HeroSkeleton.transform.lossyScale;
                cloneObject.transform.SetPositionAndRotation(position, context.HeroSkeleton.transform.rotation);
                cloneObject.transform.localScale =
                    new Vector3((facesRight ? -1f : 1f) * Mathf.Abs(heroScale.x), heroScale.y, heroScale.z) * config.scale;

                ApplySkin(clone, plan.Entry.attackWeapon);
                foreach (var pair in _goldMaterials)
                    clone.CustomMaterialOverride[pair.Key] = pair.Value;
                ApplySorting(clone, context.HeroRenderer, config.sortingOffset - plan.Index);

                var vfxSlot = new GameObject("VfxSlot").transform;
                vfxSlot.SetParent(cloneObject.transform, false);
                vfxSlot.localPosition = context.VfxSlotRelative.GetColumn(3);
                vfxSlot.localRotation = context.VfxSlotRelative.rotation;
                vfxSlot.localScale = context.VfxSlotRelative.lossyScale;

                clone.timeScale = speed;
                clone.Skeleton.A = 0f;
                SpawnSmoke(config, position, ct);
                FadeAsync(clone, 0f, 1f, config.fadeIn, ct).Forget();

                var now = plan.AppearTime;
                var data = clone.Skeleton.Data;
                for (int i = 0; i < plan.Steps.Count; i++)
                {
                    var stepPlan = plan.Steps[i];
                    await DelayAsync(stepPlan.StartTime - now, ct);
                    now = stepPlan.StartTime;

                    var animation = data.FindAnimation(stepPlan.Step.animationName);
                    if (animation == null) continue;
                    var entry = clone.AnimationState.SetAnimation(0, animation, false);
                    if (i == 0) entry.MixDuration = 0f;

                    PlayStepVfx(stepPlan.Step, vfxSlot, config, speed, ct);
                }

                await DelayAsync(plan.EndTime - now + config.hold, ct);
                SpawnSmoke(config, cloneObject.transform.position, ct);
                await FadeAsync(clone, 1f, 0f, config.fadeOut, ct);
            }
            catch (OperationCanceledException)
            {
            }
            finally
            {
                if (cloneObject != null)
                {
                    _alive.Remove(cloneObject);
                    Object.Destroy(cloneObject);
                }
            }
        }

        private void ApplySkin(SkeletonAnimation clone, WeaponDataSO weapon)
        {
            var skeleton = clone.Skeleton;
            var skin = new Skin("clone_combo");
            AddSkin(skeleton.Data, skin, _appearance != null ? _appearance.CurrentClothesSkinName : null);
            AddSkin(skeleton.Data, skin, weapon != null ? weapon.GetSkinNameOrDefault() : null);
            skeleton.SetSkin(skin);
            skeleton.SetSlotsToSetupPose();
        }

        private static void AddSkin(SkeletonData data, Skin target, string skinName)
        {
            if (string.IsNullOrEmpty(skinName)) return;
            var skin = data.FindSkin(skinName);
            if (skin != null) target.AddSkin(skin);
            else GameLogger.LogWarning($"[CloneAttack] Skin not found: '{skinName}'");
        }

        private static void ApplySorting(SkeletonAnimation clone, MeshRenderer heroRenderer, int offset)
        {
            if (heroRenderer == null) return;
            var renderer = clone.GetComponent<MeshRenderer>();
            renderer.sortingLayerID = heroRenderer.sortingLayerID;
            renderer.sortingOrder = heroRenderer.sortingOrder + offset;
        }

        private void PlayStepVfx(WeaponAttackStep step, Transform vfxSlot, CloneAttackConfigSO config, float speed, CancellationToken ct)
        {
            if (config.vfxMode == CloneVfxMode.None || step.vfxEvents == null) return;

            WeaponAttackVFXEvent last = null;
            foreach (var vfxEvent in step.vfxEvents)
            {
                if (vfxEvent?.vfxPrefab == null) continue;
                if (config.vfxMode == CloneVfxMode.All)
                    PlayVfxAsync(vfxEvent, vfxSlot, config.vfxScale, speed, ct).Forget();
                else if (last == null || vfxEvent.delay >= last.delay)
                    last = vfxEvent;
            }

            if (last != null)
                PlayVfxAsync(last, vfxSlot, config.vfxScale, speed, ct).Forget();
        }

        private async UniTaskVoid PlayVfxAsync(WeaponAttackVFXEvent vfxEvent, Transform slot, float scale, float speed, CancellationToken ct)
        {
            GameObject instance = null;
            try
            {
                await DelayAsync(vfxEvent.delay / speed, ct);
                if (slot == null) return;

                instance = Object.Instantiate(vfxEvent.vfxPrefab, slot);
                instance.transform.localPosition = vfxEvent.offset;
                instance.transform.localRotation = Quaternion.Euler(vfxEvent.localRotation);
                instance.transform.localScale = vfxEvent.localScale * scale;
                vfxEvent.PrepareParticlePlayback(instance);
                instance.SetActive(true);
                _alive.Add(instance);

                var lifetime = vfxEvent.autoDisableAfter > 0f ? vfxEvent.autoDisableAfter : DefaultVfxLifetime;
                await DelayAsync(lifetime, ct);
            }
            catch (OperationCanceledException)
            {
            }
            finally
            {
                if (instance != null)
                {
                    _alive.Remove(instance);
                    Object.Destroy(instance);
                }
            }
        }

        private void SpawnSmoke(CloneAttackConfigSO config, Vector3 position, CancellationToken ct)
        {
            if (config.smokePrefab == null) return;
            var smoke = Object.Instantiate(config.smokePrefab, position, Quaternion.Euler(0f, 90f, 0f));
            smoke.transform.localScale = Vector3.one * config.smokeScale;
            _alive.Add(smoke);
            DestroyLaterAsync(smoke, SmokeLifetime, ct).Forget();
        }

        private async UniTaskVoid DestroyLaterAsync(GameObject go, float delay, CancellationToken ct)
        {
            try
            {
                await DelayAsync(delay, ct);
            }
            catch (OperationCanceledException)
            {
            }
            finally
            {
                if (go != null)
                {
                    _alive.Remove(go);
                    Object.Destroy(go);
                }
            }
        }

        private static async UniTask FadeAsync(SkeletonAnimation skeleton, float from, float to, float duration, CancellationToken ct)
        {
            if (duration > 0f)
            {
                var elapsed = 0f;
                while (elapsed < duration)
                {
                    if (skeleton == null) return;
                    skeleton.Skeleton.A = Mathf.Lerp(from, to, elapsed / duration);
                    await UniTask.Yield(PlayerLoopTiming.Update, ct);
                    elapsed += Time.deltaTime;
                }
            }

            if (skeleton != null) skeleton.Skeleton.A = to;
        }

        private static async UniTaskVoid DisposeAfterAsync(CancellationTokenSource linked, IReadOnlyList<ClonePlan> plans)
        {
            var end = 0f;
            foreach (var plan in plans) end = Mathf.Max(end, plan.EndTime);
            try
            {
                await DelayAsync(end + 5f, linked.Token);
            }
            catch (OperationCanceledException)
            {
            }
            finally
            {
                linked.Dispose();
            }
        }

        private static UniTask DelayAsync(float seconds, CancellationToken ct) =>
            seconds > 0f ? UniTask.Delay(TimeSpan.FromSeconds(seconds), cancellationToken: ct) : UniTask.CompletedTask;

        private void PrepareGoldMaterials(SkeletonDataAsset dataAsset, CloneAttackConfigSO config)
        {
            if (dataAsset == null) return;

            var shader = config.tintShader != null ? config.tintShader : Shader.Find(TintShaderName);
            if (shader == null)
            {
                if (!_shaderMissingLogged) GameLogger.LogWarning($"[CloneAttack] Shader '{TintShaderName}' not found.");
                _shaderMissingLogged = true;
                return;
            }

            foreach (var atlas in dataAsset.atlasAssets)
            {
                if (atlas == null) continue;
                foreach (var source in atlas.Materials)
                {
                    if (source == null) continue;
                    if (!_goldMaterials.TryGetValue(source, out var gold) || gold == null)
                    {
                        gold = new Material(shader) { name = source.name + "_CloneGold", mainTexture = source.mainTexture };
                        _goldMaterials[source] = gold;
                    }
                    gold.SetColor(ColorId, config.tint);
                    gold.SetColor(BlackId, config.darkColor);
                }
            }
        }
    }
}
