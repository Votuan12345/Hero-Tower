# Bàn giao PLA Hero War cho AI khác (ChatGPT) — làm tiếp PLA2 và PLA3

Tài liệu này tự đủ: dán nguyên file vào đầu cuộc chat mới. Khi cần chi tiết hơn, xem thêm `PLA_Summary_5.md` (tối ưu), `PLA_Summary_4.md` (luồng PLA1 + debug), `PLA_Summary_2.md` (Luna gotchas nền tảng), `docs/superpowers/pla/PLA_Requirements.md` (kịch bản + yêu cầu kỹ thuật).

---

## 0. Cách làm việc với user

- Trả lời **tiếng Việt**, xưng "mình", gọi user là "bạn".
- **Đọc code thật trước khi đề xuất.** Chỗ nào chưa chắc thì hỏi user hoặc yêu cầu user gửi file. Viết sai rồi làm lại tốn thời gian của user hơn là hỏi.
- **Sửa đúng chỗ**, không viết lại cả file, không refactor ngoài phạm vi. Giữ đúng phong cách code: namespace `HeroTower.PLA`, comment tiếng Việt không dấu, `[SerializeField] private`, hàm `Setup(...)` trong `#if UNITY_EDITOR` để builder gán tham chiếu.
- **Không git commit** (project PLA chưa có git). Cuối mỗi việc liệt kê file đã sửa.
- AI không chạy được Unity/Luna: đưa code + hướng dẫn, user tự chạy và gửi lại console/ảnh chụp/log.

## 1. Bối cảnh

- Game gốc: **Hero Tower / "Hero War"** (`G:\Project Unity\Hero Tower`, Unity 6000.0.73f1, URP). Hero đi theo node trên map, đánh quái có chỉ số power, ăn item tăng power, đánh boss. Hero thắng nếu power > tổng power của node.
- PLA = playable ads. **3 bản**, mỗi bản là **một Unity project riêng**. PLA1 xong: `G:\Project Unity\HeroWar_PLA1`. PLA2/PLA3 **chưa tạo project**.
- Build bằng **Luna Plugin 7.2.0 Lite**, chỉ xuất **Unity Ads**, file **< 5MB** (mục tiêu < 3MB), 30s, chạy cả dọc và ngang.
- Luna cài nguyên khối ở `G:\Project Unity\_Luna\7.2.0`, manifest: `"com.unity.playworks.upp": "file:../../_Luna/7.2.0/scripts"`.
- Package giữ lại: DOTween Free, LeanTouch (đã vá), Spine 4.2 source trong `Assets/Spine` (chỉ 6 shader), TextMeshPro. **Không dùng**: Cinemachine (đã gỡ), Input System, Timeline, Addressables, Odin, UniTask, EventBus.

## 2. Kịch bản PLA2 và PLA3 (user đã chốt)

Chung cả 3 bản: luôn có nút **Download** (bấm là ra store); **5s không chạm** thì hiện bàn tay; không nhạc nền; Win/Lose rõ ràng; bấm Play trong Editor phải chạy hết tới popup.

**PLA2**
- Mở đầu: 2 boss cho chọn, text **"Choose Boss to fight"**. Hai boss nữ: **Skeleton (xương)** và **Demon**, mỗi boss một map riêng. **User tự chọn level.**
- Tap 1 boss → vào level của boss đó, chơi như PLA1: bàn tay + "Tap to defeat monster", chỉ **4–5 lần tap** là xong.
- Win → popup **"Next level"**, có bàn tay mời tap → store.

**PLA3**
- **Level 6 (id = 5)** của game gốc.
- Cảnh đầu: cô gái khóc, quái gào. Hero đứng cạnh, bàn tay chỉ vào cô gái, text **"Could you save her"**.
- Hero lao tới → **bị quái đánh bại** → popup **"Let's restart"**.
- Bấm → chơi lại như ingame: bàn tay + "Tap to defeat monster" → đánh quái nhỏ → đánh BOSS → cứu cô gái.
- Win → popup **"Next boss"** → store.

## 3. Kiến trúc code PLA1 (dùng lại cho PLA2/3)

Lõi `Assets/_PLA/Core/Scripts` (namespace `HeroTower.PLA`), **copy nguyên sang project mới**:

