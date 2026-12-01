#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using HeroTower.Entities;
using Sirenix.OdinInspector;
using Spine.Unity;
using UnityEngine;

namespace HeroTower.ToolEditor
{
    // Scene test: dựng hero mặc định + chạy từng đòn của WeaponDataSO với VFX y như PlayerWeaponVFXController
    // (vfxEvents / releaseVfxEvents / finalReleaseVfxEvents, attachToBowAnchor). Không dính logic game.
    public class WeaponSpineVfxBench : MonoBehaviour
    {
        [Header("Hero (giống Player/Model trong Main)")]
        [SerializeField] private SkeletonDataAsset heroSkeleton;
        [SerializeField] private string clothesSkin = "clothes/original";
        [SerializeField] private float modelScale = 0.7f;
        [Tooltip("Scale local của SlotVFX dưới Model (Main: 2.86 → world 2).")]
        [SerializeField] private float slotLocalScale = 2.86f;
        [SerializeField] private string bowAnchorBone = "charge_point";
        [SerializeField] private string idleAnim = "idle";

        [Header("Đòn")]
        [SerializeField] private List<WeaponDataSO> weapons = new();
        [SerializeField] private int weaponIndex;
        [SerializeField] private AttackVariant variant = AttackVariant.A;
        [SerializeField, Range(0.05f, 2f)] private float timeScale = 1f;
        [SerializeField] private bool loop;
        [SerializeField, Min(0f)] private float loopGap = 0.8f;

        [Header("Xem lẻ từng VFX (đặt ở SlotVFX)")]
        [SerializeField] private List<GameObject> singleVfx = new();
        [SerializeField] private Vector3 singleVfxOffset = new(0f, 1f, 0f);
        [SerializeField] private float singleVfxScale = 0.3f;

        private SkeletonAnimation _hero;
        private Transform _slot;
        private Transform _bowAnchor;
        private readonly Dictionary<WeaponAttackVFXEvent, GameObject> _instances = new();
        private readonly HashSet<WeaponAttackVFXEvent> _ended = new();
        private Coroutine _routine;

        private WeaponDataSO Weapon => weapons.Count == 0 ? null : weapons[Mathf.Clamp(weaponIndex, 0, weapons.Count - 1)];

        private void Start()
        {
            BuildHero();
            PlayAttack();
        }

        private void Update() => Time.timeScale = timeScale;

        private void OnDisable() => Time.timeScale = 1f;

        private void BuildHero()
        {
            var model = new GameObject("Model").transform;
            model.SetParent(transform, false);
            model.localScale = Vector3.one * modelScale;

            _hero = SkeletonAnimation.AddToGameObject(new GameObject("Hero"), heroSkeleton);
            _hero.transform.SetParent(model, false);
            _hero.Initialize(true);
            _hero.GetComponent<MeshRenderer>().sortingLayerName = "Player";

            _slot = new GameObject("SlotVFX").transform;
            _slot.SetParent(model, false);
            _slot.localScale = Vector3.one * slotLocalScale;

            var follower = new GameObject("BowVfxAnchor").AddComponent<BoneFollower>();
            follower.transform.SetParent(_hero.transform, false);
            follower.skeletonRenderer = _hero;
            follower.boneName = bowAnchorBone;
            follower.followBoneRotation = false;
            follower.followSkeletonFlip = false;
            follower.followZPosition = false;
            follower.Initialize();
            _bowAnchor = follower.transform;
        }

        [Button("Play Attack (weapon + variant)"), GUIColor(0.4f, 0.8f, 0.4f)]
        private void PlayAttack()
        {
            if (!Application.isPlaying || _hero == null) return;
            Restart(AttackLoopRoutine());
        }

        [Button("Weapon kế tiếp")]
        private void NextWeapon()
        {
            if (weapons.Count == 0) return;
            weaponIndex = (weaponIndex + 1) % weapons.Count;
            PlayAttack();
        }

        [Button("Variant kế tiếp (A → B → C → Chest)")]
        private void NextVariant()
        {
            variant = (AttackVariant)(((int)variant + 1) % System.Enum.GetValues(typeof(AttackVariant)).Length);
            PlayAttack();
        }

        [Button("Xem lẻ VFX theo index")]
        private void PlaySingle(int index)
        {
            if (!Application.isPlaying || _hero == null || index < 0 || index >= singleVfx.Count || singleVfx[index] == null) return;
            Stop();
            var go = Instantiate(singleVfx[index], _slot);
            go.transform.localPosition = singleVfxOffset;
            go.transform.localScale = Vector3.one * singleVfxScale;
            Destroy(go, 5f);
        }

        [Button("Stop"), GUIColor(1f, 0.6f, 0.3f)]
        private void Stop()
        {
            StopAllCoroutines();
            _routine = null;
            ClearInstances();
            _hero?.AnimationState.SetAnimation(0, idleAnim, true);
        }

        private void Restart(IEnumerator routine)
        {
            Stop();
            _routine = StartCoroutine(routine);
        }

