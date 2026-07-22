using UnityEngine;
using UnityEngine.AddressableAssets;

namespace HeroTower.Entities
{
    public enum DecorRemovalMode
    {
        Immediate,
        PlayVisualThenDespawn
    }

    [CreateAssetMenu(fileName = "Decor_", menuName = "HeroTower/Entities/Decor")]
    public class DecorDataSO : EntityDataSO
    {
        [Header("Decor")]
        public DecorRemovalMode removalMode = DecorRemovalMode.Immediate;

        [Header("Addressables")]
        [Tooltip("Optional runtime prefab loaded through Addressables. Leave empty to use the base prefab field.")]
        public AssetReferenceGameObject addressablePrefab;

        public bool HasAddressablePrefab => addressablePrefab != null && addressablePrefab.RuntimeKeyIsValid();
    }
}