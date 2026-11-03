# PLA Summary 5: Tối ưu dung lượng + hiệu năng PLA1 (2026-11-02)

Đọc file này trước, sau đó `PLA_Summary_4.md` (luồng PLA1, debug Luna) và `PLA_Summary_2.md` (Luna gotchas nền tảng).

## 0. Quy tắc làm việc (giữ nguyên)

- Tiếng Việt, xưng "mình", gọi user "bạn". Đọc code/asset thật trước khi đề xuất, sửa đúng chỗ, không commit (`HeroWar_PLA1` chưa có git).
- Unity MCP không chạy → Unity CLI (`unity command eval/eval_file/recompile/console status`, luôn thêm `< /dev/null`).
- User tự build Luna (Ctrl+E). Mình đo build bằng trình duyệt trong app (mục 4).

## 1. Kết quả

| | Trước | Sau |
|---|---|---|
| Asset (stats.json) | 2.69MB | ~2.0MB (chưa tính đợt resize texture + bỏ nền cuối chat) |
| Playable (user báo) | ~3.0MB+ | 2.94MB ở đợt 1; build cuối chưa đo |
| Shader / variant / GPU program | 18 / 80 / 44 | 13 / 48 / 27 |
| Struct copy (rác) mỗi frame | ~1.200 | ~80 |
| Giật > 12ms | 40–60ms mỗi vài giây (GC) | gần như không còn |
| Điểm playground | Fair lúc có lúc không | Good (ước tính 37–56 FPS ở mọi đoạn) |

## 2. Thay đổi (file trong `G:\Project Unity\HeroWar_PLA1`)

**Dung lượng**
- Bỏ VFX đánh của quái (`PlaEnemy.attackVfx`, `PlaEnemy.PlayAttack` chỉ còn anim fight). Xoá scene `PLA_Main`, `PLA_VfxTest` + `PlaVfxTester`, `PlaVfxTestSceneBuilder`.
- Bỏ skybox (menu `PLA/Remove Skybox`, `Create PLA1 Scene` tự gọi). Bỏ prefab nền (builder chỉ giữ màu nền camera).
- Font: `PLA/Bake Static Fonts` bake đúng ký tự có trong TMP text của scene (Nunito static 41 ký tự), TMP Settings trỏ Nunito, bỏ LiberationSans/EmojiOne. Đổi chữ → chạy lại menu.
- Gỡ package Cinemachine.
- **Texture VFX resize thẳng file PNG gốc** (24 file, 128px cho noise/glow/smoke, 256px cho crater/crack/slash/confetti); bản gốc backup ở `%TEMP%\pla_tex_backup`. Texture loại Sprite (Lana Circle*, GlowUI1, circle_blurred) không resize file vì sẽ đổi kích thước sprite.
- `Tools/luna_overrides.py`: ghi override texture + tắt physics3d vào `luna.json` + `LunaTemp/luna-cache.json`.

**Shader**
- `Spine-Skeleton-URP.shader`: bỏ pass ShadowCaster + DepthOnly, `FallBack Off` (fallback kéo theo URP/Unlit).
- `TMP_SDF.shader`: `UNITY_UI_CLIP_RECT`/`UNITY_UI_ALPHACLIP` đổi `multi_compile` → `shader_feature` (không dùng RectMask2D).
- Circles_AB, Circles_Additive, Shafts: `Mobile/Particles/*` → `PLA/Particles/Blend` (`_Emission 1`, `_SrcBlend 5`, `_DstBlend 1/10`, cùng công thức).
- Bỏ component SpriteMask trong prefab `Sword Slash A -*` (`PlaSpriteMaskDriver` chỉ cần Transform của object Mask; re-run `Bake Sprite Mask Clips` sẽ cảnh báo bỏ qua, driver giữ dữ liệu cũ).