        private IEnumerator AttackLoopRoutine()
        {
            do
            {
                var weapon = Weapon;
                var sequence = weapon != null ? weapon.GetAttackSequence(variant) : null;
                if (sequence == null || !sequence.HasSteps)
                {
                    Debug.LogWarning($"[WeaponSpineVfxBench] {weapon?.name} không có đòn {variant}.");
                    yield break;
                }

                ApplySkin(weapon);
                ClearInstances();
                Debug.Log($"[WeaponSpineVfxBench] {weapon.name} — {variant} ({sequence.steps.Count} step)");

                foreach (var step in sequence.steps)
                    if (step != null) yield return StepRoutine(step);

                _hero.AnimationState.SetAnimation(0, idleAnim, true);
                if (loop) yield return new WaitForSeconds(loopGap);
            } while (loop);

            _routine = null;
        }

        private IEnumerator StepRoutine(WeaponAttackStep step)
        {
            Spawn(step.vfxEvents);
            Spawn(step.releaseVfxEvents);
            Spawn(step.finalReleaseVfxEvents);

            var anim = _hero.Skeleton.Data.FindAnimation(step.animationName);
            int totalReleases = anim != null ? CountEvents(anim, "arrow_release") : 0;
            int releases = 0;

            Play(step.vfxEvents);

            if (anim == null)
            {
                Debug.LogWarning($"[WeaponSpineVfxBench] Thiếu anim '{step.animationName}', chờ fallbackDuration.");
                yield return new WaitForSeconds(step.fallbackDuration);
            }
            else
            {
                bool done = false;
                var entry = _hero.AnimationState.SetAnimation(0, anim, false);
                entry.Event += (_, e) =>
                {
                    if (e.Data.Name != "arrow_release") return;
                    releases++;
                    bool isFinal = step.HasFinalShot && releases == totalReleases;
                    Play(isFinal ? step.finalReleaseVfxEvents : step.releaseVfxEvents);
                };
                entry.Complete += _ => done = true;
                entry.Interrupt += _ => done = true;
                while (!done) yield return null;
            }

            EndStep(step.vfxEvents);
            EndStep(step.releaseVfxEvents);
            EndStep(step.finalReleaseVfxEvents);
        }

        private static int CountEvents(Spine.Animation anim, string name)
        {
            int count = 0;
            foreach (var timeline in anim.Timelines)
                if (timeline is Spine.EventTimeline events)
                    foreach (var e in events.Events)
                        if (e.Data.Name == name) count++;
            return count;
        }

        private void ApplySkin(WeaponDataSO weapon)
        {
            var data = _hero.Skeleton.Data;
            var skin = new Spine.Skin("bench");
            var clothes = data.FindSkin(clothesSkin);
            var weaponSkin = data.FindSkin(weapon.GetSkinNameOrDefault());
            if (clothes != null) skin.AddSkin(clothes);
            if (weaponSkin != null) skin.AddSkin(weaponSkin);
            _hero.Skeleton.SetSkin(skin);
            _hero.Skeleton.SetSlotsToSetupPose();
        }

        private void Spawn(List<WeaponAttackVFXEvent> events)
        {
            if (events == null) return;
            foreach (var evt in events)
            {
                if (evt?.vfxPrefab == null || _instances.ContainsKey(evt)) continue;
                var parent = evt.attachToBowAnchor && _bowAnchor != null ? _bowAnchor : _slot;
                var go = Instantiate(evt.vfxPrefab, parent);
                go.SetActive(false);
                _instances.Add(evt, go);
            }
        }

        private void Play(List<WeaponAttackVFXEvent> events)
        {
            if (events == null) return;
            foreach (var evt in events)
            {
                if (evt == null) continue;
                _ended.Remove(evt);
                StartCoroutine(PlayEvent(evt));
            }
        }

        private IEnumerator PlayEvent(WeaponAttackVFXEvent evt)
        {
            if (!_instances.TryGetValue(evt, out var go) || go == null) yield break;
            if (evt.delay > 0f) yield return new WaitForSeconds(evt.delay);
            if (go == null || (evt.disableOnStepEnd && _ended.Contains(evt))) yield break;

            go.transform.localPosition = evt.offset;
            go.transform.localRotation = Quaternion.Euler(evt.localRotation);
            go.transform.localScale = evt.localScale;
            go.SetActive(false);
            evt.PrepareParticlePlayback(go);
            go.SetActive(true);

            if (evt.autoDisableAfter > 0f)
            {
                yield return new WaitForSeconds(evt.autoDisableAfter);
                if (go != null) go.SetActive(false);
            }
        }

        private void EndStep(List<WeaponAttackVFXEvent> events)
        {
            if (events == null) return;
            foreach (var evt in events)
            {
                if (evt == null || !evt.disableOnStepEnd) continue;
                _ended.Add(evt);
                if (_instances.TryGetValue(evt, out var go) && go != null) go.SetActive(false);
            }
        }

        private void ClearInstances()
        {
            foreach (var go in _instances.Values)
                if (go != null) Destroy(go);
            _instances.Clear();
            _ended.Clear();
        }
    }
}
#endif
