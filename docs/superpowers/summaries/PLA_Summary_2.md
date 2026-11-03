# PLA Summary 2: Dựng project PLA1 mới + Spine + VFX trên Luna

Session 2026-10-29 → 2026-10-30. Tiếp nối `PLA_Summary_1.md`. Yêu cầu và kịch bản ở `docs/superpowers/pla/PLA_Requirements.md`.

## 0. Quy tắc làm việc (giữ nguyên)

- Tiếng Việt, xưng "mình", gọi user "bạn".
- Đọc code thật trước khi đề xuất. Chỗ nào chưa chắc thì hỏi. Sửa đúng chỗ.
- Không `git commit` (project PLA1 hiện **chưa có git**). Cuối việc báo danh sách file.
- Unity MCP không chạy → dùng **Unity CLI** (mục 6).
- User tự bấm build Luna (Ctrl+E). Khi build lỗi, đọc `LunaTemp/diagnostics-*.json` (lấy các mục `Severity: 1`).
- **Ưu tiên tiếp theo của user: làm bản PLA chạy được trước.** VFX lỗi để sau; có thể sửa hoặc thay bằng VFX khác.

## 1. Project `G:\Project Unity\HeroWar_PLA1` (tạo lại từ đầu, chạy Luna ổn)

User đã xoá project cũ và tạo lại cùng tên (template Universal 3D). Các script hỗ trợ cũ (`copy_deps.py`, `LunaFeatureTest`, scene builder, `PlaFontTools`) **đã mất** cùng project cũ. `copy_deps.py` đã được viết lại; những cái khác chưa.

Cài đặt hiện tại:

| Mục | Trạng thái |
|---|---|
| Unity | 6000.0.73f1, Gamma |
| Package | Đã gỡ inputsystem, timeline, visualscripting, ai.*, navigation, collab, multiplayer.center. Legacy Input (`activeInputHandler: 0`). |
| Luna 7.2.0 | Chép **nguyên bộ** vào `G:\Project Unity\_Luna\7.2.0` (dùng chung cho 3 project). Manifest: `"com.unity.playworks.upp": "file:../../_Luna/7.2.0/scripts"`. **Không** tách riêng `scripts` vào `Packages/`, vì Luna tìm `pipeline/tools/engine` nằm cạnh nó. |
| URP | `URP-Mobie` + `URP-Mobie-Renderer` chép từ Hero (giữ GUID), **renderer không có feature nào** (đã bỏ EPO). Depth Texture tắt. |
| DOTween | Bản Free 1.2.765 (`Assets/Plugins/Demigiant/DOTween` + `Resources/DOTweenSettings.asset`), bỏ Pro/DemiLib/module EPOOutline. Khi build, Luna tự thay bằng bản 1.2.705 đã dịch sang JS (LP1027 chỉ là cảnh báo). |
| Cinemachine | **2.10.7**. Luna chỉ nhận dòng 2.x, không nhận 3.x. |
| LeanTouch | `Assets/Plugins/CW` (LeanTouch, LeanCommon, CW Shared), bỏ Examples. Đã vá (mục 3). |
| Spine 4.2 | Mã nguồn đặt trong `Assets/Spine/{spine-csharp, spine-unity, urp-shaders}`, **chỉ giữ 6 shader**. Đã vá (mục 3). |
| Model Spine | Toàn bộ `Assets/_Game/Model_Spine` (34 skeleton), **giữ đúng đường dẫn như Hero**. |
| VFX | 75 prefab VFX Hero đang dùng (mục 4), kèm Hovl/CFXR/ETFX/Lana. |
| TMP + font | **Chưa làm** (bước 2 của kế hoạch cũ bị bỏ qua). Khi cần: bake font Static ASCII, Fredoka làm font mặc định. |
| Scene | `Assets/_PLA/Scenes/PLA_Main.unity` (user đang dùng: boss demon + outline, demon_lv2, LeanTouch, TestTouch, Cinemachine vcam), `PLA_VfxTest.unity` (test VFX). **luna.json đang trỏ `PLA_VfxTest`** → nhớ đổi về scene gameplay trong cửa sổ Luna. |

