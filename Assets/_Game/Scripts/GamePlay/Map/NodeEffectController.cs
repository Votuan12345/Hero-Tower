using HeroTower.Map;
using UnityEngine;

namespace HeroTower.Player
{
    public class NodeEffectController : MonoBehaviour
    {
        public void ShowHoverEffect(MapNode node, bool isValidTarget)
        {
            foreach (var entity in node.Entities)
            {
                entity.SetOutline(true);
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

        }

        // ─── Invalid Tap (tap vào node không đến được) ───────────────────────────


        public void ShowInvalidTapEffect(MapNode node)
        {
            // TODO: shake nhẹ hoặc flash màu đỏ rồi tắt
            // Gợi ý: DOTween ShakePosition hoặc color flash đỏ → trắng
        }

        // ─── Combat Preview (optional — hiện power comparison) ──────────────────
        
        public void ShowCombatPreview(MapNode node, int playerPower, int enemyTotalPower)
        {
            // TODO: hiện popup power comparison nhỏ
        }

        public void HideCombatPreview()
        {
            // TODO: ẩn popup
        }
    }
}