| Script | Vai trò / API chính |
|---|---|
| `PlaLevel` | node + đường nối. `FindNode(id)`, `FindTappedNode(world)`, `FindPath(from,to)`, `BuildMovePath(...)`, `FindHintNode(heroNode, power)` |
| `PlaNode` | 1 điểm trên map: danh sách quái/item, `TotalPower`, vòng GroundRing, hiển thị power |
| `PlaHero` | hero Spine: `MoveRoutine(path)`, `SetWeapon`, `PlayDie/PlayWin/PlayHurt`, `AddPower`, `CollectOrbRoutine` |
| `PlaEnemy` | quái/boss Spine: `PlayRoar` (+ RoarSpine theo event), `PlayHurt`, `PlayAttack` (chỉ anim, **không VFX**), `DieRoutine` |
| `PlaItem` | Buff/DeBuff/Multiplier/đổi vũ khí: `Apply(power)`, `CollectRoutine` |
| `PlaBattle` | `CanWin(node)`, `StartFight(node, onDone)` (callback, không yield); có `LoseRoutine` (quái đánh, hero chết) cho PLA3 |
| `PlaCameraRig` | camera ortho tự viết (SmoothDamp): `ShowOverview`, `Frame(a,b)`, `Follow`, `Focus`, `Shake` |
| `PlaInput` | tap trên map qua LeanTouch, bỏ qua tap trên UI |
| `PlaHandHint` | bàn tay Spine: `Arm(target, delay)`, `ArmIdle`, `Disarm`, `OnUserTouch` |
| `PlaUi` | Canvas: nút Download (nhún DOTween), text hướng dẫn, popup: `ShowInstruction`, `ShowPopup(title, button)`, `OpenStore()` |
| `PlaLuna` | `GameStarted()`, `GameEnded()`, `InstallFullGame(ios, android)` bọc `#if UNITY_LUNA` |
| `PlaAudio` | 8 SFX, `Play(clip)`, `SetRunning` |
| `PlaCoroutine` | `Flatten(IEnumerator)`: chạy coroutine lồng nhau bằng stack tự quản (xem bug Luna mục 5) |
| `PlaSpineCuller` | trên Main Camera: skeleton ngoài khung → Spine `OnlyEventTimelines` (tối ưu lớn) |
| `PlaSpine, PlaSorting, PlaPowerDisplay, PlaPathDots, PlaPool, PlaParticleMirror` | tiện ích |

- **Flow riêng mỗi bản**: `Assets/_PLA/PLA1/Scripts/Pla1Flow.cs` (Start → `IntroRoutine` quái gào, camera lia → `OpenInput` + bàn tay → `HandleTap` → `battle.StartFight(node, OnFightDone)` → hết quái thì `WinRoutine` → `ui.ShowPopup` → `PlaLuna.GameEnded`). PLA2 viết `Pla2Flow`, PLA3 viết `Pla3Flow`, **không sửa lõi** trừ khi bắt buộc.
- Scene: `Assets/_PLA/PLA1/Scenes/PLA1_Game.unity` (scene duy nhất trong build).

**Editor tools** (`Assets/_PLA/Core/Editor`, `Assets/_PLA/Scripts/Editor`), menu Unity:
- `PLA/Create PLA1 Scene`: dựng scene mới từ JSON (camera, LeanTouch, EventSystem, hero, bàn tay, UI, level, culler). PLA2/3 cần menu tương tự cho flow của mình.
- `PLA/Build Level From Json`: dựng lại level trong scene đang mở.
- `PLA/Bake Static Fonts`: bake đúng ký tự đang có trong TMP text của scene (**đổi text thì chạy lại**).
- `PLA/Bake Custom Data Drivers`, `PLA/Bake Sprite Mask Clips`, `PLA/Convert Hovl Materials`: xử lý VFX cho Luna (mục 5).
- `PLA/Remove Skybox`, `PLA/Setup Spine Culler`.

