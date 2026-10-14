using System;
using System.Collections.Generic;
using UnityEngine;

// Save riêng cho Relic Book (relicData.json), tách khỏi PlayerData.
[Serializable]
public class RelicSaveData
{
    [SerializeField] private List<RelicRecord> relics = new();

    private List<RelicRecord> Relics => relics ??= new List<RelicRecord>();

    public int DiscoveredCount => Relics.Count;

    public bool HasUnseen => Relics.Exists(r => r != null && !r.isSeen);

    public bool IsDiscovered(string relicId) => GetRecord(relicId) != null;

    public RelicRecord GetRecord(string relicId)
    {
        if (string.IsNullOrEmpty(relicId)) return null;
        return Relics.Find(r => r != null && r.relicId == relicId);
    }

    // Chọn lần đầu: ghi level/phase lúc chọn, chưa xem (NEW). Đã mở khoá rồi → false.
    public bool Discover(string relicId, int levelId, int phaseIndex)
    {
        if (string.IsNullOrEmpty(relicId) || IsDiscovered(relicId)) return false;

        Relics.Add(new RelicRecord
        {
            relicId = relicId,
            levelId = levelId,
            phaseIndex = phaseIndex,
            isSeen = false
        });
        return true;
    }

    // Nhấn xem trong Book. Chưa mở khoá hoặc đã xem → false.
    public bool MarkSeen(string relicId)
    {
        var record = GetRecord(relicId);
        if (record == null || record.isSeen) return false;

        record.isSeen = true;
        return true;
    }
}

[Serializable]
public class RelicRecord
{
    public string relicId;
    public int levelId;
    public int phaseIndex;
    public bool isSeen;
}
