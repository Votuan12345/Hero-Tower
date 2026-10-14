using System.Collections.Generic;
using System.Linq;
using DG.Tweening;
using EPOOutline;
using HeroTower.Core;
using HeroTower.Events;
using HeroTower.Map;
using Sirenix.OdinInspector;
using Spine.Unity;
using TMPro;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;

namespace HeroTower.Entities
{
    public abstract class BaseEntity : MonoBehaviour, IMapEntity
    {
        [SerializeField] protected Transform model;
        [FormerlySerializedAs("_powerDisplay")] 
        [SerializeField] protected PowerDisplay powerDisplay;
        [SerializeField] protected List<Renderer> renderers = new();
        [SerializeField] protected List<Renderer> effectFloorRenderers = new();
        [SerializeField] protected List<GameObject> disableObjectsWhenDead = new();
        
        [Header("Ground Ring")]
        [SerializeField] protected GameObject groundRing;
        [SerializeField, Min(0f)] protected float groundRingHideDuration = 0.15f;
        
        [Header("Renderer Sorting")]
        [SerializeField] protected float rendererPositionSplitDistance = 0.2f;
        [SerializeField] protected int rendererSortingMaxBackOffset = 2;
        
        [Header("HighLight")]
        [SerializeField] protected List<Outlinable> outlinables = new();
        [SerializeField] protected List<GameObject> highlightObjects = new();
        [SerializeField] protected Color defaultOutlineColor = new Color(255, 235, 4, 255);
        [SerializeField, Range(0f, 1f)] protected float reachableOutlineAlpha = 0.5f;

        [Header("Knockback")]
        [SerializeField] protected float knockbackDistance = 0.15f;
        [SerializeField] protected float knockbackDuration = 0.15f;

        protected Tween _knockbackTween;
        protected Vector3 _initialModelLocalPosition;
        protected bool _isCachedModelLocalPostion;
        protected bool _reachableOutlineActive;
        protected bool _hoverOutlineActive;
        protected Color _hoverOutlineColor;

        // ─── IMapEntity ──────────────────────────────────────────────────────────
        public abstract EntityType EntityType { get; }
        public abstract int Power { get; }
        public float StopOffset { get; protected set; }
        
        public string AudioProfileId => _data != null && !string.IsNullOrWhiteSpace(_data.audioProfileId)
            ? _data.audioProfileId
            : "default_enemy";

        public string EntityId => _data != null ? _data.entityId : string.Empty;
        public Sprite Icon => _data != null ? _data.icon : null;
        public MapNode OccupiedNode { get; set; }
        public virtual bool IsBlocked => _data != null && _data.isBlocked;
        public float DivineSwordOffsetY => _data != null ? _data.divineSwordOffsetY : 9f;
        public int CurrentSortingOrder { get; protected set; }
        
        public event System.Action Removed;
        public event System.Action<bool> VisibilityChanged;

        public virtual bool IsDecorTarget => true;
        public virtual Vector3 GetAttackTargetPosition() => transform.position + Vector3.up * ((GetDisplayHeight() / 2f) - 0.25f);
        public float InteractionRadius => _data != null ? _data.interactionRadius : 0f;
        public float InteractionCenterOffsetY => _data != null ? _data.interactionCenterOffsetY : 0f;
        public float SortingOverlapRangeY => _data != null ? _data.sortingOverlapRangeY : 0.5f;
        protected virtual bool UseRedPowerDisplayBg => EntityType is EntityType.Boss or EntityType.Enemy or EntityType.RangeEnemy;
        public virtual bool DisablesNodeSelection => false;
        public virtual bool AlwaysBelowPlayer => false;
        public virtual float SortingCrossoverRadius => 0f;
        // ─── State ───────────────────────────────────────────────────────────────
        protected EntityDataSO _data;
        protected bool _despawnRequested;
        protected readonly List<RendererSortingGroup> _rendererSortingGroups = new();
        protected Tween _groundRingTween;
        protected Vector3 _groundRingInitialScale = Vector3.one;
        protected bool _groundRingInitialScaleCached;
        protected bool _isSetPowerDisplay;
        
