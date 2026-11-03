# PLA Summary 4: Tổng kết chat PLA1 (2026-10-30 → 2026-11-02)

Đọc file này trước. Chi tiết kỹ thuật từng bước nằm trong `PLA_Summary_3.md` (mục 2–4e); Luna gotchas nền tảng trong `PLA_Summary_2.md`.

## 0. Quy tắc làm việc (giữ nguyên)

- Tiếng Việt, xưng "mình", gọi user "bạn". Đọc code/asset thật trước khi đề xuất, chỗ chưa chắc thì hỏi. Sửa đúng chỗ.
- Không `git commit` (project `G:\Project Unity\HeroWar_PLA1` chưa có git). Cuối việc báo danh sách file.
- Unity MCP không chạy → dùng **Unity CLI** (`unity command eval/eval_file/console/recompile`, xem Summary 2 §6).
- **Unity Editor bị throttle khi không focus**: Play mode đứng, capture camera/UI bị cũ → không test Play/ảnh Editor được trừ khi user focus Unity.
- User tự build Luna (Ctrl+E). Mình kiểm tra build bằng trình duyệt trong app (mục 3).

## 1. Trạng thái hiện tại

**Scene `Assets/_PLA/PLA1/Scenes/PLA1_Game.unity` chạy được trọn luồng trên Luna** (đã xác nhận bằng tick tay trên build): intro boss gầm → "Tap to defeat monster" + bàn tay → Goblin 2 → Goblin 3 → Goblin 7 → nhặt Sword +25 (đổi vũ khí) → boss MiniBoss_Goblin_3 (35) → dance + confetti → popup VICTORY / NEXT BOSS → store.

Level: Hero `Assets/_Game/Data/Configs/Test/Level_3_Test.asset` + `MapGraph_Layout_3_Test` + `Map_Level3_Test.prefab`, export:
```
cd "/g/Project Unity/HeroWar_PLA1/Tools" && python -I export_level.py "/g/Project Unity/Hero Tower" "Assets/_Game/Data/Configs/Test/Level_3_Test.asset" "../Assets/_PLA/Data/Level_3_Test.json" --map "Assets/_Game/Data/Configs/Test/Map_Level3_Test.prefab"
```
rồi Unity menu `PLA/Build Level From Json` (mặc định lấy Level_3_Test.json). Prefab mới thì chép bằng `copy_deps.py ... --no-scripts --skip ...` (lệnh đầy đủ Summary 3 §2).

Đã có: nền theme (BackgroundTheme1 + màu trời), camera follow hero khi đi + khung hero/mục tiêu (SmoothDamp, không DOTween), GroundRing node đi tới được, Dot đường đi (pool), item (Buff/DeBuff/Multiplier + đổi vũ khí), boss roar + RoarSpine theo event `roar_start/roar_end`, điểm dừng port đúng Hero (`bossStopOffsetScale` 0.75), motion Stop + death launch (Jump/Crush) như Hero, 8 âm thanh (~0.2MB, `PlaAudio`), font static (menu `PLA/Bake Static Fonts`).

## 2. Lỗi Luna đã tìm ra trong chat này (quan trọng cho PLA2/3)

| Lỗi | Nguyên nhân (đã xác minh) | Cách xử lý |
|---|---|---|
| Flow dừng sau trận, camera không lia | Coroutine lồng nhiều tầng: tầng ngoài không chạy tiếp | `PlaCoroutine.Flatten` (stack tự chạy IEnumerator), không yield handle `Coroutine`, flow dùng callback (`PlaBattle.StartFight(node, onDone)`) |
| Mất nền | Nền do LevelBackgroundController load theo MapTypeVisualConfig, không trong map prefab | export ghi `background`, builder đặt prefab + màu camera |
| Mask vệt chém (Hovl) mất | Luna không có Custom Data / Custom Vertex Streams | shader `PLA/Particles/SwordSlash` có lại công thức quét/dissolve; `PlaCustomDataDriver` bake Custom1 theo tuổi, bật `_LunaCustomOn` chỉ trên Luna (Editor đọc vertex stream thật) |
| Sprite Mask không cắt particle | Luna chỉ áp `maskInteraction` cho SpriteRenderer | `PlaSpriteMaskClip.hlsl` + `PlaSpriteMaskDriver` + menu `PLA/Bake Sprite Mask Clips` (texture mask gán sẵn lên material; mask đặc → `solidRect`) |
| Vệt chém bị ngược | Luna `transform_vertex` nhân `system_scale` trước khi xoay particle (Unity xoay trước) → scale âm lật sai trục | `PlaParticleMirror.Fix(go)` sau khi spawn VFX: hệ Mesh có 1 trục scale âm → đổi dấu rotation 2 trục kia. **Luna MinMaxCurve Constant bỏ qua multiplier** → đổi dấu chính `constant` |
| GetVector/GetFloat trả 0 | Luna không đọc lại được giá trị material | đọc `meshInstance.material.parameters` qua JS |
| Shader hồng | include dùng uniform trước khi khai báo | uniform của include khai báo ngoài CBUFFER |