## 2. Những điều về Luna đã xác minh (quan trọng, đọc trước khi code)

**C# và API Unity (Luna dịch C# sang JS bằng Bridge, C# 7.0):**
- Không có: `FindAnyObjectByType/FindObjectsByType`, overload `FindObjectOfType<T>(bool)`, `Random.State`, `RenderTexture.GetTemporary(desc)`, `Collider2D.compositeOperation`, `UnityEngine.Pool.ListPool`, `TextAsset.GetData`, `Rigidbody2D.linearVelocity`, `AnimationCurve.Constant`, `ParticleSystem.Clear(bool)`, `GetParticles(arr, size)`, `RenderPipelineManager.begin/endCameraRendering` (chỉ cảnh báo "unsupported API").
- **`AnimationCurve.Evaluate` không chạy** (AnimationCurve của Luna là kiểu khác) → bake thành mảng mẫu rồi nội suy.
- **`material.SetVector/SetFloat(int id, …)` không gán vào shader** (`Shader.PropertyToID` chỉ trả về một số đếm) → **luôn dùng tên property** (string).
- **`renderer.material` tạo bản sao mất hết float/texture của asset** → dùng `sharedMaterial` (hoặc chấp nhận đặt lại toàn bộ property).
- `material.GetFloat/GetTexture` không đọc được giá trị nạp từ asset (trả 0/null), đừng dùng để debug.
- `enabled` là tên dành riêng (LP3005) → không đặt tên field như vậy.
- Không hỗ trợ: Shader Graph, Timeline, OnGUI, TMP Dynamic font.

**Shader / render:**
- Luna **chỉ xuất biến thể shader ứng với keyword đang bật trên material asset lúc build**. Bật keyword lúc runtime mà asset không có thì shader rơi về biến thể khác.
- Nén texture `quantSize` (mặc định của Luna: tối đa 512, quality 65) **tô pixel alpha = 0 thành màu (71,112,76)**. Với texture PMA (Spine), màu đó bị cộng lên màn hình (ô vuông xanh). Đã vá trong shader Spine (mục 3).
- Muốn đổi max size/compression thì đặt trong **cửa sổ Luna > Textures**, không phải Import Settings của Unity.
- Particle của Luna **không có Custom Data / Custom Vertex Streams** (có shape Arc Loop, orbital, texture sheet, `GetParticles`, `remainingLifetime`).

**Debug bản build trên trình duyệt** (rất hữu ích):
- Serve thư mục `LunaTemp/stage4/develop` bằng `python -I -m http.server 8765 --bind 127.0.0.1`, mở `http://127.0.0.1:8765/index.html` trong khung trình duyệt của app.
- Game nằm trong iframe: `w = document.querySelector('iframe').contentWindow`; truy cập được `w.UnityEngine`, `w.Spine`, `w.HeroTower.PLA.*` (ví dụ `w.UnityEngine.Object.FindObjectOfType(...)`).
- Texture thật được tải về: `assets/bundles/-1/<id>.png`. Material/shader trong `bundles/-1/bundle.json`, GLSL trong `assets/shaders.json` (chương trình "stub" là shader dịch hỏng).
- Khi khung trình duyệt bị ẩn, game không chạy. Có thể tự gọi frame bằng `pc.app.tick(ts, null)` và đọc pixel bằng `gl.readPixels` ngay sau đó. **Ảnh chụp màn hình lúc khung ẩn có thể là frame cũ.**

## 3. Các bản vá trong project PLA (đánh dấu `// PLA` hoặc `#if UNITY_LUNA`)