        public virtual bool IsActive { get; private set; }
        public virtual bool IsHardBlocking => false;

        // ─── Init ────────────────────────────────────────────────────────────────

        public virtual void Initialize(EntityDataSO data, float stopOffsetOverride = -1f)
        {
            _data = data;
            IsActive = true;
            _despawnRequested = false;
            _isSetPowerDisplay = true;
            KillTween();

            if (model != null)
            {
                if(!_isCachedModelLocalPostion)
                {
                    _initialModelLocalPosition = model.localPosition;
                    _isCachedModelLocalPostion = true;
                }
                else
                {
                    model.localPosition = _initialModelLocalPosition;
                }
            }
            
            Removed = null;
            StopOffset = stopOffsetOverride > 0 ? stopOffsetOverride : data.stopOffset;
            
            HideGroundRingImmediate();
            ResetOutlineState();
            DisableObjectsWhenDead(false);
            UpdateCurrentPowerText();
            RefreshPowerTextVisual();
        }

        public virtual void SetFacing(bool faceRight)
        {
            if (model == null) return;

            Vector3 s = model.localScale;
            s.x = faceRight ? -Mathf.Abs(s.x) : Mathf.Abs(s.x);
            model.localScale = s;
        }

        // ─── Removal ─────────────────────────────────────────────────────────────

        /// <summary>
        /// Called when entity is removed from map (defeated/picked up).
        /// Subclass override to play animation and VFX before returning to the pool.
        /// Base implementation unregistered from node immediately.
        /// </summary>
        public virtual void OnRemoved()
        {
            if (!IsActive) return;
            IsActive = false;
            HideGroundRingImmediate();
            MapController.Current?.UnregisterEntity(this);
            
            Removed?.Invoke();
            Removed = null;
        }

        public void RequestDespawn()
        {
            if (_despawnRequested) return;
            _despawnRequested = true;

            EventBus<EntityDespawnRequestedEvent>.Raise(new EntityDespawnRequestedEvent
            {
                Entity = this
            });
        }

        protected virtual void OnDisable()
        {
            // Safety: Unregister if suddenly disabled (e.g., ObjectPool recycle)
            if (IsActive && OccupiedNode != null)
                MapController.Current?.UnregisterEntity(this);

            HideGroundRingImmediate();
            ResetOutlineState();

            KillTween();

            if (_isCachedModelLocalPostion)
            {
                model.localPosition = _initialModelLocalPosition;
            }
        }

        public void ShowGroundRing()
        {
            if (groundRing == null)
                return;

            CacheGroundRingInitialScale();
            _groundRingTween?.Kill();
            _groundRingTween = null;

            groundRing.transform.localScale = _groundRingInitialScale;
            groundRing.SetActive(true);
        }

        public void HideGroundRingAnimated()
        {
            if (groundRing == null)
                return;

            CacheGroundRingInitialScale();
            _groundRingTween?.Kill();
            _groundRingTween = null;

            if (!groundRing.activeSelf || groundRingHideDuration <= 0f)
            {
                HideGroundRingImmediate();
                return;
            }

            _groundRingTween = groundRing.transform
                .DOScale(Vector3.zero, groundRingHideDuration)
                .SetEase(Ease.InBack)
                .OnComplete(() =>
                {
                    groundRing.SetActive(false);
                    groundRing.transform.localScale = _groundRingInitialScale;
                    _groundRingTween = null;
                });
        }

        public void HideGroundRingImmediate()
        {
            if (groundRing == null)
                return;

            CacheGroundRingInitialScale();
            _groundRingTween?.Kill();
            _groundRingTween = null;

            groundRing.transform.localScale = _groundRingInitialScale;
            if(groundRing.activeSelf) groundRing.SetActive(false);
        }

        private void CacheGroundRingInitialScale()
        {
            if (_groundRingInitialScaleCached || groundRing == null)
                return;

            _groundRingInitialScale = groundRing.transform.localScale;
            _groundRingInitialScaleCached = true;
        }

