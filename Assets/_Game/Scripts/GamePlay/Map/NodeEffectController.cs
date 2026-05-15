using HeroTower.Map;
using UnityEngine;

namespace HeroTower.Player
{
    public class NodeEffectController : MonoBehaviour
    {
        // ─── Hover (OnFingerDown — ngón tay chạm nhưng chưa nhấc lên) ──────────

        /// <summary>
        /// Hiển thị highlight khi ngón tay đang đặt trên node.
        /// isValidTarget = true  → outline xanh (có thể đến)
        /// isValidTarget = false → outline đỏ (bị chặn)
        /// </summary>
        public void ShowHoverEffect(MapNode node, bool isValidTarget)
        {
            foreach (var entity in node.Entities)
            {
                entity.SetOutline(true);
            }
        }

        /// <summary>Tắt hover effect khi ngón tay rời (không tap) hoặc movement bắt đầu.</summary>
        public void HideHoverEffect(MapNode node)
        {
            foreach (var entity in node.Entities)
            {
                entity.SetOutline(false);
            }
        }

        // ─── Tap Confirmed (OnFingerTap — xác nhận di chuyển) ───────────────────

        /// <summary>
        /// Flash effect khi tap được xác nhận và player bắt đầu di chuyển.
        /// Thoáng qua, mạnh hơn hover.
        /// </summary>
        public void ShowTapConfirmEffect(MapNode node)
        {
            // TODO: quick scale pop + color flash
            // Gợi ý: DOTween Sequence — scale up 1.2 → scale down 1.0 trong 0.15s
        }

        // ─── Invalid Tap (tap vào node không đến được) ───────────────────────────

        /// <summary>
        /// Feedback khi player tap vào node không có đường đi hợp lệ.
        /// </summary>
        public void ShowInvalidTapEffect(MapNode node)
        {
            // TODO: shake nhẹ hoặc flash màu đỏ rồi tắt
            // Gợi ý: DOTween ShakePosition hoặc color flash đỏ → trắng
        }

        // ─── Combat Preview (optional — hiện power comparison) ──────────────────

        /// <summary>
        /// Hiện UI compare power khi hover vào enemy node (optional).
        /// VD: player power 10 vs enemy 8 → text màu xanh.
        /// </summary>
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