using UnityEngine;
using Sirenix.OdinInspector;

public enum EdgeType
{
    LeftEdge,   // Wall chạy theo cạnh TRÁI diamond
    RightEdge,  // Wall chạy theo cạnh PHẢI diamond
    Corner,     // Góc nối 2 cạnh — anchor tại điểm giao
    Center,     // Đứng giữa tile: pillar, deco nhỏ
    FreePlace   // Đặt tự do: stair, deco lớn
}

public enum MapBlockType
{
    Floor,
    Wall,
    Stair,
    Deco,
    Gate,
    Bg
}

[CreateAssetMenu(fileName = "MapBlock_", menuName = "HeroTower/Map/MapBlockData")]
public class MapBlockDataSO : ScriptableObject
{
    [PreviewField(80, ObjectFieldAlignment.Left)]
    public Sprite sprite;
    public MapBlockType blockType;
    public EdgeType edgeType;
    [MinValue(0.1f)]
    public float blockWidth = 1f;
    [MinValue(0.1f)]
    public float blockDepth = 1f;
    [MinValue(0.1f)]
    public float blockHeight = 1f;

    public Vector2 anchorOffset = new Vector2(0.5f, 0f);
    public Vector2 visualOffset;

    [Header("Theme")]
    [Tooltip("Dùng chung mọi theme — Theme Conversion sẽ giữ nguyên block này thay vì remap.")]
    public bool isSharedAcrossThemes;
}