        public virtual void SetOrderSorting(int order)
        {
            CurrentSortingOrder = order;
            var minRendererOrder = ApplyRendererSorting(order);

            SetFloorOrderSorting(minRendererOrder);
        }

        public virtual void SetLayerPreview()
        {
            foreach (var ren in renderers)
                if (ren != null)
                    ren.sortingLayerName = GameConst.PlayerSortingLayer;
        }

        public virtual void SetFloorOrderSorting(int minRendererOrder, int orderInt = 1)
        {
            foreach (var effectRenderer in effectFloorRenderers)
            {
                if(effectRenderer == null) continue;

                effectRenderer.sortingLayerName = GameConst.EntitySortingLayer;
                effectRenderer.sortingOrder = minRendererOrder - orderInt;
            }
        }

        protected virtual int ApplyRendererSorting(int order)
        {
            _rendererSortingGroups.Clear();

            foreach (var ren in renderers)
            {
                if (ren == null) continue;

                ren.sortingLayerName = GameConst.EntitySortingLayer;
                AddRendererSortingGroup(ren);
            }

            if (_rendererSortingGroups.Count <= 1)
            {
                ApplySingleRendererOrder(order);
                return order;
            }

            _rendererSortingGroups.Sort((a, b) => a.IsoKey.CompareTo(b.IsoKey));

            var maxBackOffset = Mathf.Max(0, rendererSortingMaxBackOffset);
            var minOrder = order;

            for (int i = 0; i < _rendererSortingGroups.Count; i++)
            {
                var distanceFromFront = _rendererSortingGroups.Count - 1 - i;
                var offset = -Mathf.Min(distanceFromFront, maxBackOffset);
                var rendererOrder = order + offset;
                minOrder = Mathf.Min(minOrder, rendererOrder);

                var group = _rendererSortingGroups[i];
                foreach (var ren in group.Renderers)
                    if (ren != null)
                        ren.sortingOrder = rendererOrder;
            }

            return minOrder;
        }

        public int GetOrderInLayer()
        {
            if (renderers == null || renderers.Count == 0) return 0;
            else return renderers[0].sortingOrder;
        }
        
        public void PlayTapShake(float invalidShakeDuration, float invalidShakeStrength, int invalidShakeVibrato)
        {
            if (model == null)
                return;

            var t = model.transform;

            t.DOKill();
            t.localPosition = _initialModelLocalPosition;

            t.DOShakePosition(
                    invalidShakeDuration,
                    invalidShakeStrength,
                    invalidShakeVibrato)
                .SetEase(Ease.Linear)
                .OnComplete(() =>
                {
                    if (t != null)
                        t.localPosition = _initialModelLocalPosition;
                });
        }

        protected virtual void ApplySingleRendererOrder(int order)
        {
            foreach (var ren in renderers)
                if (ren != null)
                    ren.sortingOrder = order;
        }

        protected virtual void AddRendererSortingGroup(Renderer renderer)
        {
            var position = renderer.transform.position;
            var splitDistance = Mathf.Max(0f, rendererPositionSplitDistance);
            var splitDistanceSqr = splitDistance * splitDistance;

            foreach (var group in _rendererSortingGroups)
            {
                if (((Vector2)position - group.Position).sqrMagnitude > splitDistanceSqr)
                    continue;

                group.Renderers.Add(renderer);
                return;
            }

            _rendererSortingGroups.Add(new RendererSortingGroup(position, GetRendererIsoKey(position), renderer));
        }

        protected static float GetRendererIsoKey(Vector3 worldPosition)
        {
            const float xTieBreakWeight = 0.1f;
            return -worldPosition.y + worldPosition.x * xTieBreakWeight;
        }

        protected sealed class RendererSortingGroup
        {
            public readonly Vector2 Position;
            public readonly float IsoKey;
            public readonly List<Renderer> Renderers = new List<Renderer>();

