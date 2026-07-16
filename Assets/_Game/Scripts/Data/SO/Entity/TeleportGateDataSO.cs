using System.Collections.Generic;
using Sirenix.OdinInspector;
#if UNITY_EDITOR
using UnityEditor;
#endif
using UnityEngine;

namespace HeroTower.Entities
{
    [CreateAssetMenu(fileName = "TeleportGate_", menuName = "HeroTower/Entities/Teleport Gate Data")]
    public class TeleportGateDataSO : EntityDataSO
    {
        public int teleportPairId;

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
        public Color particleA;
        public Color particleB;
        public Color particleC;

        public Color GetColor(int index)
        {
            return index switch
            {
                0 => particleA,
                1 => particleB,
                2 => particleC,
                _ => particleA
            };
        }
    }
}