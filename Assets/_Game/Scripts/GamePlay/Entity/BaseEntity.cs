using System.Collections.Generic;
using DG.Tweening;
using EPOOutline;
using HeroTower.Core;
using HeroTower.Events;
using HeroTower.Map;
using Sirenix.OdinInspector;
using Spine.Unity;
using TMPro;
using UnityEngine;

namespace HeroTower.Entities
{
    public abstract class BaseEntity : MonoBehaviour, IMapEntity
    {
        [SerializeField] protected Transform model;
        [SerializeField] protected PowerDisplay _powerDisplay;
        [SerializeField] protected List<Renderer> renderers = new();
        [SerializeField] protected List<Renderer> effectFloorRenderers = new();
        [SerializeField] protected List<GameObject> disableObjectsWhenDead = new();
        
        [Header("Ground Ring")]
        [SerializeField] protected GameObject groundRing;
        [SerializeField, Min(0f)] protected float groundRingHideDuration = 0.15f;
        
        [Header("Renderer Sorting")]
        [SerializeField] protected float rendererPositionSplitDistance = 0.2f;
        [SerializeField] protected int rendererSortingMaxBackOffset = 2;
        
        [Header("Highlight")] [SerializeField] protected GameObject OutlineOb;
        [SerializeField] protected Color spineHighlightColor = new(1f, 0.85f, 0.15f, 1f);
        [SerializeField] protected List<SkeletonAnimation> spineHighlightTargets = new();

        // ─── IMapEntity ──────────────────────────────────────────────────────────
        public abstract EntityType EntityType { get; }
        public abstract int Power { get; }
        public float StopOffset => _data != null ? _data.stopOffset : 0.4f;

        public string AudioProfileId => _data != null && !string.IsNullOrWhiteSpace(_data.audioProfileId)
            ? _data.audioProfileId
            : "default_enemy";

        public string EntityId => _data != null ? _data.entityId : string.Empty;
        public Sprite Icon => _data != null ? _data.icon : null;
        public MapNode OccupiedNode { get; set; }
        public bool IsBlocked => _data != null && _data.isBlocked;
        public float DivineSwordOffsetY => _data != null ? _data.divineSwordOffsetY : 9f;
        public int CurrentSortingOrder { get; protected set; }
        protected virtual bool UseRedPowerDisplayBg => EntityType is EntityType.Boss or EntityType.Enemy;

        // ─── State ───────────────────────────────────────────────────────────────
        protected EntityDataSO _data;
        protected bool _despawnRequested;
        protected readonly Dictionary<SkeletonAnimation, Color> _spineHighlightRestoreColors = new();
        protected readonly List<RendererSortingGroup> _rendererSortingGroups = new();
        protected Tween _groundRingTween;
        protected Vector3 _groundRingInitialScale = Vector3.one;
        protected bool _groundRingInitialScaleCached;
        protected bool _isSetPowerDisplay;
        
        public virtual bool IsActive { get; private set; }

        // ─── Init ────────────────────────────────────────────────────────────────

        public virtual void Initialize(EntityDataSO data)
        {
            _data = data;
            IsActive = true;
            _despawnRequested = false;
            _isSetPowerDisplay = true;
            
            HideGroundRingImmediate();
            SetOutline(false);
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
            SetOutline(false);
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
            groundRing.SetActive(false);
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

            foreach (var effectRenderer in effectFloorRenderers)
            {
                if(effectRenderer == null) continue;

                effectRenderer.sortingLayerName = GameConst.EntitySortingLayer;
                effectRenderer.sortingOrder = minRendererOrder - 1;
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
            if (_powerDisplay == null) return;

            if (Power <= 0) _powerDisplay.Show(string.Empty);
            else _powerDisplay.Show(Power.ToString());
        }

        public virtual void SetPowerTextVisible(bool visible)
        {
            if (!_isSetPowerDisplay) return;
            if (_powerDisplay == null) return;
            
            _powerDisplay.gameObject.SetActive(visible);
        }

        public virtual float GetDisplayHeight() => _data != null ? Mathf.Max(0.1f, _data.powerTextOffsetY) : 1f;

        public virtual void RefreshPowerTextVisual()
        {
            if (_powerDisplay == null) return;
            SetLocalPositionPower();
            SetBgPowerDisplay();
        }

        public virtual void SetLocalPositionPower()
        {
            if (_powerDisplay == null) return;
            var p = _powerDisplay.transform.localPosition;
            p.y = GetDisplayHeight();
            _powerDisplay.SetLocalPosition(p);
        }

        public virtual void SetBgPowerDisplay()
        {
            if (_powerDisplay == null) return;

            if (UseRedPowerDisplayBg)
                _powerDisplay.SetSpriteRed();
            else
                _powerDisplay.SetSpriteBlue();
        }

        public virtual void SetOutline(bool enabled)
        {
            if (HasSpineHighlightTargets)
            {
                SetOutlineObject(false);
                SetSpineHighlight(enabled);
                return;
            }

            SetOutlineObject(enabled);
        }

        protected bool HasSpineHighlightTargets => spineHighlightTargets != null && spineHighlightTargets.Count > 0;

        protected virtual void SetOutlineObject(bool enabled)
        {
            if (OutlineOb != null)
                OutlineOb.SetActive(enabled);
        }

        protected virtual void SetSpineHighlight(bool enabled)
        {
            foreach (var target in spineHighlightTargets)
            {
                var skeleton = target != null ? target.Skeleton : null;
                if (skeleton == null) continue;

                if (enabled)
                {
                    if (!_spineHighlightRestoreColors.ContainsKey(target))
                        _spineHighlightRestoreColors[target] = GetSkeletonColor(target);

                    SetSkeletonColor(target, spineHighlightColor);
                }
                else if (_spineHighlightRestoreColors.TryGetValue(target, out var restoreColor))
                {
                    SetSkeletonColor(target, restoreColor);
                }
            }

            if (!enabled)
                _spineHighlightRestoreColors.Clear();
        }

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

        [Button("Find PowerDisplay")]
        protected virtual void FindPowerDisplay()
        {
            _powerDisplay = GetComponentInChildren<PowerDisplay>(true);
            _powerDisplay.gameObject.SetActive(false);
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

        [Button("Find Spine")]
        protected virtual void FindSpineAnimator()
        {
            if (model == null) return;
            
            spineHighlightTargets.Clear();
            spineHighlightTargets.Add(model.GetComponent<SkeletonAnimation>());

            if (spineHighlightTargets.Count == 0)
            {
                var child = model.transform.GetChild(0);
                if (child == null) return;
                
                spineHighlightTargets.Add(child.GetComponent<SkeletonAnimation>());
            }

            if (spineHighlightTargets.Count >= 1)
            {
                OutlineOb = null;
            }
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