| File | Vá |
|---|---|
| `Plugins/CW/Shared/Common/Required/Scripts/CwHelper.cs` | `#undef CW_HAS_NEW_FIND` khi Luna; nhánh `FindObjectOfType<T>()` không tham số; bỏ stack `Random.State`; bọc `RenderPipelineManager` camera events |
| `Plugins/CW/Shared/Common/Extras/Scripts/CwRenderTextureManager.cs` | `GetTemporary(w,h,depth,format)` khi Luna |
| `Plugins/CW/LeanTouch/Extras/Scripts/LeanTouchSimulator.cs` | Đã xoá (OnGUI) |
| Spine `BoundingBoxFollower(Graphic).cs`, `SkeletonSubmeshGraphic.cs`, `SkeletonDataAsset.cs`, `SkeletonDataCompatibility.cs`, `SkeletonRootMotionBase.cs`, `SkeletonUtility.cs` | Thêm `&& !UNITY_LUNA` vào define phiên bản Unity → dùng API cũ |
| Spine `Spine-Skeleton-ForwardPass-URP.hlsl`, `Spine-Skeleton.shader`, `Spine-SkeletonGraphic-NormalPass.cginc` | Texture PMA: `texColor.rgb = min(texColor.rgb, texColor.aaa)` (chống ô xanh do Luna quantSize) |
| Spine include | Đổi đường dẫn `Packages/com.esotericsoftware.spine...` → `Assets/Spine/...` |
| CFXR `CFXR_Effect.cs` | `lightsUseLinearIntensity` → `!UNITY_LUNA`; `cameraShake.enabled` → `shakeEnabled` |
| CFXR `CFXR_Effect.CameraShake.cs` | Field `shakeEnabled` + `[FormerlySerializedAs("enabled")]` |
| CFXR `CFXR Particle Ubershader.cfxrshader` + `CFXR_PASSES.cginc` | Keyword `_CFXR_LUNA_CUSTOM` + `_LunaCustom1`: lấy custom data từ material thay vì vertex stream |

## 4. VFX

**Đã chép** (dùng `Tools/copy_deps.py`, theo tham chiếu GUID thật của Hero), 75 prefab: player (PowerUp, BloodPool, Magic Poof, 2 effect Lana), vũ khí Sword 1–3/God (Slash A/B, Crater, Flash, Shafts), Bow 1–3, tay không, đòn đánh quái (Goblin/Demon/Skeleton, Punch, gai Skeleton), vệt chém 3 boss (CFXR4), quái bắn xa (LightGlow, FireBall Hit, Flamethrower Red, BulletFat, Meteor, Zzz), bom (CFXR Explosion 2), lửa map, Touch, Confetti WinUI, aura vũ khí/giáp.
**Đã bỏ** theo yêu cầu: door, rương/EndRoom/RewardRoom, trap trừ boom, Debuff, Heal, gate/phase, relic, booster DivineSword, cutscene hết giờ, popup ads.

**Đổi shader Hovl** (Luna không chạy Shader Graph, không có custom data), menu `PLA/Convert Hovl Materials` → shader viết tay nhẹ trong `Assets/_PLA/Shaders/`:
`PLA/Particles/Blend` (HS_Blend_CG, BlendDistort, TwoSides, LinePath), `PLA/Particles/SwordSlash`, `PLA/Particles/DissolveNoise`, `PLA/Particles/Simple` (HS_Explosion + bật Texture Sheet 8×8, SmoothSmoke, Lightning). Mất: dissolve/hiện dần theo custom data, fresnel, méo màn hình, soft depth.

**Vệt chém CFXR4** (cần Custom1 để "quét"): `Assets/_PLA/Scripts/Vfx/PlaCustomDataDriver.cs` tính Custom1 theo tuổi particle (16 mẫu bake sẵn) → `_LunaCustom1` (đặt bằng tên, dùng `sharedMaterial` khi Luna). Menu `PLA/Bake Custom Data Drivers` gắn driver (29 system), bật keyword trên material asset. Chạy đúng trong Editor. **Trên Luna chưa xác nhận** bản cuối (sau khi sửa SetVector bằng tên + sharedMaterial).

**Scene test VFX**: menu `PLA/Build VFX Test Scene` → `PLA_VfxTest.unity` + `Assets/_PLA/Scripts/Test/PlaVfxTester.cs` (PREV/REPLAY/AUTO/NEXT/ZOOM 30-12-5, hiện FPS, số particle, peak).

**Outline boss**: bỏ EPO (không chạy được trên Luna). Dùng shader Spine `Skeleton-OutlineOnly-URP` qua `Assets/_PLA/Scripts/RenderExistingMesh.cs` (chép từ Hero) trên object con `Outline` của boss demon. Viền mỏng/không đều vì mesh Spine cắt sát hình (đã biết, chấp nhận).