            public RendererSortingGroup(Vector3 worldPosition, float isoKey, Renderer renderer)
            {
                Position = worldPosition;
                IsoKey = isoKey;
                Renderers.Add(renderer);
            }
        }

        protected virtual void UpdateCurrentPowerText()
        {
            if (powerDisplay == null) return;

            if (Power <= 0) powerDisplay.Show(string.Empty);
            else powerDisplay.Show(Power.ToString());
        }

#if UNITY_EDITOR
        /// <summary>
        /// Editor preview: gán data/override giống lúc spawn rồi chạy đúng pipeline hiển thị power của runtime.
        /// Không register node, không tween/VFX.
        /// </summary>
        public virtual void ApplyEditorPowerPreview(EntityDataSO data, HeroTower.Level.EntityEntry entry)
        {
            _data = data;
            _isSetPowerDisplay = true;
            UpdateCurrentPowerText();
            RefreshPowerTextVisual();
        }
#endif

        public virtual void SetPowerTextVisible(bool visible)
        {
            if (!_isSetPowerDisplay) return;
            if (powerDisplay == null) return;
            
            powerDisplay.gameObject.SetActive(visible);
        }

        public virtual float GetDisplayHeight() => _data != null ? Mathf.Max(0.1f, _data.powerTextOffsetY) : 1f;

        public virtual void RefreshPowerTextVisual()
        {
            if (powerDisplay == null) return;
            SetLocalPositionPower();
            SetBgPowerDisplay();
        }

        public virtual void SetLocalPositionPower()
        {
            if (powerDisplay == null) return;
            var p = powerDisplay.transform.localPosition;
            p.y = GetDisplayHeight();
            powerDisplay.SetLocalPosition(p);
        }

        public virtual void SetBgPowerDisplay()
        {
            if (powerDisplay == null) return;

            if (UseRedPowerDisplayBg)
                powerDisplay.SetSpriteRed();
            else
                powerDisplay.SetSpriteBlue();
        }

        #region Outline
        public virtual void SetReachableOutline(bool enabled)
        {
            if (_reachableOutlineActive == enabled) return;
            _reachableOutlineActive = enabled;
            RefreshOutlineVisual();
        }

        public virtual void SetOutline(bool enabled) => SetOutline(enabled, defaultOutlineColor);

        public virtual void SetOutline(bool enabled, Color color)
        {
            _hoverOutlineActive = enabled;
            _hoverOutlineColor = color;
            RefreshOutlineVisual();
        }

        protected virtual void ResetOutlineState()
        {
            _reachableOutlineActive = false;
            _hoverOutlineActive = false;
            ApplyOutlineVisual(false, defaultOutlineColor);
        }

        protected virtual void RefreshOutlineVisual()
        {
            if (_hoverOutlineActive)
                ApplyOutlineVisual(true, _hoverOutlineColor);
            else if (_reachableOutlineActive)
                ApplyOutlineVisual(true, GetReachableOutlineColor());
            else
                ApplyOutlineVisual(false, defaultOutlineColor);
        }

        protected virtual Color GetReachableOutlineColor()
        {
            var color = defaultOutlineColor;
            color.a *= reachableOutlineAlpha;
            return color;
        }

        protected virtual void ApplyOutlineVisual(bool enabled, Color color)
        {
            if (outlinables != null && outlinables.Count > 0)
            {
                foreach (var outline in outlinables)
                {
                    if (outline == null) continue;
                    if (enabled && outline.OutlineParameters.Color != color)
                        outline.OutlineParameters.Color = color;
                    if (outline.enabled != enabled)
                        outline.enabled = enabled;
                }
            }

            if (highlightObjects != null && highlightObjects.Count > 0)
            {
                foreach (var obj in highlightObjects)
                {
                    if (obj != null && obj.activeSelf != enabled)
                        obj.SetActive(enabled);
                }
            }
        }
        #endregion

        protected static Color GetSkeletonColor(SkeletonAnimation target)
        {
            var skeleton = target.Skeleton;
            return new Color(skeleton.R, skeleton.G, skeleton.B, skeleton.A);
        }

