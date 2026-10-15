using System;
using UnityEngine;

namespace HeroTower.Relic
{
    [Flags]
    public enum RelicMechanic
    {
        None = 0,
        Enemy = 1,
        Weapon = 2,
        NegativeItem = 4,
        Item = 8,
        Bomb = 16
    }

    public enum RelicCategory
    {
        PowerGrowth,
        Risk,
        KillCombo,
        ItemMapInteraction
    }

    public abstract class RelicDataSO : ScriptableObject
    {
        [Tooltip("Id lưu save (Relic Book). Không đổi sau khi đã ship.")]
        public string relicId;
        public Sprite icon;
        public string displayName;
        [TextArea] public string description;
        [Tooltip("Mô tả gọn cho item trong Relic Book (vd \"+20 Power\"). Trống → dùng mô tả đầy đủ.")]
        [TextArea] public string shortDescription;
        public RelicCategory category;
        [Tooltip("Mechanic bắt buộc còn trong phase hiện tại hoặc phase kế. None = relic thường.")]
        public RelicMechanic requiredMechanic;

        public abstract RelicRuntime CreateRuntime();

        public virtual string FormatDescription(int currentPower) => description;

        // Mô tả không phụ thuộc Power (Relic Book).
        public virtual string GetGenericDescription() => description;

        // {N} = số đếm live (runtime IRelicDescriptionCounter). Giá trị khi chưa sở hữu; −1 = mô tả không có {N}.
        public virtual int InitialCounter => -1;

        // Popup chọn relic.
        public string FormatCardDescription(int currentPower) => ApplyCounter(FormatDescription(currentPower), InitialCounter);

        // Relic Book.
        public string FormatBookDescription() => ApplyCounter(GetGenericDescription(), InitialCounter);

        // Relic Book (item trong scroll view).
        public string FormatBookShortDescription() =>
            string.IsNullOrEmpty(shortDescription) ? FormatBookDescription() : ApplyCounter(shortDescription, InitialCounter);

        public static string ApplyCounter(string text, int counter) =>
            counter < 0 || string.IsNullOrEmpty(text) ? text : text.Replace("{N}", counter.ToString());
    }
}