**VFX còn lỗi (để sau, có thể thay VFX khác):**
1. Effect CFXR có soft particle (`_FADING_ON`): Explosion 2, Smoke Poof, LightGlow, Fire → **không hiện trong Editor** (không có depth texture), Luna vẫn hiện. Cách sửa đã kiểm chứng: tắt `_FADING_ON` trên material.
2. Vệt chém CFXR4 trên Luna: đã sửa 2 lỗi, cần build lại để xác nhận. Lớp khói từng trông lệch so với vệt chém (Luna hỗ trợ Arc Loop/orbital; có thể do vệt chém chưa quét đúng).
3. Vệt chém Hovl (Sword Slash A/B): **ParticleSystemRenderer không vẽ gì trong Editor** (thử shader trắng, mesh Cube, tắt instancing, ít stream đều 0; MeshRenderer thường thì hiện). Luna vẫn hiện. Chưa rõ nguyên nhân.
4. Hovl Sword Slash/Crater/Shafts bản Luna hiện nguyên vệt (mất hiện dần). Có thể dùng `PlaCustomDataDriver` cho shader PLA nếu cần.
5. Texture boss vẫn bị Luna thu về 512 (mờ). Cần đặt override trong cửa sổ Luna.
6. Giật animation boss: chưa đo được (Spine 4.2 có physics constraint ở tóc/cánh).

## 5. Công cụ đã có

| Công cụ | Dùng |
|---|---|
| `HeroWar_PLA1/Tools/copy_deps.py` | `python -I copy_deps.py "<Hero Tower>" HeroWar_PLA1 <Assets/...>... [--dry] [--skip Assets/Spine/]`: chép asset + dependency theo GUID, không ghi đè file đã có |
| Menu `PLA/Convert Hovl Materials` | Đổi material Hovl sang shader PLA (chạy lại khi chép thêm VFX Hovl) |
| Menu `PLA/Bake Custom Data Drivers` | Gắn/bake driver custom data cho particle dùng CFXR Ubershader (chạy lại khi thêm CFXR) |
| Menu `PLA/Build VFX Test Scene` | Dựng lại scene test VFX |

## 6. Unity CLI (tên lệnh đã đổi so với summary 1)

- Luôn thêm `< /dev/null`. Project path: `cd "/g/Project Unity/HeroWar_PLA1"`.
- `unity status --until-ready --project-path .`, `unity recompile`, `unity close/open <path>`.
- `unity command eval --code '...' --result-only` (thân hàm, có `return`).
- `unity command eval_file --file Temp/x.cs` (**chỉ phần thân hàm**, không có using/class; dùng tên kiểu đầy đủ).
- `unity command console status` / `console clear`.
- `unity command editor.playmode start|stop`.
- `unity command capture game_view --save_path Temp/x.png` → file nằm ở `Assets/Temp/` → nhớ xoá (`AssetDatabase.DeleteAsset("Assets/Temp")`).
- Không dùng `AssetDatabase.Refresh(ForceUpdate)` (import lại cả project).
- Console có dòng đỏ "Unsupported platform WebGL1: Hidden/InternalErrorShader" là do cửa sổ Luna, bỏ qua.

## 7. Bước tiếp theo (ưu tiên)

1. **Làm bản PLA1 chạy được** theo kịch bản (mở đầu quái gào, bàn tay "Tap to defeat monster", hero lao tới đánh, thắng → popup "Next boss" → store). Viết controller PLA gọn (Coroutine, DOTween, LeanTouch, Spine), gọi `Luna.Unity.Playable.InstallFullGame()` và `LifeCycle.GameStarted/GameEnded`. Nút Download luôn hiện, 5s không tương tác hiện bàn tay.
2. Cần TMP + font Static cho text (popup, hướng dẫn).
3. Đổi scene khởi động của Luna về scene gameplay.
4. Sau đó: đo dung lượng (< 5MB), override texture trong Luna, sửa/thay VFX lỗi, rồi nhân bản sang PLA2/PLA3.
