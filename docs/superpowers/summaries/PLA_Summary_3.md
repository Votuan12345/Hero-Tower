# PLA Summary 3: Lõi PLA + bản PLA1 chạy được (map Level 1)

Session 2026-10-30. Tiếp nối `PLA_Summary_2.md` (Luna gotchas, bản vá, VFX: đọc file đó trước).

## 0. Quy tắc (giữ nguyên)

- Tiếng Việt, xưng "mình", gọi user "bạn". Đọc code thật trước khi đề xuất. Không `git commit`.
- User tự build Luna (Ctrl+E). **Unity Editor bị throttle khi không có focus**: Play mode đứng ở frame 2, cả `EditorApplication.update` cũng không chạy → muốn test Play qua CLI thì user phải để Unity được focus. Capture UI overlay ở edit mode cũng không tin được (canvas không vẽ lại).

## 1. Quyết định của user

- PLA1 dùng **map prefab level thật**: tạm dùng Level 1 (Node_2 Goblin_1 p1, Node_3 Goblin_1 p2, Node_4 MiniBoss_Goblin_2 p4, hero p2). User sẽ tự sửa level bên Hero thành **4 node tap**, chỉ dùng Goblin, node cuối là **Goblin level 3** (có anim `roar`), tự chỉnh điểm/vị trí → rồi tự chạy export sang PLA.
- **Theme map 1** (không dùng nền Demon).
- Có hiện **số power** và hero hút power như ingame.
- PLA1 **luôn thắng**: tap node mạnh hơn hero thì số power lắc, không đánh.
- Bàn tay: hiện ngay lúc mở đầu, sau đó **5s không chạm** thì hiện lại, chỉ vào node quái kế tiếp. **Không mask**.
- Không chép tool sửa level của Hero sang PLA: sửa bên Hero (nên nhân bản `Level_1` → `Level_PLA1`), export lại.

## 2. Quy trình chuyển level Hero → PLA

1. `python -I Tools/export_level.py "<Hero Tower>" Assets/_Game/Data/Configs/Levels/<Level>.asset Assets/_PLA/Data/<Level>.json`
   - Đọc LevelConfigSO + MapGraphSO + EnemyDataSO (parser YAML tối giản). In ra danh sách prefab cần chép.
2. `python -I Tools/copy_deps.py "<Hero Tower>" .. <các prefab> --no-scripts --skip Assets/Spine/ --skip Assets/Adverty5/ --skip Assets/_Game/Prefabs/AdVerty/ --skip Assets/_Game/Sprites/Ads/ --skip "Assets/Plugins/Easy performant outline/" --skip Assets/_Game/Prefabs/Particle/Debuff.prefab`
   - `--no-scripts` (mới): không chép .cs/.dll của Hero → component Hero thành missing script.
3. Unity: chọn file .json trong Project → menu **`PLA/Build Level From Json`** (không chọn thì lấy `Level_1.json`). Chỉ thay object `Level (...)` trong scene, nối lại tham chiếu, đặt hero về node đầu.

Dữ kiện Hero quan trọng:
- **Vị trí node thật = transform `Node_X` trong map prefab** (localPosition trong MapGraphSO đã cũ, không dùng). Waypoint trong MapGraph là **toạ độ world khi map giữ vị trí gốc của prefab** (Map_Level1 ở (0.1,-9.3)).
- Spawn: `node.position + offset`. Facing: `faceRight` → `model.localScale.x` âm (art quay trái), hero cũng vậy.
- Thắng: `playerPower > enemyPower`, cộng power quái. Hero tay không = `Weapon_Unarmed` attackA (3 bước, hit 0.2/0.25/0.35s, VFX `Punch Hit` gắn vào `SlotVFX` scale 2.857 dưới Model 0.7).
- Sorting order world: `3000 - y*100 + x*10` (MapNode.GetWorldSortingOrder). Đã chép **toàn bộ sorting layer của Hero** sang PLA (giữ uniqueID; VFX = 1706926405; sửa 2 prefab Sword Slash A đang dùng id cũ).

## 3. Code mới trong `HeroWar_PLA1`

Lõi dùng lại cho PLA2/3 (`Assets/_PLA/Core/Scripts`, namespace `HeroTower.PLA`):