**Hiệu năng (Spine chiếm >50% frame)**
- `MeshGenerator.cs`: gán từng field (`SetColor32`, vertex thừa) thay vì copy struct — Bridge cấp phát object mới mỗi lần gán struct → GC 40–60ms.
- `MeshRendererBuffers.GetNextMesh` + `SkeletonRenderer` (`#if UNITY_LUNA`): single buffer, chỉ gán `sharedMesh` khi đổi.
- `PlaSpineCuller` (trên Main Camera, builder `EnsureSpineCuller` / menu `PLA/Setup Spine Culler`): skeleton ngoài khung camera (lề 8) → Spine `OnBecameInvisible` với `OnlyEventTimelines` (vẫn chạy thời gian + event), vào khung → `OnBecameVisible`. Luna không có OnBecameVisible/Invisible.
- Không làm (có lý do): DOTween recycle (tham chiếu `_moveTween`/`_punch` sẽ kill nhầm), tắt physics Spine (mất rung tóc/áo), dynamic batching Luna (62→41 draw call, ảnh giống hệt nhưng CPU render +60%).

## 3. Lỗi Luna mới tìm ra

| Lỗi | Xử lý |
|---|---|
| **Cửa sổ Luna ghi đè `luna.json`** bằng cấu hình trong bộ nhớ khi build (mất texture override, physics3d bị force lại) | Đóng cửa sổ Luna → `python -I Tools/luna_overrides.py` → mở lại → build. Cái gì quan trọng thì làm thẳng trên asset (resize PNG) |
| Mỗi lần gán struct (Vector3/Color32...) trong C# = 1 object JS | Gán từng field vào phần tử mảng có sẵn |
| Luna `Mesh.vertices/uv/colors32` setter mỗi lần upload lại cả vertex buffer | Không sửa được phía game, chỉ giảm số mesh cập nhật (culler) |
| Shader `FallBack` kéo thêm shader vào build | `FallBack Off` cho shader tự quản |
| `multi_compile` xuất mọi tổ hợp keyword | `shader_feature` khi keyword không bật lúc chạy |

## 4. Cách đo (đã dùng)

- Điểm playground = mỗi 2 giây: `FPS ước tính = 1000 / (frame.total trung bình × 3ms / benchmark loadSkyboxMesh)`; <15 Poor, 15–30 Fair, ≥30 Good. Cảnh báo khi RAM (heap JS trung bình) > 128MB, frame > 16ms, CPU > 75%. Hệ số benchmark dao động 6–12× trên máy này.
- Serve `LunaTemp/stage4/develop` (port 8765), mở `index.html` (playground) trong browser pane; pane ẩn → rAF bị throttle → tick tay `app.tick(ts,null)` có busy-wait 16.6ms để giống thời gian thật, đọc `app.counters.detailedBreakdown.timings`.
- Shader: `pc.UnityShader.generateReport()`; số GPU program = `app.graphicsDevice.shaders.length`.
- Tìm rác: bọc `UnityEngine.Color32/Vector3.prototype.$clone` và lấy `new Error().stack`.
- Dung lượng asset: `LunaTemp/stage3/stats.json`; kích thước ảnh thật: header PNG trong `stage4/develop/assets/bundles/-1`.

## 5. Còn lại / tiếp theo

1. User build lại (đã bỏ nền + resize texture) → đo lại dung lượng playable thật trên Playworks.
2. physics3d: user tự bỏ tick trong cửa sổ Luna (scene không có collider/particle collision).
3. RAM heap vẫn lên ~130–200MB trước khi Chrome PC dọn rác (phần lớn rác của engine Luna). Nếu cần giảm tiếp: Luna Runtime Analysis để cắt code (phải chơi hết mọi nhánh trước khi build).
4. Atlas hero 2048 bị Luna thu về 512 (mặc định) — nếu thấy mờ thì nâng riêng hero lên 1024.
5. PLA2/PLA3: dùng lại toàn bộ tối ưu trên (culler, Spine patch, shader, font bake, resize texture).
