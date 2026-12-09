using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using HeroTower.Entities;
using UnityEngine;

namespace HeroTower.Player
{
    public class PlayerWeaponVFXController
    {
        private readonly Transform _vfxSlot;
        private readonly Transform _bowVfxAnchor;

        public Transform BowVfxAnchor => _bowVfxAnchor;
        private readonly Dictionary<WeaponAttackVFXEvent, GameObject> _weaponVfxInstances = new();
        private readonly Dictionary<WeaponAttackVFXEvent, ParticleSystem> _weaponVfxPs = new();
        private readonly HashSet<WeaponAttackVFXEvent> _endedStepVfxEvents = new();
        private readonly Dictionary<WeaponAttackVFXEvent, int> _playVersions = new();

        public PlayerWeaponVFXController(Transform vfxSlot, Transform bowVfxAnchor = null)
        {
            _vfxSlot = vfxSlot;
            _bowVfxAnchor = bowVfxAnchor;
        }

        public void SwapCombatVFX(WeaponDataSO weaponData)
        {
            DestroySequenceVFX();

            if (weaponData == null) return;

            SpawnSequenceVFX(weaponData.attackA);
            SpawnSequenceVFX(weaponData.attackB);
            SpawnSequenceVFX(weaponData.attackC);
            SpawnSequenceVFX(weaponData.attackChest);
            SpawnSequenceVFX(weaponData.attackTrap);
        }

        public void PlayAttackStepVFX(WeaponAttackStep step, bool hasSequenceData, CancellationToken ct)
        {
            if (!hasSequenceData)
                return;

            PlayVFXEvents(step?.vfxEvents, ct);
        }

        public void PlayReleaseVFX(WeaponAttackStep step, bool isFinal, CancellationToken ct)
        {
            PlayVFXEvents(isFinal ? step?.finalReleaseVfxEvents : step?.releaseVfxEvents, ct);
        }

        public void PlayAttackMotionVFX(WeaponAttackStep step, CancellationToken ct)
        {
            PlayVFXEvents(step?.motion?.vfxEvents, ct);
        }

        public void DisableStepEndVFX(WeaponAttackStep step)
        {
            DisableStepEndVFXEvents(step?.vfxEvents);
            DisableStepEndVFXEvents(step?.motion?.vfxEvents);
            DisableStepEndVFXEvents(step?.releaseVfxEvents);
            DisableStepEndVFXEvents(step?.finalReleaseVfxEvents);
        }

        private void SpawnSequenceVFX(WeaponAttackSequence sequence)
        {
            if (sequence?.steps == null) return;

            foreach (var step in sequence.steps)
            {
                if (step == null) continue;

                SpawnVFXEvents(step.vfxEvents);
                SpawnVFXEvents(step.motion?.vfxEvents);
                SpawnVFXEvents(step.releaseVfxEvents);
                SpawnVFXEvents(step.finalReleaseVfxEvents);
            }
        }

        private void SpawnVFXEvents(IReadOnlyList<WeaponAttackVFXEvent> events)
        {
            if (events == null) return;

            foreach (var evt in events)
            {
                if (evt?.vfxPrefab == null || _weaponVfxInstances.ContainsKey(evt)) continue;

                var parent = evt.attachToBowAnchor && _bowVfxAnchor != null ? _bowVfxAnchor : _vfxSlot;
                var go = UnityEngine.Object.Instantiate(evt.vfxPrefab, parent);
                go.transform.localPosition = evt.offset;
                go.transform.localRotation = Quaternion.Euler(evt.localRotation);
                go.transform.localScale = evt.localScale;

                go.SetActive(false);
                
                _weaponVfxInstances.Add(evt, go);
                
                var ps = go.GetComponent<ParticleSystem>();
                
                if (ps == null)
                    ps = go.GetComponentInChildren<ParticleSystem>();
                
                if (ps != null)
                    _weaponVfxPs.Add(evt, ps);
            }
        }

        private void PlayVFXEvents(IReadOnlyList<WeaponAttackVFXEvent> events, CancellationToken ct)
        {
            if (events == null) return;

            foreach (var evt in events)
            {
                if (evt != null)
                    _endedStepVfxEvents.Remove(evt);

                PlaySequenceVFXAsync(evt, ct).Forget();
            }
        }

        private async UniTaskVoid PlaySequenceVFXAsync(WeaponAttackVFXEvent evt, CancellationToken ct)
        {
            if (evt == null || !_weaponVfxInstances.TryGetValue(evt, out var instance) || instance == null)
                return;

            try
            {
                if (evt.delay > 0f)
                    await UniTask.Delay(TimeSpan.FromSeconds(evt.delay), cancellationToken: ct);

                if (evt.disableOnStepEnd && _endedStepVfxEvents.Contains(evt))
                    return;

                instance.transform.localPosition = evt.offset;
                instance.transform.localRotation = Quaternion.Euler(evt.localRotation);
                instance.transform.localScale = evt.localScale;
                DisableWeaponVFXInstance(instance);
                evt.PrepareParticlePlayback(instance);
                instance.SetActive(true);
                var version = _playVersions.TryGetValue(evt, out var v) ? v + 1 : 1;
                _playVersions[evt] = version;

                if (evt.autoDisableAfter > 0f)
                {
                    await UniTask.Delay(TimeSpan.FromSeconds(evt.autoDisableAfter), cancellationToken: ct);
                    // Instance dung chung: lan bat sau (ban lien tiep) khong bi lan truoc tat.
                    if (_playVersions.TryGetValue(evt, out var current) && current == version)
                        DisableWeaponVFXInstance(instance);
                }
            }
            catch (OperationCanceledException)
            {
                if (evt.disableOnStepEnd || evt.autoDisableAfter > 0f)
                    DisableWeaponVFXInstance(instance);
            }
        }

        public void SetActiveVfxPaused(bool paused)
        {
            foreach (var pair in _weaponVfxPs)
                SetPsVfxPaused(pair.Value, paused);
        }

        private static void SetPsVfxPaused(ParticleSystem ps, bool paused)
        {
            if (ps == null || !ps.gameObject.activeSelf) return;

            if (paused)
            {
                if (ps.IsAlive(true))
                    ps.Pause(true);
            }
            else if (ps.isPaused)
                ps.Play(true);
        }
        
        private void DisableStepEndVFXEvents(IReadOnlyList<WeaponAttackVFXEvent> events)
        {
            if (events == null) return;

            foreach (var evt in events)
                DisableStepEndVFXEvent(evt);
        }

        private void DisableStepEndVFXEvent(WeaponAttackVFXEvent evt)
        {
            if (evt == null || !evt.disableOnStepEnd) return;
            _endedStepVfxEvents.Add(evt);

            if (_weaponVfxInstances.TryGetValue(evt, out var instance) && instance != null)
                DisableWeaponVFXInstance(instance);
        }

        private static void DisableWeaponVFXInstance(GameObject instance)
        {
            if (instance == null) return;
            instance.SetActive(false);
        }

        public void DestroySequenceVFX()
        {
            foreach (var pair in _weaponVfxInstances)
            {
                if (pair.Value != null)
                    UnityEngine.Object.Destroy(pair.Value);
            }

            _weaponVfxInstances.Clear();
            _weaponVfxPs.Clear();
            _endedStepVfxEvents.Clear();
            _playVersions.Clear();
        }
    }
}
