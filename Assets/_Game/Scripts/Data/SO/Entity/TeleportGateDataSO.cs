using System.Collections.Generic;
using Sirenix.OdinInspector;
#if UNITY_EDITOR
using UnityEditor;
#endif
using UnityEngine;
using UnityEngine.AddressableAssets;
using static HeroTower.Entities.TeleportGateDataSO;

namespace HeroTower.Entities
{
    [CreateAssetMenu(fileName = "TeleportGate_", menuName = "HeroTower/Entities/Teleport Gate Data")]
    public class TeleportGateDataSO : EntityDataSO, IAddressableEntityData
    {
        public int teleportPairId;

        [Header("Addressables")]
        [Tooltip("Optional runtime prefab loaded through Addressables. Leave empty to use the base prefab field.")]
        public AssetReferenceGameObject addressablePrefab;

        public AssetReferenceGameObject AddressablePrefab => addressablePrefab;
        public bool HasAddressablePrefab => addressablePrefab != null && addressablePrefab.RuntimeKeyIsValid();

        public enum VisualMode
        {
            Gate,
            FloorPad
        }

        [Header("Visual Mode")]
        public VisualMode visualMode = VisualMode.Gate;

        public List<TeleportGateColorSet> pairColorVariants = new();

        public TeleportGateColorSet GetPairColorVariant(int index)
        {
            if (pairColorVariants == null || pairColorVariants.Count == 0)
                return default;

            return pairColorVariants[Mathf.Abs(index) % pairColorVariants.Count];
        }

#if UNITY_EDITOR
        private static List<TeleportGateColorSet> s_clipboard;

        [PropertySpace(SpaceBefore = 10)]
        [HorizontalGroup("CopyPasteButtons")]
        [Button("Copy List", ButtonSizes.Medium)]
        [GUIColor(0.45f, 0.75f, 1f)]
        private void Editor_CopyPairColorVariants()
        {
            s_clipboard = new List<TeleportGateColorSet>(pairColorVariants);
            Debug.Log($"[TeleportGateDataSO] Copied {s_clipboard.Count} pairColorVariants from '{name}'.");
        }

        [PropertySpace(SpaceBefore = 10)]
        [HorizontalGroup("CopyPasteButtons")]
        [Button("Paste List", ButtonSizes.Medium)]
        [GUIColor(0.6f, 1f, 0.6f)]
        [EnableIf(nameof(HasClipboardData))]
        private void Editor_PastePairColorVariants()
        {
            if (s_clipboard == null)
            {
                Debug.LogWarning("[TeleportGateDataSO] Clipboard đang trống. Hãy Copy trước.");
                return;
            }

            Undo.RecordObject(this, "Paste Pair Color Variants");
            pairColorVariants = new List<TeleportGateColorSet>(s_clipboard);
            EditorUtility.SetDirty(this);
            Debug.Log($"[TeleportGateDataSO] Pasted {pairColorVariants.Count} pairColorVariants into '{name}'.");
        }

        private static bool HasClipboardData => s_clipboard != null;
#endif
    }

    [System.Serializable]
    public struct TeleportGateColorSet
    {
        public List<Color> colors;

        public Color GetColor(int index)
        {
            if (colors == null || colors.Count == 0)
                return Color.white;

            if (index < 0 || index >= colors.Count)
            {
                Debug.LogWarning($"[TeleportGateColorSet] Thiếu color cho VFX index {index} (chỉ setup {colors.Count} color).");
                return colors[Mathf.Clamp(index, 0, colors.Count - 1)];
            }

            return colors[index];
        }
    }
}