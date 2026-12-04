using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using Coffee.UIExtensions;
using Game.Core;
using HeroTower.Core;
using HeroTower.Events;
using HeroTower.Pet;
using Spine.Unity;
using UnityEngine;
using UnityEngine.UI;

namespace HeroTower.UI
{
    // Pet đang trang bị đứng sau hero ở Home: chạy idle, cứ winInterval giây chạy 1 lần anim win.
    public class HomePetView : MonoBehaviour
    {
        [SerializeField] private PetDatabaseSO database;
        [SerializeField] private SkeletonGraphic hero;
        [Tooltip("Slot đặt sẵn (SkeletonGraphic + Button, tắt sẵn), đổi data skeleton theo pet.")]
        [SerializeField] private SkeletonGraphic mainSlot;
        [SerializeField] private SkeletonGraphic winSlot;
        [Tooltip("Hero ở Home đang nhìn sang phải (như thấy trên màn hình) → pet đứng bên trái.")]
        [SerializeField] private bool heroFacingRight = true;
        [Tooltip("Giống PetController.artFacesRight (art pet gốc đang quay trái).")]
        [SerializeField] private bool petArtFacesRight;
        [Tooltip("Hệ số đổi world → Home: tăng nếu pet trông nhỏ / đứng gần hero hơn trong game.")]
        [SerializeField, Min(0.01f)] private float worldToHome = 1f;
        [Tooltip("Dịch thêm vị trí pet (đơn vị UI), cộng sau followOffset.")]
        [SerializeField] private Vector2 extraOffset;
        [SerializeField, Min(1f)] private float winInterval = 30f;

        private PetDataSO _data;
        private SkeletonGraphic _main;
        private SkeletonGraphic _win;
        private UIParticle _auraBack;
        private UIParticle _auraFront;
        private CancellationTokenSource _cts;
        private bool _warnedMissingSlot;

        private void Awake()
        {
            foreach (var slot in new[] { mainSlot, winSlot })
            {
                if (slot == null) continue;
                slot.gameObject.SetActive(false);
                if (slot.TryGetComponent<Button>(out var button)) button.onClick.AddListener(OnClickPet);
            }
        }

        private void OnEnable()
        {
            EventBus<PetCollectionChangedEvent>.Subscribe(HandleCollectionChanged);
            Show(DataManager.Instance != null ? DataManager.Instance.PetCollection.EquippedPetId : null);
        }

        private void OnDisable()
        {
            EventBus<PetCollectionChangedEvent>.Unsubscribe(HandleCollectionChanged);
            StopLoop();
        }

        private void OnDestroy() => Clear();

        private void HandleCollectionChanged(PetCollectionChangedEvent evt) => Show(evt.EquippedPetId);

        private void Show(string petId)
        {
            var data = database != null && !string.IsNullOrEmpty(petId) ? database.Find(petId) : null;
            if (data != _data)
            {
                Clear();
                _data = data;
                if (data != null)
                    Build(data);
            }

            StopLoop();
            if (_main == null) return;

            ShowMain();
            _cts = new CancellationTokenSource();
            LoopWinAsync(_cts.Token).Forget();
        }

        private void Build(PetDataSO data)
        {
            if (hero == null)
            {
                Debug.LogWarning("[HomePetView] Chưa gán hero.");
                return;
            }

            _main = Bind(mainSlot, data.visualPrefab, data);
            _win = Bind(winSlot, data.winVisualPrefab, data);
            if (_win != null)
                _win.gameObject.SetActive(false);
            if (_main == null) return;

            // sortingOrder trên prefab aura: âm = sau lưng pet, còn lại = trước pet (như trong game).
            _auraBack = CreateAura(data, back: true);
            _auraFront = CreateAura(data, back: false);
        }

        // 1 đơn vị world trong game = bao nhiêu đơn vị UI ở Home (cùng quy đổi với followOffset).
        private float WorldToUi()
        {
            float pixelsPerUnit = hero.canvas != null ? hero.canvas.referencePixelsPerUnit : 100f;
            return pixelsPerUnit * Mathf.Abs(hero.rectTransform.localScale.x) * worldToHome;
        }

        private float Facing => _main.Skeleton.ScaleX;

        private UIParticle CreateAura(PetDataSO data, bool back)
        {
            if (data.auraVfx == null) return null;

            var instance = Instantiate(data.auraVfx);
            var keep = new List<ParticleSystem>();
            foreach (var ps in instance.GetComponentsInChildren<ParticleSystem>(true))
            {
                var r = ps.GetComponent<ParticleSystemRenderer>();
                bool isBack = r != null && r.sortingOrder < 0;
                if (isBack == back)
                {
                    keep.Add(ps);
                    continue;
                }

                var emission = ps.emission;
                emission.enabled = false;
                ps.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
                if (r != null) r.enabled = false;
            }

            if (keep.Count == 0)
            {
                Destroy(instance);
                return null;
            }

            var go = new GameObject(back ? "HomePet_AuraBack" : "HomePet_AuraFront", typeof(RectTransform));
            go.transform.SetParent(hero.transform.parent, false);
            var particle = go.AddComponent<UIParticle>();
            particle.raycastTarget = false;
            particle.scale = WorldToUi() * data.visualScale;

            var rect = particle.rectTransform;
            var petRect = _main.rectTransform;
            rect.anchorMin = petRect.anchorMin;
            rect.anchorMax = petRect.anchorMax;
            var offset = data.auraOffset * data.visualScale;
            offset.x *= Facing;
            rect.localPosition = petRect.localPosition + (Vector3)(offset * WorldToUi());

            instance.transform.SetParent(go.transform, false);
            instance.transform.localPosition = Vector3.zero;
            particle.RefreshParticles(keep);
            rect.SetSiblingIndex(back ? petRect.GetSiblingIndex() : petRect.GetSiblingIndex() + 1);
            return particle;
        }

