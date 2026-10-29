# PLA Summary 1: Playable Ads Hero War bằng Luna (thiết lập + debug build)

Session 2026-10-29. Mảng việc mới, tách khỏi game chính (branch `relic-system` của Hero Tower không bị sửa gì).
Yêu cầu và kịch bản: `docs/superpowers/pla/PLA_Requirements.md` (bản gốc xlsx/docx cùng thư mục). **Đọc file đó trước.**

## 0. Quy tắc làm việc (giữ nguyên)

- Tiếng Việt, xưng "mình", gọi user "bạn".
- Đọc code thật trước khi đề xuất. Chỗ nào chưa chắc thì hỏi. Sửa đúng chỗ.
- Không `git commit`. Cuối việc thì báo danh sách file.
- Unity MCP không kết nối được → dùng **Unity CLI** (`unity`, 1.0.0-beta.13, xem mục 5).

## 1. Quyết định đã chốt

- **3 bản PLA = 3 project Unity riêng.** Làm **1 project lõi + PLA1 trước**, sau đó nhân bản sang PLA2 và PLA3.
- **Bỏ Relic và Multi-Phase.** Mỗi PLA chỉ có một màn chơi.
- **Luna Lite**, chỉ xuất Unity Ads, < 5MB, thời lượng **30s**.
- Level: user tự chọn **level boss**. PLA2 dùng 2 boss nữ (**Skeleton** và **Demon**) cùng map tương ứng. PLA3 dùng **level 6 (id 5)**. **Link store: user sẽ gửi sau.**
- Code PLA **viết mới cho gọn**:
  - Lấy lại asset của Hero Tower (Spine, sprite, map) và tham khảo logic (node, power, đánh quái).
  - **Không** mang `GameManager`, `LevelLoader`, `DataManager`, `EventBus`, Addressables, Odin, SDK.
  - Gọi trực tiếp qua một controller PLA.
- **UniTask → Coroutine** (Luna không hỗ trợ). Khi dùng Coroutine:
  - Cleanup viết riêng, không dựa vào `finally` (StopCoroutine không chạy `finally`).
  - Tween phải kill/`SetLink`.
  - Chờ tween bằng `tween.WaitForCompletion()`, chờ Spine bằng `WaitForSpineAnimationComplete`.
- **Giữ:**
  - DOTween (bản thường, không lấy Pro).
  - **Cinemachine 2.10.7.** Luna hỗ trợ bản 2.10.1–2.10.7 trên Unity 6000.0.
  - **LeanTouch** (user muốn tap và vuốt mượt như game).
- **Bỏ:**
  - Input System → dùng legacy Input (`activeInputHandler: 0`), để LeanTouch đọc Input cũ.
  - Timeline (Luna không hỗ trợ, LP1032).
- **Outline:**
  - EPOOutline chưa test, có thể không chạy trên Luna.
  - Phương án thay: shader Spine có sẵn `Spine-Skeleton-OutlineOnly-URP` (material `boss demon_..._Outline.mat` trong Hero Tower).
- Khi kéo hoặc zoom camera, nên giới hạn hoặc tắt lúc tay hướng dẫn đang hiện (chưa chốt).

## 2. Sự thật kỹ thuật đã xác minh

- **Hero Tower thật ra dùng Unity 6000.0.73f1 + URP 17** (AI_CONTEXT ghi "2022.3" là cũ).
- Render pipeline là **URP-Mobie + Universal Renderer (forward)**, KHÔNG phải 2D Renderer. Renderer có EPO Feature.
- Hero Spine dùng shader `Universal Render Pipeline/Spine/Skeleton` (guid `b2f45941…`).
- Thông số lấy theo game: hero Model scale 0.7, camera ortho 30.
- Skin hero ghép bằng `new Skin("runtime_combo")` + `clothes/original` + `weapon/sword_1`, giống `PlayerAppearanceController.RebuildSkin`.
- Animation hero: idle, move, sword_attacks_1, hurt, die, dance_win…
- Animation boss demon: idle, roar, fight, hurt, die.
- Dung lượng: `hero.png` 3.8MB, `boss demon.png` cũng lớn → **chắc chắn phải giảm texture** mới xuống < 5MB.

**Luna** = Unity Playworks Plugin **7.2.0**, cài dạng local package `file:C:/Users/VoTuan/Downloads/7.2.0/scripts`. Đường dẫn tuyệt đối nên dễ hỏng → nên chép vào `Packages/` của project.
- Runtime là DLL:
  - `Luna.Unity.Playable.InstallFullGame()`: mở store, dùng cho CTA.
  - `Luna.Unity.LifeCycle.GameStarted()` / `GameEnded()`.
  - Trong Editor các hàm này chỉ in "Not Implemented", như vậy là bình thường.
- Mở bằng menu `Tools/Unity Playworks Plugin` (Ctrl+E). User phải đăng nhập.
- Luna **chỉ biên dịch code nằm trong `Assets/`**. Package UPM/git chỉ dùng được nếu Luna có DLL đóng sẵn trong `7.2.0/pipeline/templates/LunaCompiler/packages`:
  - DOTween 1.2.705
  - Cinemachine
  - TMP
  - spine-csharp **chỉ 4.0 và 4.1**