| File | Vai trò |
|---|---|
| `PlaLuna` | `GameStarted/GameEnded/InstallFullGame` (`#if UNITY_LUNA`, Editor chỉ log) |
| `PlaSpine` | Play anim trả về duration, alpha |
| `PlaSorting` | Công thức sorting của Hero |
| `PlaPowerDisplay` | Số power TMP + nền `blue_glow`/`red_glow`, Punch, Shake |
| `PlaEnemy` | idle/hurt/roar/fight/die (DieModel nếu có), bật lùi + mờ dần, VFX đòn đánh |
| `PlaNode` | Danh sách quái, tổng power, vùng tap (không dùng collider), display nhóm |
| `PlaLevel` | Node + connection, BFS như MapController, `BuildMovePath`, `FindTappedNode`, `FindHintNode`, `ViewBounds` |
| `PlaHero` | Skin ghép (`clothes/original` + `weapon/unarmed`), DOPath tốc độ 7.75, combo, orb (`CollectOrbVFX`), PowerUp |
| `PlaBattle` | 1 trận: đi tới (dừng cách `stopOffset`), thắng/thua, hit-stop + rung camera |
| `PlaCameraRig` | Ortho, fit `ViewBounds` cho cả dọc/ngang, `Focus`, `Shake` |
| `PlaInput` | LeanTouch tap → world, bỏ tap trên UI |
| `PlaHandHint` | Spine `hand_click` world, `Arm(target, delay)`, chạm thì đếm lại 5s |
| `PlaUi` | Download (luôn hiện), text hướng dẫn, popup (VICTORY! + NEXT BOSS, bấm đâu cũng ra store), CanvasScaler đổi match theo dọc/ngang |

PLA1: `Assets/_PLA/PLA1/Scripts/Pla1Flow.cs`: zoom vào quái mạnh nhất → `roar` → overview → "Tap to defeat monster" + bàn tay → đánh từng node → hết quái: `dance_win` + confetti → `GameEnded` → popup.

Editor (`Assets/_PLA/Core/Editor`):
- `PlaSceneBuilder`: menu **`PLA/Create PLA1 Scene`** (tạo `Assets/_PLA/PLA1/Scenes/PLA1_Game.unity`: camera, LeanTouch, EventSystem, Hero, HandHint, UI, Game{PlaBattle, PlaInput, Pla1Flow}, Level) và **`PLA/Build Level From Json`**.
- `PlaFontBaker`: menu **`PLA/Bake Static Fonts`** (Fredoka = chữ + số + dấu, Nunito = số). Thêm text mới có ký tự lạ thì thêm vào bảng rồi chạy lại.

Asset mới chép: Map_Level1, Goblin_Level_1/3, MiniBoss_Goblin_Level_2, Power, Shadow, CollectOrbVFX, font Fredoka/Nunito, sprite UI (btn_start, btn_yellow, GlowUI1, tittle_victory, icon), TMP Essentials (đã xoá 2 shadergraph HDRP).

## 4. Trạng thái

- Compile sạch. Scene dựng được; Play trong Editor đã thấy: power hiện đúng (quái đỏ, hero xanh), DOWNLOAD, camera fit map.
- **Chưa kiểm**: chạy trọn luồng tap → đánh → popup (Editor đứng khi không focus), chữ UI sau khi bake font (ảnh chụp bị cũ), build Luna, dung lượng.

## 4b. Cập nhật: PLA1 đổi sang Level_3_Test (cùng ngày)

- Level dùng: `Hero Tower/Assets/_Game/Data/Configs/Test/Level_3_Test.asset` + `MapGraph_Layout_3_Test` + **`Map_Level3_Test.prefab` (cùng thư mục)**. `MapGraph_Layout_3_Test.mapPrefabEditor` bên Hero vẫn trỏ `Map_Level3.prefab` (bản thật) → export dùng `--map`:
  `python -I export_level.py "<Hero>" Assets/_Game/Data/Configs/Test/Level_3_Test.asset ../Assets/_PLA/Data/Level_3_Test.json --map Assets/_Game/Data/Configs/Test/Map_Level3_Test.prefab`
