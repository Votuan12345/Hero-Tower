#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Cysharp.Threading.Tasks;
using DG.Tweening;
using Game.Core;
using HeroTower.Entities;
using Sirenix.OdinInspector;
using Spine.Unity;
using UnityEngine;

namespace HeroTower.ToolEditor
{
    // Scene test: Play rồi chọn quái + tốc độ để xem nhịp chém / VFX / hit so với hình nhân hero.
    public class EnemyAttackPreviewer : MonoBehaviour
    {
        [SerializeField] private List<EnemyDataSO> enemies = new();
        [SerializeField] private SkeletonDataAsset heroSkeleton;
        [SerializeField] private string heroSkin = "clothes/original";
        [SerializeField] private GameObject audioManagerPrefab;
        [SerializeField, Min(0f)] private float loopGap = 0.8f;
        [SerializeField, Min(0f)] private float heroKnockback = 0.3f;

        [ValueDropdown(nameof(EnemyOptions)), OnValueChanged(nameof(OnSelectionChanged))]
        [SerializeField] private EnemyDataSO selected;

        [Range(0.05f, 2f), OnValueChanged(nameof(ApplySpeed))]
        [SerializeField] private float speed = 0.5f;

        private static readonly float[] SpeedPresets = { 0.1f, 0.25f, 0.5f, 1f };

        private EnemyEntity _enemy;
        private SkeletonAnimation _hero;
        private CancellationTokenSource _cts;
        private float _attackStart = -1f;
        private bool _looping;
        private readonly List<string> _hitLog = new();
        private GUIStyle _style;

        private IEnumerable<ValueDropdownItem<EnemyDataSO>> EnemyOptions() =>
            enemies.Where(e => e != null).Select(e => new ValueDropdownItem<EnemyDataSO>(e.name, e));

        private void Start()
        {
            EnsureAudioManager();
            ApplySpeed();
            if (selected == null && enemies.Count > 0) selected = enemies[0];
            Respawn();
        }

        private void OnDisable()
        {
            Stop();
            Time.timeScale = 1f;
        }

        private void EnsureAudioManager()
        {
            if (audioManagerPrefab == null || FindObjectOfType<AudioManager>() != null) return;

            // AudioManager.Start cần DataManager → tạo dưới parent tắt, tắt component rồi mới bật để chỉ chạy Awake.
            var holder = new GameObject("AudioHolder");
            holder.SetActive(false);
            var audio = Instantiate(audioManagerPrefab, holder.transform);
            var manager = audio.GetComponent<AudioManager>();
            if (manager != null) manager.enabled = false;
            audio.transform.SetParent(null);
            Destroy(holder);
        }

        private void ApplySpeed()
        {
            if (Application.isPlaying) Time.timeScale = speed;
        }

        private void OnSelectionChanged()
        {
            if (Application.isPlaying) Respawn();
        }

        [Button(ButtonSizes.Large), HorizontalGroup("Play")]
        private void PlayOnce()
        {
            if (!Application.isPlaying || _enemy == null) return;
            _looping = false;
            RunAsync(false).Forget();
        }

        [Button(ButtonSizes.Large), HorizontalGroup("Play")]
        private void PlayLoop()
        {
            if (!Application.isPlaying || _enemy == null) return;
            _looping = true;
            RunAsync(true).Forget();
        }

        [Button(ButtonSizes.Large), HorizontalGroup("Play")]
        private void Stop()
        {
            _looping = false;
            _cts?.Cancel();
            _cts?.Dispose();
            _cts = null;
        }

        [Button, HorizontalGroup("Nav")]
        private void Prev() => Select(-1);

        [Button, HorizontalGroup("Nav")]
        private void Next() => Select(1);

        private void Select(int step)
        {
            var list = enemies.Where(e => e != null).ToList();
            if (list.Count == 0) return;
            var index = Mathf.Max(0, list.IndexOf(selected));
            selected = list[(index + step + list.Count) % list.Count];
            if (Application.isPlaying) Respawn();
        }

        [Button("Find All Enemy Data")]
        private void FindAllEnemyData()
        {
            enemies = UnityEditor.AssetDatabase.FindAssets("t:EnemyDataSO", new[] { "Assets/_Game/Data/Configs" })
                .Select(UnityEditor.AssetDatabase.GUIDToAssetPath)
                .OrderBy(p => p)
                .Select(UnityEditor.AssetDatabase.LoadAssetAtPath<EnemyDataSO>)
                .Where(e => e != null)
                .ToList();
            UnityEditor.EditorUtility.SetDirty(this);
        }

        private void Respawn()
        {
            Stop();
            _hitLog.Clear();
            _attackStart = -1f;

            if (_enemy != null) Destroy(_enemy.gameObject);
            _enemy = null;
            if (selected == null) return;

            var prefab = selected.GetEditorPrefab();
            if (prefab == null)
            {
                Debug.LogWarning($"[EnemyAttackPreviewer] {selected.name} không có editorPrefab/prefab.");
                return;
            }

            var go = Instantiate(prefab, transform);
            _enemy = go.GetComponent<EnemyEntity>();
            if (_enemy == null)
            {
                Destroy(go);
                return;
            }

            _enemy.Initialize(selected, null);

            var gap = Mathf.Max(0.5f, _enemy.StopOffset);
            go.transform.position = transform.position + Vector3.right * (gap * 0.5f);
            EnsureHero();
            _hero.transform.position = transform.position + Vector3.left * (gap * 0.5f);
            _enemy.FaceTarget(_hero.transform.position);

            if (_enemy is RangeEnemyEntity range)
                range.EnsureAwakeAsync().Forget();
        }