**Đưa level từ game gốc sang** (`HeroWar_PLA1/Tools`):
```
cd "/g/Project Unity/HeroWar_PLA1/Tools" && python -I export_level.py "/g/Project Unity/Hero Tower" "Assets/_Game/Data/Configs/<Level>.asset" "../Assets/_PLA/Data/<Level>.json" [--map "Assets/.../Map_LevelX.prefab"]
```
Rồi menu `PLA/Build Level From Json`. Prefab/asset còn thiếu: `python -I copy_deps.py "<Hero Tower>" <PLA project> <Assets/...> [--no-scripts] [--skip ...]` (chép theo GUID kèm dependency, không ghi đè).

## 4. Cách tạo project PLA2/PLA3 (khuyên làm)

Nhanh và an toàn nhất: **nhân bản cả thư mục `HeroWar_PLA1`** (đã có Luna, Spine vá, shader, tối ưu) thành `HeroWar_PLA2`/`HeroWar_PLA3`, rồi:
1. Xoá `Library`, `LunaTemp`, `Temp`, `obj`, file `.csproj/.sln` của bản copy. Mở bằng Unity Hub.
2. **Luna project mới**: trong `luna.json` đổi `creativeName`; `projectId`/`applicationID` phải là của creative mới (tạo trên Luna, không dùng chung với PLA1). Hỏi user.
3. Export level mới (mục 3), copy prefab boss/quái/map/âm thanh thiếu bằng `copy_deps.py`.
4. Viết `Pla2Flow`/`Pla3Flow` + menu tạo scene; xoá `PLA1` folder khi không còn dùng.
5. Sau khi dựng scene: `PLA/Bake Static Fonts`, `PLA/Setup Spine Culler`, kiểm tra VFX mới (mục 5), resize texture VFX mới (mục 6).
6. Build Luna (Ctrl+E) → test playground → upload Hub → Playworks → export Unity Ads.

Gợi ý theo bản:
- **PLA2**: màn chọn boss = 2 boss (Spine) đứng trên 1 nền đơn giản + text; tap boss nào thì nạp level đó. Có thể để **cả 2 level trong 1 scene** (2 root, bật/tắt), hoặc 1 level JSON mỗi boss. Lưu ý dung lượng: 2 map + 2 boss → kiểm tra < 3MB sớm.
- **PLA3**: cần **cảnh thua trước**: dùng `PlaBattle.LoseRoutine` (quái `PlayAttack`, hero `PlayDie`) → popup "Let's restart" → reset level (đặt lại hero về StartNode, power, hồi quái) và chơi tiếp như PLA1. Cô gái = Spine/sprite khóc ở node boss; win thì hero tới cô gái. Quái **có** đánh hero ở PLA3 (khác PLA1) — VFX đánh của quái đã bị bỏ ở PLA1, nếu cần thì thêm lại ít và nhẹ.

## 5. Bug/giới hạn Luna đã xác minh (bắt buộc đọc)

| Vấn đề | Cách xử lý |
|---|---|
| Coroutine lồng nhiều tầng: tầng ngoài không chạy tiếp; `yield return` một handle `Coroutine` cũng treo | Dùng callback/cờ/biến đếm (`_pending`), `PlaCoroutine.Flatten`, **không yield Coroutine handle** |
| C# 7.0, define `UNITY_LUNA`; Luna chỉ dịch code trong `Assets/` | Code riêng Luna bọc `#if UNITY_LUNA` |
| `FindObjectsOfType`/một số API trả sai trên Luna | Builder gán tham chiếu sẵn qua `Setup(...)`, không tìm lúc chạy |
| **Mỗi lần gán struct (Vector3, Color32...) = 1 object JS mới** → rác → GC giật 40–60ms | Code chạy mỗi frame: gán từng field (`a[i].x = ...`), tránh tạo struct thừa. Đã vá `Spine MeshGenerator` |
| Luna không gọi `OnBecameVisible/Invisible` | `PlaSpineCuller` tự kiểm tra khung camera |
| Spine double-buffer mesh vô ích trên Luna | Đã vá `MeshRendererBuffers`/`SkeletonRenderer` (`#if UNITY_LUNA`) |
| Particle: **không có Custom Vertex Streams/Custom Data, không Shader Graph** | Material Hovl đổi sang shader viết tay `PLA/Particles/{Blend,SwordSlash,DissolveNoise,Simple}`; CFXR dùng `PlaCustomDataDriver` (menu Bake Custom Data Drivers) |
| Sprite Mask không cắt particle | `PlaSpriteMaskClip.hlsl` + `PlaSpriteMaskDriver` (menu Bake Sprite Mask Clips), component SpriteMask có thể bỏ |
| Mesh particle dưới scale âm bị lật sai | Gọi `PlaParticleMirror.Fix(go)` sau khi spawn VFX |
| `renderer.material` trên Luna mất texture/float; `SetVector(int id)` không ăn | Dùng `sharedMaterial`, set property **theo tên** |
| Alpha = 0 bị tô xanh khi Luna nén texture (quantSize) | Shader PMA: `rgb = min(rgb, a)` (đã làm ở shader Spine) |
| TMP Dynamic font không chạy | Font Static, menu `PLA/Bake Static Fonts` |
| Shader `FallBack` kéo thêm shader; `multi_compile` xuất mọi tổ hợp | `FallBack Off`, `shader_feature`; mục tiêu < 40 GPU program |
| **Cửa sổ Luna ghi đè `luna.json`** (mất override texture, physics3d bị bật lại) | Đóng cửa sổ Luna → `python -I Tools/luna_overrides.py` → mở lại → build. Cái quan trọng thì làm thẳng trên asset |
| Playground: nút CTA **không mở store**, chỉ hiện "Click on CTA" ở ô Events | Bình thường. Chỉ bản export Unity Ads mới mở store |