- Nội dung: hero p3 ở Node_1 → Goblin_1 p2 → Goblin_1 p3 → Goblin_2 p7 → **Sword_I +25 (đổi vũ khí sword_1)** → **MiniBoss_Goblin_3 p35 (boss, gào trước khi đánh)**. Spawn ở Node_7/8/9 trong Level_3_Test không có trong MapGraph → export bỏ qua (cảnh báo).
- Lõi thêm: `PlaItem` (Buff +N / DeBuff -N / Multiplier xN, kèm vũ khí: skin + combo attackA của WeaponDataSO), `PlaNode.Items/HasContent` (item chặn đường như Hero), `PlaBattle.CollectRoutine` (item bay vào hero, `dance_reward` tối đa 1.2s), `PlaHero.SetWeapon`, `PlaEnemy.isBoss` (roar trước trận). Hint ưu tiên item.
- Camera: thêm `Frame(hero, mục tiêu)` với size tối thiểu 26 (map Level 3 rộng ~51, fit cả map ở màn dọc sẽ ra ortho ~57, quá nhỏ). Flow: khung hero + node gợi ý, intro zoom boss, thắng thì zoom vào hero.
- Builder: `DefaultJson` = `Level_3_Test.json`. Font Nunito thêm ký tự `x`.

## 4c. Cập nhật 2026-11-02 (sau build Luna đầu tiên)

- **Mất background**: nền không nằm trong map prefab mà do `LevelBackgroundController` (Main scene) load theo `MapTypeVisualConfig` (mapType 0 → `Prefabs/MapBlocks/BackgroundTheme1.prefab`, sprite `Bg_Theme1`, layer Bg -10, đặt ở gốc toạ độ + màu nền). Export giờ ghi `mapType` + `background{prefab,color}`; builder đặt nền vào level + đổi màu camera.
- **Camera không tween sau tap**: viết lại `PlaCameraRig` chạy bằng SmoothDamp trong LateUpdate (bỏ DOTween), thêm `Follow(hero)` khi di chuyển (Hero dùng Cinemachine follow). Battle: tap → Follow hero → tới nơi → `FrameNext`.
- **GroundRing**: `PlaNode.groundRings` (builder gom object `GroundRing` của quái/item), `PlaLevel.RefreshGroundRings(heroNode)` hiện ở node có quái/item đi tới được, ẩn có anim thu nhỏ khi hero tới nơi (port ShowGroundRing/HideGroundRingAnimated). Sword_I không có GroundRing trong prefab.
- **Dot đường đi**: `PlaPathDots` (port PathVisualizer, prefab `Prefabs/Core/Dot.prefab`, spacing 1.75, scale 0.65, max 50) + `PlaPool` (port ObjectPool gọn). Hiện khi hero bắt đầu đi, dot đã qua thu nhỏ và tái sử dụng.
- **Luna gotcha (đã xác minh trên build)**: coroutine cha `yield return` một IEnumerator lồng nhau (`Pla1Flow` → `battle.FightRoutine` → `WinRoutine` có `yield return <Coroutine handle>`) thì con chạy xong nhưng **cha không bao giờ chạy tiếp** → camera không lia, input không mở lại. Sửa: `PlaBattle.StartFight(node, onDone)` chạy trên coroutine của chính nó, flow nhận callback; trong battle không `yield` handle `Coroutine` nữa mà đếm `_pending` (`StartTracked`). Quy tắc: **không yield handle Coroutine, không để flow cấp cao yield thẳng coroutine của object khác**.
  - Build lại vẫn lỗi: Luna chỉ trả quyền đúng vài tầng `yield return IEnumerator` lồng nhau (4 tầng `FightAndNotify → FightRoutine → WinRoutine → AttackRoutine`: tầng 3, 2 chạy tiếp nhưng tầng 1 thì không). **Sửa dứt điểm**: `PlaCoroutine.Flatten(root)` tự chạy IEnumerator lồng nhau bằng stack, Luna chỉ thấy null/WaitForSeconds. Mọi coroutine có lồng nhau phải chạy qua `StartCoroutine(PlaCoroutine.Flatten(...))`. Đã kiểm chứng trên build bằng JS (driver stack tự viết): callback được gọi, power 3→5.
- Debug build Luna: tab bị throttle (chỉ chạy vài frame) → tự tick: `__app = pc.Application.getApplication(); __app.tick(ts, null)` với ts tăng 1000/30 mỗi lần; gọi thẳng method C# đã dịch (vd `flow.HandleTap(node.Center)`, field private đọc được như `flow._inputOpen`).
- Debug build Luna: serve `LunaTemp/stage4/develop`, mở `iframe.html` trực tiếp + `resize_window` 450x800 để xem to.

