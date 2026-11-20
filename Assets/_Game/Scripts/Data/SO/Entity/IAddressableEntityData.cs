using UnityEngine.AddressableAssets;

namespace HeroTower.Entities
{
    public interface IAddressableEntityData
    {
        AssetReferenceGameObject AddressablePrefab { get; }
        bool HasAddressablePrefab { get; }
    }
}