        private void EnsureHero()
        {
            if (_hero != null || heroSkeleton == null) return;

            _hero = SkeletonAnimation.NewSkeletonAnimationGameObject(heroSkeleton);
            _hero.name = "HeroDummy";
            _hero.transform.SetParent(transform);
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

        private async UniTaskVoid RunAsync(bool loop)
        {
            Stop();
            _looping = loop;
            _cts = new CancellationTokenSource();
            var ct = _cts.Token;

            try
            {
                do
                {
                    await PlayAttackAsync(ct);
                    if (_looping) await UniTask.Delay(TimeSpan.FromSeconds(loopGap), cancellationToken: ct);
                } while (_looping && !ct.IsCancellationRequested);
            }
            catch (OperationCanceledException)
            {
            }
        }

        private async UniTask PlayAttackAsync(CancellationToken ct)
        {
            _hitLog.Clear();
            _enemy.PlayIdle();
            _attackStart = Time.time;

            if (_enemy.IsRangedAttacker)
            {
                if (_enemy is RangeEnemyEntity range) await range.EnsureAwakeAsync();
                _attackStart = Time.time;
                await _enemy.PlayRangedAttackAsync(_hero.transform.position, HeroCenter(),
                    (_, hitCt) =>
                    {
                        OnHeroHit(hitCt);
                        return UniTask.CompletedTask;
                    }, ct);
                return;
            }

            await UniTask.WhenAll(_enemy.PlayAttackAsync(ct), PlayHitMarksAsync(ct));
        }

        // Game bắn vào PlayerController.GetCenterPosition (giữa người) → hình nhân lấy tâm bounds của mesh.
        private Vector3 HeroCenter()
        {
            var meshRenderer = _hero.GetComponent<MeshRenderer>();
            return meshRenderer != null ? meshRenderer.bounds.center : _hero.transform.position + Vector3.up;
        }

        private async UniTask PlayHitMarksAsync(CancellationToken ct)
        {
            var hits = _enemy.GetAttackHitEvents()
                .Where(h => h == null || h.playTargetHurt)
                .OrderBy(h => h?.delay ?? AttackHitEvent.DefaultDelay);

            foreach (var hit in hits)
            {
                var wait = (hit?.delay ?? AttackHitEvent.DefaultDelay) - (Time.time - _attackStart);
                if (wait > 0f) await UniTask.Delay(TimeSpan.FromSeconds(wait), cancellationToken: ct);
                if (hit?.hitVfxPrefab != null && _hero != null) _enemy.PlayWeaponHitVfx(hit.hitVfxPrefab, HeroCenter());
                OnHeroHit(ct);
            }
        }

        private void OnHeroHit(CancellationToken ct)
        {
            _hitLog.Add($"HIT t={Time.time - _attackStart:F2}s");
            if (_hero == null) return;

            _hero.transform.DOKill(true);
            _hero.transform.DOPunchPosition(Vector3.left * heroKnockback, 0.25f, 1, 0.3f);
            SpineAnimationUtility.PlayOneShotAsync(_hero, "hurt", ct, "idle").Forget();
        }

        private void OnGUI()
        {
            _style ??= new GUIStyle(GUI.skin.label) { fontSize = 20, normal = { textColor = Color.white } };
            var buttonStyle = new GUIStyle(GUI.skin.button) { fontSize = 20 };

            GUILayout.BeginArea(new Rect(10, 10, 720, 600));
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("◀", buttonStyle, GUILayout.Width(60), GUILayout.Height(44))) Prev();
            GUILayout.Label(selected != null ? selected.name : "-", _style, GUILayout.Width(360));
            if (GUILayout.Button("▶", buttonStyle, GUILayout.Width(60), GUILayout.Height(44))) Next();
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Play", buttonStyle, GUILayout.Width(110), GUILayout.Height(44))) PlayOnce();
            if (GUILayout.Button("Loop", buttonStyle, GUILayout.Width(110), GUILayout.Height(44))) PlayLoop();
            if (GUILayout.Button("Stop", buttonStyle, GUILayout.Width(110), GUILayout.Height(44))) Stop();
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            foreach (var preset in SpeedPresets)
            {
                var label = Mathf.Approximately(speed, preset) ? $"[{preset}x]" : $"{preset}x";
                if (GUILayout.Button(label, buttonStyle, GUILayout.Width(100), GUILayout.Height(44)))
                {
                    speed = preset;
                    ApplySpeed();
                }
            }
            GUILayout.EndHorizontal();

            if (selected != null)
            {
                var hitDelays = string.Join(", ", selected.attackHitEvents.Select(h => h.delay.ToString("F2")));
                var vfxDelays = string.Join(", ", selected.attackVFXs.Select(v => v.delay.ToString("F2")));
                GUILayout.Label($"Config  hit: [{hitDelays}]   vfx: [{vfxDelays}]", _style);
            }

            var elapsed = _attackStart >= 0f ? Time.time - _attackStart : 0f;
            GUILayout.Label($"t = {elapsed:F2}s   speed {speed}x", _style);
            foreach (var line in _hitLog) GUILayout.Label(line, _style);
            GUILayout.EndArea();
        }
    }
}
#endif