## 3. Cách debug build Luna (đã dùng nhiều)

1. Serve: `cd "/g/Project Unity/HeroWar_PLA1/LunaTemp/stage4/develop" && python -I -m http.server 8765 --bind 127.0.0.1` (chạy nền), mở `http://127.0.0.1:8765/iframe.html` trong browser pane, `resize_window` 450×800.
2. Tab bị throttle → tick tay: `__app = pc.Application.getApplication(); __app.tick(ts, null)` (ts += 1000/60).
3. Gọi thẳng code C# đã dịch: `HeroTower.PLA.*`, field private đọc được (`flow._inputOpen`), `UnityEngine.Object.FindObjectOfType(...)`, `Instantiate$4(prefab)`; có thể override hàm static để thử bản sửa trước khi build (`HeroTower.PLA.PlaParticleMirror.Fix = function(root){...}`).
4. Chụp ảnh khi tool screenshot timeout: chạy `scratchpad/shot_server.py` (port 8766, nhận POST data URL → PNG), trong trang `canvas.toDataURL()` ngay sau `tick` rồi `fetch` POST. Script cần viết lại nếu scratchpad bị xoá (~35 dòng, BaseHTTPRequestHandler + CORS).
5. Script tự chơi tới đòn kiếm: chờ `_inputOpen`, `F.HandleTap(L.FindNode("Node_2").Center)` lần lượt Node_2..Node_6.

## 4. Việc còn dở / tiếp theo

1. **User build lại Luna và xác nhận**: vệt chém không còn ngược (bản sửa `Negate` theo mode), Sprite Mask cắt đúng, âm thanh, khoảng đứng boss.
2. **Link store**: điền link App Store / Google Play trên Luna Playworks (khuyên dùng) hoặc 2 ô `iosStoreLink` / `androidStoreLink` trên `PlaUi` (object `UI`). Không nằm trong luna.json. User chưa gửi link.
3. **Dung lượng < 3MB** (user chốt 3MB): chưa đo được playable thật (develop build có playground). Ứng viên cắt: gỡ package Cinemachine (PLA1 không dùng; `PLA_Main`/`PLA_VfxTest` có vcam), giảm `Bg_Theme1` 1536×1024 trong cửa sổ Luna > Textures, kiểm tra texture boss/hero.
4. Luna tích phân rotation over lifetime nhanh hơn Unity (~30–40° ở giữa đòn) — chưa xử lý, xem build mới có cần không.
5. Flash (shader DissolveNoise) của vệt chém chưa có lại dissolve custom data (ngắn, ưu tiên thấp).
6. Lỗi import "Missing Nested Prefab" (Debuff, AdVerty) của prefab chép từ Hero: chỉ lúc import, builder đã xoá; có thể dọn sau.
7. Sau khi PLA1 chốt: nhân bản sang PLA2 (chọn 2 boss Skeleton/Demon) và PLA3 (level 6, cứu cô gái, thua rồi restart) — lõi `Assets/_PLA/Core` dùng lại, chỉ viết flow mới.

## 5. File chính trong HeroWar_PLA1

- Lõi `Assets/_PLA/Core/Scripts`: PlaLuna, PlaSpine, PlaSorting, PlaPowerDisplay, PlaEnemy, PlaItem, PlaNode, PlaLevel, PlaHero, PlaBattle, PlaCameraRig, PlaInput, PlaHandHint, PlaUi, PlaPathDots, PlaPool, PlaAudio, PlaCoroutine, PlaParticleMirror.
- Flow: `Assets/_PLA/PLA1/Scripts/Pla1Flow.cs`.
- Editor: `Assets/_PLA/Core/Editor/{PlaSceneBuilder, PlaFontBaker}.cs`, `Assets/_PLA/Scripts/Editor/{PlaCustomDataBaker, PlaSpriteMaskBaker, PlaHovlShaderConverter, PlaVfxTestSceneBuilder}.cs`.
- VFX: `Assets/_PLA/Scripts/Vfx/{PlaCustomDataDriver, PlaSpriteMaskDriver}.cs`, shader `Assets/_PLA/Shaders/{PLA_Particle_SwordSlash.shader, PlaSpriteMaskClip.hlsl, ...}`.
- Tools: `Tools/export_level.py`, `Tools/copy_deps.py` (có `--no-scripts`).
- Data: `Assets/_PLA/Data/Level_1.json`, `Level_3_Test.json`.

Menu Unity: `PLA/Create PLA1 Scene`, `PLA/Build Level From Json`, `PLA/Bake Static Fonts`, `PLA/Bake Custom Data Drivers`, `PLA/Bake Sprite Mask Clips`, `PLA/Convert Hovl Materials`.
