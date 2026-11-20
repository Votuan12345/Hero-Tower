using HeroTower.Entities;
using UnityEngine;
using UnityEngine.AddressableAssets;

[CreateAssetMenu(fileName = "Door_", menuName = "HeroTower/Entities/Door")]
public class DoorDataSO : EntityDataSO, IAddressableEntityData
{
    [Tooltip("Cửa thoát phase: khoá đến khi xong goal phase, không dùng lever.")]
    public bool isPhaseExit;

    [Header("Addressables")]
    [Tooltip("Optional runtime prefab loaded through Addressables. Leave empty to use the base prefab field.")]
    public AssetReferenceGameObject addressablePrefab;

    public AssetReferenceGameObject AddressablePrefab => addressablePrefab;
    public bool HasAddressablePrefab => addressablePrefab != null && addressablePrefab.RuntimeKeyIsValid();
}