## 6. Checklist tối ưu (áp cho PLA2/PLA3)

Dung lượng:
- Chỉ 1 scene trong build; xoá scene/script test. Bỏ skybox, bỏ prefab nền nếu không cần.
- **Resize file PNG gốc của VFX**: texture mờ (noise/glow/smoke) 128px, texture có hình (crater/crack/vệt chém/confetti) 256px. **Không resize texture loại Sprite** (đổi kích thước sprite). Luna mặc định max 512, nén quantSize.
- Font: chỉ ký tự đang dùng; TMP Settings không trỏ LiberationSans/EmojiOne.
- Không thêm package; physics3d không cần (không có collider).
- Đo: `LunaTemp/stage3/stats.json` (kích thước từng asset); con số thật = dung lượng Playworks báo khi **export Unity Ads**. Zip trong `LunaTemp/stage4/create-hub` (6–7MB) là gói upload, **không phải** dung lượng quảng cáo.

Hiệu năng:
- Spine chiếm > 50% frame → càng ít skeleton đang cập nhật càng tốt; luôn có `PlaSpineCuller`.
- VFX: ít hạt (đòn kiếm ~90 hạt là trần), một lần, không loop dài.
- Không `Update()` thừa; dùng DOTween/coroutine; pool cho thứ spawn nhiều.
- Điểm playground ("Expected playable performance"): `FPS = 1000 / (frame trung bình × hệ số benchmark)`, < 15 Poor, 15–30 Fair, ≥ 30 Good. PLA1 hiện ~1.7–2.3ms/frame → Good.

## 7. Build và xuất bản

1. Unity: cửa sổ Luna → **Build Develop (Ctrl+E)** → test trên `playground.lunalabs.io/applications/<id>` (PLA1 là 43919). Bản này chỉ để test.
2. Cửa sổ Luna → **Upload lên Hub/Playworks** (khác với build Develop; kiểm tra file `create-hub/*.zip` đổi giờ).
3. Playworks: điền link store (Android PLA1: `https://play.google.com/store/apps/details?id=com.count.conquer.hero.power`), test, **Export Unity Ads** (1 file HTML), xem dung lượng.
4. Test file HTML bằng công cụ test playable của Unity Ads trên điện thoại: bấm Download phải mở store.
5. Chạy **Project Diagnostics** của Luna, không còn lỗi nghiêm trọng.

## 8. Thông tin cần hỏi user khi bắt đầu

- Level/map cụ thể cho 2 boss PLA2 (Skeleton, Demon); prefab boss nữ nào.
- PLA3: prefab cô gái + anim khóc; boss level 6.
- Luna creative mới cho PLA2/PLA3 (projectId/applicationID), link App Store (nếu có).
- Khi gặp lỗi: xin `LunaTemp/luna.log`, ảnh console Unity, ảnh playground.
