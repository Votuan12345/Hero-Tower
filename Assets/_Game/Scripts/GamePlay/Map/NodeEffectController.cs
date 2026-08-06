using HeroTower.Core;
using HeroTower.Events;
using HeroTower.Map;
using UnityEngine;

namespace HeroTower.Player
{
    public class NodeEffectController : MonoBehaviour
    {
        [SerializeField] private Color validColor = new Color(255, 235, 4, 255);
        [SerializeField] private Color invalidColor = new Color(255, 40, 4, 255);
        
        [Header("Tap Shake")]
        [SerializeField] protected float invalidShakeDuration = 0.25f;
        [SerializeField] protected float invalidShakeStrength = 0.22f;
        [SerializeField] protected int invalidShakeVibrato = 15;
        
        public void ShowHoverEffect(MapNode node, bool isValidTarget)
        {
            var color = isValidTarget ? validColor : invalidColor;
            foreach (var entity in node.BaseEntities)
            {
                if (entity != null)
                    entity.SetOutline(true, color);
            }
        }
        
        public void HideHoverEffect(MapNode node)
        {
            foreach (var entity in node.Entities)
            {
                entity.SetOutline(false);
            }
        }

        // ─── Tap Confirmed (OnFingerTap — xác nhận di chuyển) ───────────────────
        
        public void ShowTapConfirmEffect(MapNode node)
        {
            AudioManager.Instance.PlaySFX(AudioManager.Instance.sfxTapTing);
            
            foreach (var entity in node.BaseEntities)
            {
                entity?.PlayTapShake(invalidShakeDuration,  invalidShakeStrength, invalidShakeVibrato);
            }
        }

        public void ShowInvalidTapEffect(MapNode node)
        {
            AudioManager.Instance.PlaySFX(AudioManager.Instance.sfxTapValid);
        }

        public void ShowCombatPreview(MapNode node, int playerPower, int enemyTotalPower) { }
        public void HideCombatPreview() { }
    }
}