- → **Spine 4.2 phải đặt source trong Assets.**
- **Define `UNITY_LUNA`** được bật khi Luna build. Luna dịch bằng Bridge, chỉ hỗ trợ **C# 7.0**.
- **DOTween 1.2.765** (project) vs **1.2.705** (Luna) → LP1027 chỉ là cảnh báo (Severity 0). Luna tự thay bằng bản 705 của nó. Các API đang dùng đều có trong typemap.
- **Đọc lỗi build:**
  - `<project>/LunaTemp/luna.log`
  - `<project>/LunaTemp/diagnostics-*.json`: có đủ mọi lỗi, giao diện Luna cắt bớt chữ.
  - `Severity: 1` = lỗi chặn build.
- **Máy cần .NET Framework 4.7 Developer Pack** (MSB3644). User đã cài, lỗi này đã hết.

**API Unity 6 mà Luna chưa có** (đã vá bằng `#if UNITY_LUNA`, dùng lại khi làm project mới):

| File | Vá |
|---|---|
| `CW/Shared/Common/Required/Scripts/CwHelper.cs` | `#if UNITY_LUNA #undef CW_HAS_NEW_FIND` (FindAnyObjectByType/FindObjectsByType); bỏ stack `Random.State` trong Begin/EndSeed |
| `CW/Shared/Common/Extras/Scripts/CwRenderTextureManager.cs` | `GetTemporary(desc)` → `GetTemporary(w,h,depth,colorFormat)`; bỏ đoạn sửa useMipMap |
| `CFXR_Effect.cs` | `&& !UNITY_LUNA` cho đoạn `GraphicsSettings.lightsUseLinearIntensity` |
| `CFXR_Effect.CameraShake.cs` | field `enabled` (từ khoá Luna dành riêng, LP3005) → `shakeEnabled` + `[FormerlySerializedAs("enabled")]`, sửa 4 chỗ dùng |
| Xoá | `LeanTouchSimulator.cs` (OnGUI, LP3009); `CFXR_ParticleText.cs` + `CFXR_ParticleTextFontAsset.cs` (ParticleSystem.customData/SetSprite) |
| Font | TMP Dynamic không được hỗ trợ (LP1030) → bake Static ASCII 32–126 (`PlaFontTools`), đặt Fredoka làm font mặc định của TMP Settings, xoá LiberationSans |

## 3. Project `G:\Project Unity\HeroWar_PLA1` (bản thử, đang lỗi, user sẽ tạo project mới)

Tạo bằng `unity projects create` với template Universal 2D, sau đó **đổi sang URP-Mobie / Universal Renderer**: chép từ Hero Tower, giữ GUID, bỏ EPO Feature. Đã `git init -b main` nhưng **chưa commit**. `.gitignore` lấy từ Hero Tower, thêm `/LunaTemp/`.

**Những thứ đã có, dùng lại hoặc tham khảo được:**
- `Tools/copy_deps.py`: chép asset từ Hero Tower kèm **toàn bộ dependency theo GUID** (giữ `.meta`).
  - Cách dùng: `python -I copy_deps.py <src> <dst> <Assets/...> [...] [--dry]`.
- `Assets/_PLA/Scripts/Test/LunaFeatureTest.cs` (namespace `HeroTower.PLA`): scene test gồm
  - Spine skin combo, LeanTouch `OnFingerTap` (bỏ qua khi `IsOverGui`)
  - chuỗi Coroutine: DOMove → attack → VFX → Cinemachine Impulse → hurt/die
  - TMP, nút DOWNLOAD luôn hiện, CTA "NEXT BOSS", cả hai gọi `InstallFullGame`
  - `LifeCycle.GameStarted/GameEnded`
- `Assets/_PLA/Scripts/Editor/LunaTestSceneBuilder.cs`: menu **PLA/Build Luna Test Scene** → `Assets/_PLA/Scenes/LunaTest.unity`. Helper để `internal`.
- `Assets/_PLA/Scripts/Editor/LunaBisectSceneBuilder.cs`: menu **PLA/Build Bisect Scenes** → `Scenes/Bisect/Test_{Empty,Spine,VFX,Cinemachine}`.
- `Assets/_PLA/Scripts/Editor/PlaFontTools.cs`: menu **PLA/Bake Static Font (ASCII)**.
- Asset đã chép từ Hero Tower: hero + boss demon Spine, `CFXR Magic Poof.prefab` + shader CFXR, Fredoka SDF, TMP Resources/Shaders, DOTween + DOTweenSettings, LeanTouch/LeanCommon/CW Shared (không lấy Examples).
- Trong Editor (trước khi chuyển Spine), chuỗi test đã chạy hết khi user tap thật: log ra `GameEnded` và `InstallFullGame` ×6.

## 4. Lịch sử lỗi build Luna (để không lặp lại)

