using HeroTower.Entities;
using UnityEngine;

[CreateAssetMenu(fileName = "Door_", menuName = "HeroTower/Entities/Door")]
public class DoorDataSO : EntityDataSO
{
    [Tooltip("Cửa thoát phase: khoá đến khi xong goal phase, không dùng lever.")]
    public bool isPhaseExit;
}