## 4d. Cập nhật 2026-11-02 (VFX kiếm, khoảng đứng, death launch, sound)

- **Mask vệt chém kiếm** (Hovl HS_SwordSlash): graph gốc `alpha *= (step(1-u, Custom1.y) * Custom1.x >= Dissolve.r)` (uv0.zw = Custom1, smooth dissolve tắt). Đã thêm vào `PLA/Particles/SwordSlash` (`_Dissolve`, `_LunaCustom1`, keyword `_CFXR_LUNA_CUSTOM`); `PlaCustomDataBaker` nhận thêm shader này → chạy menu `PLA/Bake Custom Data Drivers` (đã chạy: 37 PS, gồm 8 Sword Slash A/B). Flash (DissolveNoise) chưa làm (ngắn 0.1–0.35s).
- **Điểm dừng**: port `BuildMovementWorldPath` Hero vào `PlaLevel.BuildMovePath(nodePath, start, stopOffset, facing)` (lùi dọc đoạn cuối → Y = node → đẩy khỏi tâm nếu < 1.5). Boss `MiniBoss_Goblin_3` stopOffset 9.5 → 8.8 đơn vị, kiếm chém chưa tới → `PlaBattle.bossStopOffsetScale = 0.75` (≈7), `stopOffsetScale` chung = 1.
- **Đòn khớp với Hero**: `PlaAttackStep` thêm motion Stop (`stopDelay/stopDuration`, Sword_1: 0.5s/0.1s), `deathLaunch` (0 None/1 Slide/2 Jump/3 Crush, Sword_1 = Crush 1.3×0.5; tay không = Jump 1.5/1), `hitSfx`. `PlaEnemy.DieRoutine(attacker, launch)` tween trên `model` như `TryPlayDeathLaunch` Hero (trước đây luôn DOJump cả object).
- **Sound** (`PlaAudio`, static, 1 nguồn OneShot + 1 nguồn loop): bước chân `sfx_running` (loop khi đi), đấm `sfx_Player_Normal_Attack`, chém `sfx_Player_Sword_Attack_2` (hitSfxOverride Sword_1), gầm `sfx_Male_Boss_Roar`, quái trúng đòn `sfx_Get_Hit`, goblin chết `sfx_Goblin_Die`, nhặt kiếm `sfx_Claim_Item`, popup thắng `sfx_Win_Popup`. Tổng ~0.2MB ogg. Không nhạc nền. Builder tạo object `Audio` (EnsureAudio), clip chết theo `audioProfileId`.
- **Dung lượng**: chưa đo được bản playable (develop có playground). Ứng viên cắt: gỡ package Cinemachine (PLA1 không dùng; PLA_Main/PLA_VfxTest có vcam), giảm `Bg_Theme1` (1536×1024) trong cửa sổ Luna.

## 4e. Sprite Mask trên Luna (2026-11-02)