        private void SetAuraVisible(bool visible)
        {
            if (_auraBack != null) _auraBack.gameObject.SetActive(visible);
            if (_auraFront != null) _auraFront.gameObject.SetActive(visible);
        }

        private SkeletonGraphic Bind(SkeletonGraphic graphic, GameObject prefab, PetDataSO data)
        {
            var source = prefab != null ? prefab.GetComponentInChildren<SkeletonAnimation>(true) : null;
            if (source == null || source.skeletonDataAsset == null) return null;

            if (graphic == null)
            {
                if (!_warnedMissingSlot) Debug.LogWarning("[HomePetView] Chưa gán slot pet.");
                _warnedMissingSlot = true;
                return null;
            }

            graphic.skeletonDataAsset = source.skeletonDataAsset;
            graphic.Initialize(true);
            graphic.gameObject.SetActive(true);
            graphic.canvasRenderer.SetColor(Color.white);

            var heroRect = hero.rectTransform;
            var rect = graphic.rectTransform;
            rect.anchorMin = heroRect.anchorMin;
            rect.anchorMax = heroRect.anchorMax;
            rect.pivot = heroRect.pivot;
            // Vùng bấm = khung hình pet (đổi pivot/size theo bounds, gốc skeleton giữ nguyên chỗ).
            graphic.MatchRectTransformWithBounds();
            // Ngay sau hero trong hierarchy → vẽ đè lên hero (ưu tiên pet hiện rõ).
            rect.SetSiblingIndex(heroRect.GetSiblingIndex() + 1);

            // SkeletonGraphic: 1 đơn vị world = referencePixelsPerUnit đơn vị UI (ở scale 1).
            float unit = Mathf.Abs(heroRect.localScale.x) * worldToHome;
            float pixelsPerUnit = hero.canvas != null ? hero.canvas.referencePixelsPerUnit : 100f;
            rect.localScale = Vector3.one * (Mathf.Abs(source.transform.lossyScale.x) * data.visualScale * unit);

            bool heroFacesRight = heroFacingRight;
            float back = heroFacesRight ? -1f : 1f;
            var offset = new Vector2(back * Mathf.Abs(data.followOffset.x), data.followOffset.y) * (pixelsPerUnit * unit) + extraOffset;
            rect.localPosition = heroRect.localPosition + (Vector3)offset;
            graphic.Skeleton.ScaleX = heroFacesRight == petArtFacesRight ? 1f : -1f;

            return graphic;
        }

        private void OnClickPet()
        {
            AudioManager.Instance?.PlaySFX(AudioManager.Instance.sfxButton);
            UIManager.Instance?.ShowShop(ShopTab.Pet);
        }

        private async UniTaskVoid LoopWinAsync(CancellationToken ct)
        {
            try
            {
                while (!ct.IsCancellationRequested)
                {
                    await UniTask.Delay(TimeSpan.FromSeconds(winInterval), cancellationToken: ct);
                    await PlayWinAsync(ct);
                }
            }
            catch (OperationCanceledException)
            {
            }
        }

        private async UniTask PlayWinAsync(CancellationToken ct)
        {
            var target = _win != null ? _win : _main;
            if (target == null) return;

            try
            {
                if (_win != null)
                {
                    _main.gameObject.SetActive(false);
                    SetAuraVisible(false);
                    _win.gameObject.SetActive(true);
                }

                await SpineAnimationUtility.PlayOneShotAsync(target, _data.anims.Get(PetAnimRole.Win), ct);
            }
            finally
            {
                if (_main != null && _data != null)
                    ShowMain();
            }
        }

        private void ShowMain()
        {
            if (_win != null)
                _win.gameObject.SetActive(false);
            _main.gameObject.SetActive(true);
            SetAuraVisible(true);
            SpineAnimationUtility.TryPlayLoop(_main, _data.anims.Get(PetAnimRole.Idle));
        }

        private void StopLoop()
        {
            _cts?.Cancel();
            _cts?.Dispose();
            _cts = null;
        }

        private void Clear()
        {
            StopLoop();
            if (_main != null) _main.gameObject.SetActive(false);
            if (_win != null) _win.gameObject.SetActive(false);
            if (_auraBack != null) Destroy(_auraBack.gameObject);
            if (_auraFront != null) Destroy(_auraFront.gameObject);
            _main = null;
            _win = null;
            _auraBack = null;
            _auraFront = null;
            _data = null;
        }
    }
}
