# Hướng dẫn tích hợp NativeAd & BannerNativeAd cho Unity

Tài liệu này hướng dẫn cách đưa thư viện Android `com.cscmobi.ads` (module `:ads`) vào một
project **Unity** và gọi `NativeAd` / `BannerNativeAd` từ code C#.

Thư viện là một **Android library** bọc quanh Google Mobile Ads (AdMob) Native Ads. Nó được
thiết kế để dùng từ Unity: interface callback tên `UnityAdListener`, mọi API show/hide đều
trả về trạng thái để phía C# điều phối.

---

## Mục lục

1. [Tổng quan kiến trúc](#1-tổng-quan-kiến-trúc)
2. [Yêu cầu & phụ thuộc](#2-yêu-cầu--phụ-thuộc)
3. [Bước 1 — Build AAR từ module `:ads`](#3-bước-1--build-aar-từ-module-ads)
4. [Bước 2 — Đưa vào Unity](#4-bước-2--đưa-vào-unity)
5. [Bước 3 — Cầu nối C# (khởi tạo SDK)](#5-bước-3--cầu-nối-c-khởi-tạo-sdk)
6. [Bước 4 — Cài đặt Listener (AndroidJavaProxy)](#6-bước-4--cài-đặt-listener-androidjavaproxy)
7. [Bước 5 — Dùng NativeAd (FULL / COLLAPSIBLE)](#7-bước-5--dùng-nativead-full--collapsible)
8. [Bước 6 — Dùng BannerNativeAd (BANNER)](#8-bước-6--dùng-bannernativead-banner)
9. [Vòng đời, threading & lưu ý quan trọng](#9-vòng-đời-threading--lưu-ý-quan-trọng)
10. [Bảng tra cứu API](#10-bảng-tra-cứu-api)
11. [Xử lý sự cố](#11-xử-lý-sự-cố)

---

## 1. Tổng quan kiến trúc

| Thành phần | Vai trò |
|---|---|
| `com.cscmobi.ads.InterNativeAd` | **Facade khuyến nghị** cho Unity — quảng cáo Native toàn màn hình (kiểu Interstitial). Đóng gói `NativeAd` ở `FULL`, chỉ mở `load / show / hide / isReady / destroy`. |
| `com.cscmobi.ads.CollapsibleNativeAd` | **Facade khuyến nghị** cho Unity — quảng cáo Native kiểu Collapsible (trượt từ đáy). Đóng gói `NativeAd` ở `COLLAPSIBLE`, API tối giản như trên. |
| `com.cscmobi.ads.BannerNativeAd` | Kế thừa `NativeAd`, cố định `Mode.BANNER`, **tự động refresh** nội dung theo chu kỳ. |
| `com.cscmobi.ads.NativeAd` | Lớp lõi (đầy đủ). Chọn kiểu hiển thị qua `Mode`: `FULL`, `COLLAPSIBLE`, `BANNER`. Các facade ở trên bọc lại lớp này; bạn vẫn có thể dùng trực tiếp nếu cần toàn quyền. |
| `com.cscmobi.ads.UnityAdListener` | Interface callback (loaded / failed / opened / closed / clicked / paid…). Phía Unity hiện thực bằng `AndroidJavaProxy`. |

Luồng chuẩn: `initialize` (1 lần) → `load` → nhận `onAdLoaded` → `show` → `hide` (ẩn tạm, vẫn
giữ ad) hoặc `destroy` (hủy hẳn).

> **Nên dùng gì?** Cho toàn màn hình (interstitial) dùng **`InterNativeAd`**; kiểu trượt từ đáy
> dùng **`CollapsibleNativeAd`**; banner dùng **`BannerNativeAd`**. Cả ba đều không cần bạn tự quản
> `Mode`. Chỉ đụng tới `NativeAd` lõi khi cần tuỳ biến sâu.

---

## 2. Yêu cầu & phụ thuộc

- **Android minSdk:** 24 (thư viện `:ads` yêu cầu ≥ 24).
- **Google Mobile Ads SDK:** `com.google.android.gms:play-services-ads:23.1.0` (bản đang dùng
  trong repo — Unity **phải** cung cấp dependency này, xem [Bước 2](#4-bước-2--đưa-vào-unity)).
- **AdMob App ID:** bắt buộc khai báo trong `AndroidManifest`. ID test công khai của Google:
  `ca-app-pub-3940256099942544~3347511713` — thay bằng App ID thật của bạn khi lên production.
- **Ad Unit ID (Native Advanced):** ví dụ test công khai của Google:
  - Native (ảnh): `ca-app-pub-3940256099942544/2247696110`
  - Native (video): `ca-app-pub-3940256099942544/1044960115`

> ⚠️ Native ad cần **Native Advanced** ad unit, không dùng được unit của banner/interstitial.

---

## 3. Bước 1 — Build AAR từ module `:ads`

Từ thư mục gốc project Android:

```bash
# Windows PowerShell
.\gradlew.bat :ads:assembleRelease
```

File AAR xuất ra tại:

```
ads/build/outputs/aar/ads-release.aar
```

> Nếu cần debug symbols khi thử nghiệm, dùng `:ads:assembleDebug` → `ads-debug.aar`.

---

## 4. Bước 2 — Đưa vào Unity

### 4.1. Copy AAR

Đặt file AAR vào:

```
Assets/Plugins/Android/ads-release.aar
```

### 4.2. Cung cấp Google Mobile Ads SDK

AAR **không** đóng gói sẵn `play-services-ads`. Chọn 1 trong 2 cách:

**Cách A — External Dependency Manager for Unity (EDM4U, khuyến nghị):**
Tạo file `Assets/Editor/AdsDependencies.xml`:

```xml
<dependencies>
  <androidPackages>
    <androidPackage spec="com.google.android.gms:play-services-ads:23.1.0" />
  </androidPackages>
</dependencies>
```

Rồi chạy **Assets → External Dependency Manager → Android Resolver → Resolve**.

**Cách B — Custom Gradle template:**
Bật **Player Settings → Publishing Settings → Custom Main Gradle Template**, rồi thêm vào
`Assets/Plugins/Android/mainTemplate.gradle`:

```gradle
dependencies {
    implementation 'com.google.android.gms:play-services-ads:23.1.0'
}
```

> Nếu project đã dùng **Google Mobile Ads Unity Plugin** thì SDK đã có sẵn — bỏ qua mục này để
> tránh trùng dependency.

### 4.3. Khai báo AdMob App ID

Bật **Custom Main Manifest** (`Assets/Plugins/Android/AndroidManifest.xml`) và thêm trong
`<application>`:

```xml
<meta-data
    android:name="com.google.android.gms.ads.APPLICATION_ID"
    android:value="ca-app-pub-3940256099942544~3347511713"/>
```

(Nếu dùng Google Mobile Ads Unity Plugin, có thể khai App ID trong settings của plugin thay vì
sửa manifest.)

### 4.4. Giữ class khi minify (ProGuard/R8)

Unity gọi class theo tên và `AndroidJavaProxy` hiện thực interface theo tên, nên khi bật minify
phải giữ lại. Thêm vào file ProGuard của Unity (`Assets/Plugins/Android/proguard-user.txt`):

```proguard
-keep class com.cscmobi.ads.** { *; }
-keep interface com.cscmobi.ads.UnityAdListener { *; }
```

---

## 5. Bước 3 — Cầu nối C# (khởi tạo SDK)

Tạo một helper C# lấy `Activity` hiện tại của Unity và khởi tạo SDK **một lần** lúc startup.

```csharp
using UnityEngine;

public static class AdBridge
{
    // MATCH_PARENT / WRAP_CONTENT (hằng số ViewGroup.LayoutParams)
    public const int MATCH_PARENT = -1;
    public const int WRAP_CONTENT = -2;

    public static AndroidJavaObject CurrentActivity()
    {
        using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
            return player.GetStatic<AndroidJavaObject>("currentActivity");
    }

    /// Gọi 1 lần khi app khởi động (khởi tạo Google Mobile Ads).
    public static void InitializeSdk()
    {
        var activity = CurrentActivity();
        activity.Call("runOnUiThread", new AndroidJavaRunnable(() =>
        {
            using (var nativeAdClass = new AndroidJavaClass("com.cscmobi.ads.NativeAd"))
                nativeAdClass.CallStatic("initialize", activity);
        }));
    }

    /// Chạy một hành động trên Android UI thread (bắt buộc cho load/show/hide).
    public static void RunOnUiThread(System.Action action)
    {
        CurrentActivity().Call("runOnUiThread", new AndroidJavaRunnable(() => action()));
    }

    /// Lấy giá trị enum tĩnh, ví dụ Mode.FULL hay FullLayout.RANDOM.
    public static AndroidJavaObject Enum(string classNameWithDollar, string valueName)
    {
        using (var cls = new AndroidJavaClass(classNameWithDollar))
            return cls.GetStatic<AndroidJavaObject>(valueName);
    }
}
```

> Lưu ý: tên inner class trong JNI dùng dấu `$`, ví dụ `com.cscmobi.ads.NativeAd$Mode`.

---

## 6. Bước 4 — Cài đặt Listener (AndroidJavaProxy)

Hiện thực `UnityAdListener` bằng `AndroidJavaProxy`. **Phải khai báo đủ tất cả method** (kể cả
`onCloseClick`, `onMediaClick` — dù là `default` bên Java, proxy vẫn cần có để không bị lỗi khi
SDK gọi tới).

```csharp
using System;
using UnityEngine;

public class UnityAdListenerProxy : AndroidJavaProxy
{
    public Action<string> OnLoaded;
    public Action<string, string> OnFailedToLoad;
    public Action<string, string> OnShowFailed;
    public Action<string> OnOpened;
    public Action<string> OnClosed;
    public Action<string> OnCloseClick;
    public Action<string> OnMediaClick;
    public Action<string> OnClicked;
    public Action<string> OnImpression;
    public Action<string, long, string, int> OnPaid;

    public UnityAdListenerProxy() : base("com.cscmobi.ads.UnityAdListener") { }

    // Tên method phải khớp CHÍNH XÁC với Java (camelCase).
    void onAdLoaded(string adUnitId)                       => OnLoaded?.Invoke(adUnitId);
    void onAdFailedToLoad(string adUnitId, string error)   => OnFailedToLoad?.Invoke(adUnitId, error);
    void onAdFullScreenContentFailed(string id, string e)  => OnShowFailed?.Invoke(id, e);
    void onAdFullScreenContentOpened(string adUnitId)      => OnOpened?.Invoke(adUnitId);
    void onAdFullScreenContentClosed(string adUnitId)      => OnClosed?.Invoke(adUnitId);
    void onCloseClick(string adUnitId)                     => OnCloseClick?.Invoke(adUnitId);
    void onMediaClick(string adUnitId)                     => OnMediaClick?.Invoke(adUnitId);
    void onAdClicked(string adUnitId)                      => OnClicked?.Invoke(adUnitId);
    void onAdImpressionRecorded(string adUnitId)           => OnImpression?.Invoke(adUnitId);
    void onAdPaid(string adUnitId, long valueMicros, string currencyCode, int precisionType)
        => OnPaid?.Invoke(adUnitId, valueMicros, currencyCode, precisionType);
}
```

> ⚠️ **Threading:** các callback này được gọi từ **Android UI thread**, không phải Unity main
> thread. Nếu cần đụng tới `GameObject`/UI của Unity, hãy marshal về main thread (ví dụ dùng một
> queue chạy trong `Update()`), đừng gọi trực tiếp API Unity trong callback.

---

## 7. Bước 5 — Dùng InterNativeAd (toàn màn hình) & CollapsibleNativeAd

Hai facade này có cùng bộ API tối giản — chỉ cần `load` / `isReady` / `show` / `hide` / `destroy`,
**không cần** truyền `Mode` hay container. Đây là cách dùng khuyến nghị cho Unity.

### 7.1. InterNativeAd (kiểu Interstitial — full màn hình)

```csharp
using UnityEngine;

public class InterAdExample : MonoBehaviour
{
    private AndroidJavaObject _ad;
    private UnityAdListenerProxy _listener;
    private const string AdUnitId = "ca-app-pub-3940256099942544/2247696110";

    public void Load()
    {
        var activity = AdBridge.CurrentActivity();

        // Không cần Mode — class đã cố định FULL.
        _ad = new AndroidJavaObject("com.cscmobi.ads.InterNativeAd");

        _listener = new UnityAdListenerProxy
        {
            OnLoaded       = id => Debug.Log("Inter loaded: " + id),
            OnFailedToLoad = (id, e) => Debug.LogWarning("Load failed: " + e),
            OnShowFailed   = (id, e) => Debug.LogWarning("Show failed: " + e),
            OnClosed       = id => Debug.Log("Inter closed"),
            OnPaid         = (id, micros, cur, prec) => Debug.Log($"Paid {micros} {cur}"),
        };

        AdBridge.RunOnUiThread(() =>
            _ad.Call("load", activity, AdUnitId, _listener));
    }

    public void Show()
    {
        if (_ad == null || !_ad.Call<bool>("isReady")) return;
        var activity = AdBridge.CurrentActivity();

        // (Tuỳ chọn) chọn layout trước khi show: LAYOUT_1..LAYOUT_6 hoặc RANDOM
        var layout = AdBridge.Enum("com.cscmobi.ads.NativeAd$FullLayout", "RANDOM");
        _ad.Call("setLayout", layout);

        AdBridge.RunOnUiThread(() => _ad.Call<bool>("show", activity)); // show(Activity)
    }

    public void Hide()    // ẩn tạm, ad vẫn sẵn sàng
    {
        if (_ad != null) AdBridge.RunOnUiThread(() => _ad.Call<bool>("hide"));
    }

    public void Destroy()
    {
        if (_ad == null) return;
        AdBridge.RunOnUiThread(() => _ad.Call("destroy"));
        _ad.Dispose();
        _ad = null;
    }
}
```

### 7.2. CollapsibleNativeAd (trượt từ đáy)

Y hệt InterNativeAd, chỉ khác tên class và **không có** `setLayout` (kiểu collapsible dùng layout
cố định):

```csharp
var activity = AdBridge.CurrentActivity();
var ad = new AndroidJavaObject("com.cscmobi.ads.CollapsibleNativeAd");

AdBridge.RunOnUiThread(() => ad.Call("load", activity, AdUnitId, listener));
// ...khi onAdLoaded:
AdBridge.RunOnUiThread(() => ad.Call<bool>("show", activity));
// ...ẩn / hủy:
AdBridge.RunOnUiThread(() => ad.Call<bool>("hide"));
AdBridge.RunOnUiThread(() => ad.Call("destroy"));
```

- Cả hai đều tự có nút đóng + đếm ngược; khi người dùng bấm close, thư viện **destroy** ad và bắn
  `onCloseClick` → muốn hiện lại phải `load` mới.
- `setLayout(...)` (chỉ có ở `InterNativeAd`): `RANDOM` sẽ chọn ngẫu nhiên LAYOUT_1..6.

> Nếu cần toàn quyền (đổi Mode động, thông tin media chi tiết…), dùng thẳng lớp lõi
> `com.cscmobi.ads.NativeAd` — xem [Bảng tra cứu API](#10-bảng-tra-cứu-api).

---

## 8. Bước 6 — Dùng BannerNativeAd (BANNER)

Banner cần một **container `ViewGroup`** để gắn view vào. Unity không có sẵn container, nên ta
tạo một `FrameLayout` và add vào content view của Activity, rồi truyền vào `show`.

```csharp
using UnityEngine;

public class BannerAdExample : MonoBehaviour
{
    private AndroidJavaObject _banner;
    private AndroidJavaObject _container;
    private UnityAdListenerProxy _listener;
    private const string AdUnitId = "ca-app-pub-3940256099942544/2247696110";

    // Gravity: TOP=48, BOTTOM=80, CENTER_HORIZONTAL=1
    private const int GRAVITY_BOTTOM = 80 | 1;

    private void EnsureContainer(AndroidJavaObject activity)
    {
        if (_container != null) return;

        _container = new AndroidJavaObject("android.widget.FrameLayout", activity);
        var lp = new AndroidJavaObject(
            "android.widget.FrameLayout$LayoutParams",
            AdBridge.MATCH_PARENT, AdBridge.WRAP_CONTENT);
        lp.Set("gravity", GRAVITY_BOTTOM);      // banner dính đáy màn hình
        activity.Call("addContentView", _container, lp);
    }

    public void Load()
    {
        var activity = AdBridge.CurrentActivity();

        _banner = new AndroidJavaObject("com.cscmobi.ads.BannerNativeAd");
        _banner.Call("setRefreshSeconds", 30);   // tự refresh mỗi 30s (mặc định 30, tối thiểu 1)
        _banner.Call("setAutoRefresh", true);

        _listener = new UnityAdListenerProxy
        {
            OnLoaded = id => Debug.Log("Banner loaded"),
            OnFailedToLoad = (id, e) => Debug.LogWarning("Banner load failed: " + e),
        };

        AdBridge.RunOnUiThread(() =>
        {
            EnsureContainer(activity);
            _banner.Call("loadAd", activity, AdUnitId, _listener);
        });
    }

    public void Show()
    {
        if (_banner == null || !_banner.Call<bool>("isReady")) return;
        var activity = AdBridge.CurrentActivity();
        AdBridge.RunOnUiThread(() =>
        {
            EnsureContainer(activity);
            _banner.Call<bool>("show", activity, _container);  // show(Activity, ViewGroup)
        });
    }

    public void Hide()   // ẩn tạm, ad vẫn sẵn sàng → Show lại được ngay
    {
        if (_banner == null) return;
        AdBridge.RunOnUiThread(() => _banner.Call<bool>("hide"));
    }

    public void Destroy()
    {
        if (_banner == null) return;
        AdBridge.RunOnUiThread(() => _banner.Call("destroy"));
        _banner.Dispose();
        _banner = null;
    }
}
```

- `BannerNativeAd` tự load ad mới sau mỗi `refreshSeconds` và **tự show lại** khi content mới sẵn
  sàng (giữ nguyên vị trí). Tắt bằng `setAutoRefresh(false)`.
- `hide()` chỉ gỡ view + dừng hiệu ứng, **không destroy** → `isReady()` vẫn `true`, gọi
  `show(activity, container)` là hiện lại ngay mà không cần load.
- Nút CTA của banner có hiệu ứng **pulse** (phóng to/thu nhỏ nhẹ) tự chạy khi show, tự dừng khi
  hide/destroy.

---

## 9. Vòng đời, threading & lưu ý quan trọng

- **UI thread bắt buộc:** mọi lệnh `loadAd`, `show`, `hide`, `closeAd`, `destroy` phải chạy trên
  Android UI thread → luôn bọc trong `runOnUiThread` (helper `AdBridge.RunOnUiThread`). Bỏ qua
  điều này sẽ gây crash hoặc không hiện ad.
- **Giá trị trả về qua `runOnUiThread`:** vì `runOnUiThread` là bất đồng bộ, không lấy trực tiếp
  được `bool` của `show`. Cách an toàn: kiểm tra `isReady()` trước, rồi gọi `show` trong UI
  thread; kết quả thực tế theo dõi qua callback `onAdFullScreenContentOpened` / `onShowFailed`.
- **`hide()` vs `destroy()`:**
  - `hide()` → ẩn tạm, giữ ad, `isReady()` vẫn `true`, show lại được.
  - `destroy()` → hủy ad, giải phóng; muốn dùng lại phải `loadAd` mới.
- **Xoay màn hình:** thư viện tự lắng nghe và dựng lại layout theo hướng mới (Full/Collapsible/
  Banner) — không cần xử lý thêm từ Unity.
- **Dọn dẹp:** gọi `destroy()` (trong UI thread) và `Dispose()` các `AndroidJavaObject` khi không
  dùng nữa để tránh rò rỉ.

### Kiểm tra loại ad sau khi load (tuỳ chọn)

Trong callback `onAdLoaded` bạn có thể hỏi thêm:

| Method | Ý nghĩa |
|---|---|
| `bool hasMediaContent()` | Có media (ảnh/video) hay chỉ có icon |
| `bool isVideoAd()` | Media là video |
| `float getVideoDuration()` | Thời lượng video (giây), 0 nếu không phải video |
| `float getMediaAspectRatio()` | Tỉ lệ khung media (rộng/cao) |

---

## 10. Bảng tra cứu API

### `InterNativeAd` (facade — FULL)

| Thành viên | Mô tả |
|---|---|
| `InterNativeAd()` / `InterNativeAd(FullLayout)` | Khởi tạo (tuỳ chọn layout Full ban đầu). |
| `void setLayout(FullLayout)` | Đặt layout cho lần show kế tiếp (LAYOUT_1..6 / RANDOM). |
| `FullLayout getLastShownLayout()` | Layout thực tế đã dùng lần gần nhất. |
| `void load(Context, String adUnitId, UnityAdListener)` | Tải ad. |
| `boolean isReady()` | Đã sẵn sàng show chưa. |
| `boolean show(Activity)` | Hiện ad full-screen. `true` nếu đã show. |
| `boolean hide()` | Ẩn (không destroy) — show lại được. |
| `boolean isShowing()` | Đang hiển thị không. |
| `void destroy()` | Hủy ad. |

### `CollapsibleNativeAd` (facade — COLLAPSIBLE)

| Thành viên | Mô tả |
|---|---|
| `CollapsibleNativeAd()` | Khởi tạo. |
| `void load(Context, String adUnitId, UnityAdListener)` | Tải ad. |
| `boolean isReady()` | Đã sẵn sàng show chưa. |
| `boolean show(Activity)` | Hiện ad collapsible. `true` nếu đã show. |
| `boolean hide()` | Ẩn (không destroy) — show lại được. |
| `boolean isShowing()` | Đang hiển thị không. |
| `void destroy()` | Hủy ad. |

### `NativeAd` (lớp lõi, đầy đủ)

| Thành viên | Mô tả |
|---|---|
| `NativeAd(Mode)` / `NativeAd(Mode, FullLayout)` | Khởi tạo với chế độ (và layout Full mặc định). |
| `enum Mode` | `FULL`, `BANNER`, `COLLAPSIBLE`. |
| `enum FullLayout` | `LAYOUT_1`…`LAYOUT_6`, `RANDOM`. |
| `static void initialize(Context)` | Khởi tạo Google Mobile Ads (gọi 1 lần). |
| `void loadAd(Context, String adUnitId, UnityAdListener)` | Tải ad. |
| `boolean isReady()` | Ad đã load xong chưa. |
| `boolean show(Activity, ViewGroup)` | Hiện ad. Trả `true` nếu ready & đã hiện; `false` nếu chưa ready / thiếu container. |
| `boolean show(Activity)` | Như trên, banner dùng container đã lưu. Dùng để **show lại** sau `hide()`. |
| `boolean hide()` | Ẩn ad (không destroy). `true` nếu đang hiện và đã ẩn. |
| `boolean isShowing()` | Ad có đang hiển thị không. |
| `void closeAd(Activity)` | Đóng UI **và** destroy ad (bắn `onAdFullScreenContentClosed`). |
| `void destroy()` | Hủy ad, giải phóng. |
| `Mode getMode()` | Chế độ hiện tại. |
| `FullLayout getFullLayout()` / `setFullLayout(FullLayout)` | Layout Full cho lần show kế tiếp. |
| `FullLayout getLastShownFullLayout()` | Layout thực tế đã dùng lần show gần nhất (sau khi giải `RANDOM`). |
| `boolean hasMediaContent()` / `isVideoAd()` | Thông tin media. |
| `float getVideoDuration()` / `getMediaAspectRatio()` | Thông tin video/tỉ lệ. |
| `String getAdSourceName()` / `getAdapterClassName()` / `getResponseId()` | Thông tin nguồn ad (debug/analytics). |

### `BannerNativeAd extends NativeAd`

| Thành viên | Mô tả |
|---|---|
| `BannerNativeAd()` | Khởi tạo, cố định `Mode.BANNER`. |
| `void setRefreshSeconds(int)` | Chu kỳ auto-refresh (giây), tối thiểu 1, mặc định 30. |
| `int getRefreshSeconds()` | Đọc chu kỳ. |
| `void setAutoRefresh(boolean)` | Bật/tắt auto-refresh. |
| `boolean isAutoRefresh()` | Trạng thái auto-refresh. |

### `UnityAdListener` (callback)

| Method | Khi nào |
|---|---|
| `onAdLoaded(String)` | Load thành công. |
| `onAdFailedToLoad(String, String error)` | Load lỗi. |
| `onAdFullScreenContentFailed(String, String error)` | Show lỗi. |
| `onAdFullScreenContentOpened(String)` | Ad hiện lên. |
| `onAdFullScreenContentClosed(String)` | Ad đóng. |
| `onCloseClick(String)` *(default)* | Người dùng bấm nút close (sau đó ad bị destroy). |
| `onMediaClick(String)` *(default)* | Người dùng chạm media (chỉ thông báo). |
| `onAdClicked(String)` | Ad bị click. |
| `onAdImpressionRecorded(String)` | Ghi nhận impression. |
| `onAdPaid(String, long valueMicros, String currency, int precision)` | Sự kiện doanh thu (paid). |

---

## 11. Xử lý sự cố

| Triệu chứng | Nguyên nhân thường gặp |
|---|---|
| `ClassNotFoundException com.cscmobi.ads.NativeAd` | AAR chưa nằm trong `Assets/Plugins/Android/`, hoặc bị R8 xóa → thêm keep rule (mục 4.4). |
| `NoClassDefFoundError` về `com.google.android.gms.ads.*` | Thiếu `play-services-ads` → cấu hình EDM4U/Gradle template (mục 4.2). |
| Ad load được nhưng **không hiện** | `show` không chạy trên UI thread, hoặc banner thiếu container. |
| Crash "Only the original thread that created a view hierarchy..." | Gọi `show`/`hide` ngoài UI thread → bọc `runOnUiThread`. |
| Banner không thấy | Container add sai vị trí/gravity, hoặc bị UI Unity che → kiểm tra `addContentView` + gravity. |
| `onAdFailedToLoad` báo "No ad config"/"no fill" | Sai loại ad unit (phải là **Native Advanced**), hoặc tài khoản chưa có fill. |
| App ID lỗi lúc khởi động | Thiếu/sai meta-data `APPLICATION_ID` trong manifest (mục 4.3). |

---

*Tài liệu tham chiếu mã nguồn:
[`InterNativeAd.java`](../ads/src/main/java/com/cscmobi/ads/InterNativeAd.java),
[`CollapsibleNativeAd.java`](../ads/src/main/java/com/cscmobi/ads/CollapsibleNativeAd.java),
[`BannerNativeAd.java`](../ads/src/main/java/com/cscmobi/ads/BannerNativeAd.java),
[`NativeAd.java`](../ads/src/main/java/com/cscmobi/ads/NativeAd.java),
[`UnityAdListener.java`](../ads/src/main/java/com/cscmobi/ads/UnityAdListener.java). Ví dụ dùng thực tế (Android thuần):
[`app/src/main/java/com/cscmobi/nativead/MainActivity.java`](../app/src/main/java/com/cscmobi/nativead/MainActivity.java).*