1. **LP3016 MSBuild**: thiếu .NET 4.7 Developer Pack → user cài → hết.
2. **Lỗi C#**:
   - Spine 4.2 không được Luna thấy → chuyển spine-csharp, spine-unity, urp-shaders vào `Assets/Spine` (giữ GUID, gỡ package khỏi manifest). Sửa include `Packages/com.esotericsoftware.spine.*` → `Assets/Spine/...` (16 file).
   - Vá các API ở bảng mục 2.
   - Unity compile sạch, 59 shader Spine không lỗi.
3. **"Startup scene is not set or is excluded"**:
   - `luna.json` → `unity.assets.excludes` / `unity.scripts.excludes` bị thêm hàng trăm mục. Có thể do bấm Force Exclude hoặc Exclude trong bảng lỗi của Luna.
   - Luna **khôi phục cấu hình từ `LunaTemp/luna-cache.json`** → phải dọn **cả hai** file, và **đóng cửa sổ Luna trước khi sửa**. Đóng bằng eval: đóng mọi `EditorWindow` có type bắt đầu bằng `"Luna"`.
   - Chỉ giữ các pattern mặc định `**/…` và `Stubs/…`.
4. **LP1025 NullReferenceException ở bước "Exporting assets from Unity"** → **CHƯA GIẢI QUYẾT**, là lý do làm project mới.
   - Đọc IL của `EditorScripts.dll` (Luna) cho thấy: hàm nhận `(ShaderWrapper{Shader,int,int,…}, SerializedObject)` crash ở `SerializedObject.FindProperty` (offset 6) → **SerializedObject bị null**.
   - SerializedObject này lấy từ `Dictionary<shaderInstanceID, SerializedObject>` mà Luna dựng từ danh sách shader nó thu thập được (class bị làm rối tên `⁒`, có hàm `(Shader, Scene)` gọi `LunaSVC.GetParsedShader`).
   - Đã thử, **không hết lỗi**:
     - dọn exclude
     - xoá config object `com.unity.input.settings.actions` bị null
     - sửa đường dẫn shader cũ trong `SVC_Luna._modifiedShaders`
     - xoá `SVC_Luna.asset` (Luna tạo lại bản rỗng)
   - **Scene rỗng (Test_Empty) cũng lỗi** → lỗi ở cấp project.
   - Đối chiếu thời điểm: lần build **15:30 vẫn qua bước export**, khi đó Spine còn ở Packages. Mọi lần lỗi đều xảy ra **sau khi chuyển Spine (≈60 shader) vào Assets** → **nghi phạm số 1: shader Spine trong Assets**, nhất là các shader 2D/Sprite/Lit không dùng.
   - Cách soi IL: dùng `unity command eval_file --file Temp/x.cs`. File `.cs` viết bằng tool Write, vì Bash làm hỏng dấu `\`.

## 5. Unity CLI (thay cho MCP)

- Project cần package `com.unity.pipeline` (0.8.0-exp.1).
- Luôn thêm `< /dev/null` vào cuối lệnh CLI.
- Các lệnh hay dùng:
  - `unity status --until-ready --project-path <p>`
  - `unity command eval --code '...' --result-only`
  - `unity command eval_file --file <rel>`
  - `cd <p> && unity recompile`
  - `unity open <p>` / `unity close <p> [--force]` (chỉ dùng `--force` khi scene không dirty)
  - `console`, `console_status`, `clear_console`
  - `editor_play`, `editor_stop`
  - `capture_game_view --save_path Temp/x.png` (lưu trong project → nhớ xoá)
  - `wait_for --condition '{"member":"...","op":"greaterThan","value":N}'`
  - `package_add --identifier`
- Editor không được focus → main thread chậm, play mode chỉ ~4fps, `package_add` có thể quá thời gian chờ. Vì vậy:
  - Sửa `manifest.json` trực tiếp rồi mở lại Editor.
  - Để user tap test thật, không gọi coroutine qua reflection (gọi kiểu đó DOTween báo NRE).

## 6. Bước tiếp theo (project mới do user tự tạo, mình setup)

Làm theo kiểu vừa thêm vừa kiểm tra, **build Luna sau mỗi bước**:
1. Project URP trống (URP-Mobie + Universal Renderer như Hero Tower) + Luna 7.2.0 (đặt trong `Packages/` của project) + scene camera và 1 Image UI → build.
2. TMP + Fredoka Static + DOTween → build.
3. Spine runtime trong Assets, **chỉ giữ shader `Spine/Skeleton` URP (+ include cần thiết)**, không chép cả bộ shader → build.
4. Hero/boss + LunaFeatureTest → build.
5. LeanTouch (đã vá) + Cinemachine → build.
6. VFX CFXR (đã vá) → build.

Ngay từ đầu: không cài Input System/Timeline, legacy Input, chỉ chép asset thật sự dùng. Sau khi build qua: test trên trình duyệt (tween, Spine, tap), đo dung lượng, tối ưu texture < 5MB, rồi mới làm gameplay PLA1 theo kịch bản.

Project cũ `HeroWar_PLA1`: giữ lại để tham khảo/chép script. User chưa quyết đổi tên hay xoá.