- Đã xác minh trong engine Luna 7.2 (`engine/luna/script1.js`): `maskInteraction` → stencil chỉ áp cho **SpriteRenderer**; **ParticleSystemRenderer bỏ qua** → particle "Visible Inside Mask" trên Luna hiện nguyên.
- Giải pháp: `Assets/_PLA/Shaders/PlaSpriteMaskClip.hlsl` (shader tự cắt theo sprite của mask: UV trong khung sprite + alpha cutoff, chế độ inside/outside) + `PlaSpriteMaskDriver` (mỗi frame ghi 2 hàng ma trận world→UV của object Mask; sprite/texture/khung/cutoff bake sẵn). Menu **`PLA/Bake Sprite Mask Clips`** (đã chạy: 4 prefab Sword Slash A). Object Mask tắt → coi như không có mask (giống Unity: inside thì ẩn hết). Đã kiểm tra phép tính với Mask xoay + lật scale.
- Hiện mới gắn vào shader `PLA/Particles/SwordSlash`. Shader khác muốn dùng: include file (uniform khai báo sẵn ngoài CBUFFER; bản đầu đặt trong CBUFFER qua macro → include đứng trước CBUFFER nên lỗi `undeclared identifier`, shader hồng), `maskUV = PlaMaskUV(worldPos)` ở vertex, `a *= PlaMaskFactor(maskUV)` ở fragment, thêm property `_PlaMaskU` (baker dựa vào property này).
- Shader SwordSlash bỏ keyword `_CFXR_LUNA_CUSTOM`, dùng float `_LunaCustomOn` (driver bật trên Luna) → Editor (kể cả preview không Play) đọc custom data thật.
- Luna build 09:59: `_PlaMaskTex` = null (SetTexture lúc chạy với texture của Sprite không gán được) → baker gán sẵn `_PlaMaskTex` lên material asset; thêm `solidRect` (sprite đặc hết → shader chỉ cắt theo khung, không đọc texture). Ma trận (`getRow`) và vị trí đã kiểm trên Luna: đúng (mesh particle Luna = mesh gốc + model matrix node).
- Mask PLA (user vẽ lại): `Square_`, pos (-0.02, 0.78), scale (-18.33, 11.09) ≈ 23.5×14.2 world → chỉ cắt đáy vòng cung. Mask Hero: sprite khác, (0.11, 1.16), (-7.38, 4.31).
- Chụp ảnh build Luna khi tool screenshot timeout: server nhận POST (`scratchpad/shot_server.py`, port 8766) + `canvas.toDataURL` ngay sau `app.tick` rồi `fetch` POST.
- **Vệt chém ngược trên Luna (nguyên nhân thật)**: shader chunk particle của Luna (`engine/luna/script1.js`, `transform_vertex`) nhân `instancing_scale * system_scale` TRƯỚC rồi mới xoay quaternion particle; Unity xoay trước rồi mới scale. Hệ có scale âm (hero quay trái → VFX scale x -4) + mesh particle xoay 3D (Sword Slash: start (0,-90,90), rotation over lifetime X -1500°/s) → Luna lật mesh theo trục khác. Sửa: `PlaParticleMirror.Fix(go)` (chỉ `UNITY_LUNA`, gọi ngay sau Instantiate + đặt transform trong `PlaHero/PlaEnemy.SpawnVfxRoutine`): hệ Mesh có đúng 1 trục scale âm → đổi dấu start rotation + rotation over lifetime/by speed của 2 trục còn lại (lật X kẹp quanh Euler ZXY = (ex,-ey,-ez)). Đã kiểm bằng số trong Editor: công thức Luna gốc lệch tâm ngược Unity, công thức sửa khớp Unity ở 4 mốc thời gian.
  - Bản sửa đầu (đổi `startRotationYMultiplier`) KHÔNG ăn trên Luna: MinMaxCurve của Luna là object tham chiếu, mode Constant chỉ đọc `constant`, bỏ qua multiplier. Đã đổi sang `Negate(curve)` theo mode (Constant → constant, TwoConstants → min/max, Curve → multiplier) rồi gán lại. Kiểm trên build bằng cách override `HeroTower.PLA.PlaParticleMirror.Fix` bằng JS: góc phát ra (−3, 90, −90), ảnh vệt chém lật lại đúng phía. Curve mỗi instance riêng (không đổi dấu chồng).
- **Link store**: `Luna.Unity.Playable.InstallFullGame(iosLink, androidLink)`; bản MRAID (`templates/html/resources/pug/content/mraid.pug`) dùng tham số, rỗng thì lấy `window.$environment.packageConfig.iosLink/androidLink` (link của app trên Luna Playworks), chọn theo user agent rồi `mraid.open`. Không nằm trong luna.json. `PlaUi` có 2 ô `iosStoreLink` / `androidStoreLink` (để trống = dùng link Playworks), mọi nút CTA gọi `PlaUi.OpenStore()`.
- Luna tích phân rotation over lifetime nhanh hơn Unity một chút (0.11s: -157° so với -116°), chưa xử lý.
- Prefab `Sword Slash A` ở PLA: object `Mask` đang **tắt** (bên Hero đang bật) → Editor không thấy vệt chém. Cần bật lại.

## 5. Việc tiếp

1. User: focus Unity, Play `PLA1_Game` để xem hết luồng; đổi scene trong cửa sổ Luna sang `PLA1_Game`, build Luna.
2. Chỉnh: vị trí bàn tay (`PlaHandHint.offset`), độ cao power hero (đang y=7.5), kích thước popup/text, thời gian intro.
3. User sửa level bên Hero → export + Build Level From Json.
4. Đo dung lượng < 5MB (override texture trong cửa sổ Luna), âm thanh gào (chưa có), rồi nhân bản sang PLA2/PLA3.