        protected static void SetSkeletonColor(SkeletonAnimation target, Color color)
        {
            var skeleton = target.Skeleton;
            skeleton.R = color.r;
            skeleton.G = color.g;
            skeleton.B = color.b;
            skeleton.A = color.a;
        }

        protected virtual void DisableObjectsWhenDead(bool disable)
        {
            foreach (var o in disableObjectsWhenDead)
            {
                if(o == null) continue;
                if(o.activeSelf == !disable) continue;
                
                o.SetActive(!disable);
            }
        }

        protected virtual void NotifyVisibilityChanged(bool visible)
        {
            VisibilityChanged?.Invoke(visible);
        }
        
        public virtual void PlayKnockback(Vector3 awayFromWorldPosition)
            => PlayKnockback(awayFromWorldPosition, knockbackDistance, knockbackDuration);

        public virtual void PlayKnockback(Vector3 awayFromWorldPosition, float distanceOverride, float durationOverride)
        {
            var distance = distanceOverride > 0f ? distanceOverride : knockbackDistance;
            var duration = durationOverride > 0f ? durationOverride : knockbackDuration;

            if (model == null || distance <= 0f) return;

            var direction = transform.position - awayFromWorldPosition;
            direction.z = 0f;
            if (direction.sqrMagnitude < 0.0001f) direction = Vector3.right;
            direction.Normalize();

            var punch = direction * distance;

            _knockbackTween?.Kill();
            model.localPosition = _initialModelLocalPosition;
            _knockbackTween =
                model.DOPunchPosition(punch, duration, vibrato: 1, elasticity: 0.3f)
                    .OnComplete(() =>
                    {
                        if (model != null)
                            model.localPosition = _initialModelLocalPosition;
                        _knockbackTween = null;
                    });
        }
        
        protected virtual void KillTween()
        {
            if (_knockbackTween != null)
            {
                _knockbackTween.Kill();
                _knockbackTween = null;
            }

            if (_groundRingTween != null)
            {
                _groundRingTween.Kill();
                _groundRingTween = null;
            }

            model?.DOKill();
        }
        
        [Button("Find PowerDisplay")]
        protected virtual void FindPowerDisplay()
        {
            powerDisplay = GetComponentInChildren<PowerDisplay>(true);
            powerDisplay.gameObject.SetActive(false);
        }

        [Button("Find Mesh Renderers")]
        protected virtual void FindMeshRenderers()
        {
            if (model == null)
            {
                Debug.LogError("Model is null");
                return;
            }

            renderers.Clear();
            var ren = model.GetComponent<Renderer>();
            if (ren != null) renderers.Add(ren);
            else
            {
                for (int i = model.childCount - 1; i >= 0; i--)
                {
                    var meshrender = model.transform.GetChild(i).gameObject.GetComponent<MeshRenderer>();
                    if (meshrender == null) continue;
                    renderers.Add(meshrender);
                }
            }
        }

        [Button("Find OutLines")]
        protected void FindOutlines()
        {
            if (model == null) return;

            outlinables.Clear();
            outlinables.AddRange(model.GetComponentsInChildren<Outlinable>(true));
            
            if(outlinables.Count > 0) defaultOutlineColor = outlinables[0].OutlineParameters.Color;
        }

        [Button("Find And Set Shadow")]
        protected virtual void FindAndSetShadow()
        {
            var shadow = FindShadow();

            if (shadow != null)
            {
                var render =  shadow.GetComponent<SpriteRenderer>();

                if (render != null)
                {
                    render.sortingLayerName = GameConst.ShadowSortingLayer;
                    Debug.Log(gameObject.name + ": ShadowSortingLayer: " + render.sortingLayerName);
                }
            }
        }

        protected virtual Transform FindShadow()
        {
            var shadow = model.Find("Shadow");
            if (shadow == null)
            {
                for (int i = model.childCount - 1; i >= 0; i--)
                {
                    shadow = model.GetChild(0).Find("Shadow");
                    if(shadow != null) break;
                }
            }

            return shadow;
        }
    }
}
