/// <summary>
/// Kiểu layout cho Native Ad full màn hình. Tên thành viên khớp CHÍNH XÁC hằng số enum Java
/// <c>com.cscmobi.ads.NativeAd$FullLayout</c> để có thể convert qua JNI bằng <c>ToString()</c>.
/// <c>RANDOM</c> sẽ chọn ngẫu nhiên LAYOUT_1..LAYOUT_6.
/// </summary>
public enum NativeAdFullLayout
{
    RANDOM,
    LAYOUT_1,
    LAYOUT_2,
    LAYOUT_3,
    LAYOUT_4,
    LAYOUT_5,
    LAYOUT_6,
}
