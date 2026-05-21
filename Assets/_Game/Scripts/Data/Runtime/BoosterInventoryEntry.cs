using System;
using Sirenix.OdinInspector;
using UnityEngine;

[Serializable]
public class BoosterInventoryEntry
{
    [ReadOnly]
    public string boosterId;
    public int count;
}