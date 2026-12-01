using UnityEngine;
using Sirenix.OdinInspector;
using Spine.Unity;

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
    Bg,
    Fog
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

    [Tooltip("Số ô mỗi bước khi Kéo dòng trong Level Authoring (trục X, Y iso). Cho phép lẻ, tối thiểu 1.")]
    public Vector2 dragStepCells = Vector2.one;

    public Vector2 anchorOffset = new Vector2(0.5f, 0f);
    public Vector2 visualOffset;

    [Header("Theme")]
    [Tooltip("Dùng chung mọi theme — Theme Conversion sẽ giữ nguyên block này thay vì remap.")]
    public bool isSharedAcrossThemes;

    [ShowIf(nameof(IsFogBlock))]
    [Tooltip("Bán kính (world units) tính từ vị trí tile này — MapNode nằm trong bán kính sẽ bị Fog che, không cần khớp đúng ô lưới.")]
    public float fogCoverageRadius = 1f;

    [Header("Spine (tuỳ chọn)")]
    [Tooltip("Có SkeletonData → tool Terrain đặt SkeletonAnimation + SpineMapDecor thay vì SpriteRenderer (vd. mây decor).")]
    public SkeletonDataAsset spineData;
    [ShowIf(nameof(HasSpine))]
    [SpineSkin(dataField: nameof(spineData))]
    public string spineSkin;
    [ShowIf(nameof(HasSpine))]
    [SpineAnimation(dataField: nameof(spineData))]
    public string spineAnimation = "max";
    [ShowIf(nameof(HasSpine))]
    [Tooltip("Bù lệch nội dung Spine so với gốc (đơn vị trước khi nhân Map Scale), để decor nằm đúng ô.")]
    public Vector2 spineContentOffset;

    public bool HasSpine => spineData != null;

    private bool IsFogBlock => blockType == MapBlockType.Fog;
}
