using EPOOutline;
using HeroTower.Map;
using TMPro;
using UnityEngine;

namespace HeroTower.Entities
{
    /// <summary>
    /// Base class for all entities on the map.
    /// Implement IMapEntity — can stand on MapNode and block paths.
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public abstract class BaseEntity : MonoBehaviour, IMapEntity
    {
        [SerializeField] protected TextMeshPro currentPowerText;
        [SerializeField] protected Outlinable outlinable;
        
        // ─── IMapEntity ──────────────────────────────────────────────────────────
        public abstract EntityType EntityType { get; }
        public abstract int Power { get; }
        public float StopOffset => _data != null ? _data.stopOffset : 0.4f;
        public MapNode OccupiedNode { get; set; }
        public bool IsBlocked => _data != null && _data.isBlocked;
        
        // ─── State ───────────────────────────────────────────────────────────────
        protected EntityDataSO _data;
        public bool IsActive { get; private set; }

        // ─── Init ────────────────────────────────────────────────────────────────

        public virtual void Initialize(EntityDataSO data)
        {
            _data = data;
            IsActive = true;

            SetOutline(false);
        }
        
        public virtual void SetFacing(bool faceRight)
        {
            Vector3 s = transform.localScale;
            s.x = faceRight ? Mathf.Abs(s.x) : -Mathf.Abs(s.x);
            transform.localScale = s;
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
            MapController.Current?.UnregisterEntity(this);
        }

        protected virtual void OnDisable()
        {
            // Safety: Unregister if suddenly disabled (e.g., ObjectPool recycle)
            if (IsActive && OccupiedNode != null)
                MapController.Current?.UnregisterEntity(this);
            
            SetOutline(false);
        }

        protected virtual void UpdateCurrentPowerText()
        {
            if(currentPowerText == null) return;
            
            if(Power <= 0) currentPowerText.text = string.Empty;
            else currentPowerText.SetText(Power.ToString());
        }

        public virtual void SetOutline(bool enabled)
        {
            if (outlinable != null)
                outlinable.enabled = enabled;
        }
    }
}
