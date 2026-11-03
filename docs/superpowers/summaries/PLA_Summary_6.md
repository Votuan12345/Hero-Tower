# PLA Summary 6: PLA2 + PLA3 (2026-11-03)

Đọc file này trước khi làm tiếp PLA. Nền tảng Luna/PLA1 xem `PLA_Summary_4.md`, `PLA_Summary_5.md`, `PLA_Handoff_ChatGPT.md`.

## 0. Quy tắc làm việc (giữ nguyên)

- Tiếng Việt, xưng "mình", gọi user "bạn". Đọc code/asset thật trước khi đề xuất, chưa chắc thì hỏi. Sửa đúng chỗ.
- Không git commit (các project PLA không có git). Cuối việc liệt kê file đã sửa.
- **User chỉnh tay scene** (vị trí, map, camera, bàn tay...). **Không chạy lại menu dựng scene** đè lên scene đã chỉnh. Cần sửa thì vá scene bằng menu/eval riêng, hoặc nhân bản scene đã chỉnh (cách làm PLA3).
- Unity CLI khi mở nhiều Editor: **luôn thêm `--project-path .`** (`unity command --project-path . eval ...`). Unity không focus thì Play mode đứng thời gian → nhờ user focus hoặc chờ.
- Không dùng `cat > file` không có heredoc trong lệnh nền (treo vì chờ stdin).

## 1. Trạng thái 3 project

| Project | Scene build | Trạng thái |
|---|---|---|
| `G:\Project Unity\HeroWar_PLA1` | `Assets/_PLA/PLA1/Scenes/PLA1_Game.unity` | Xong (Summary 4/5). Đã đồng bộ các sửa lõi mục 4 |
| `G:\Project Unity\HeroWar_PLA2` | `Assets/_PLA/PLA2/Scenes/PLA2_Game.unity` | Chạy hết luồng trong Editor; đã sửa lỗi mất map trên Luna, **user đang build lại** |
| `G:\Project Unity\HeroWar_PLA3` | `Assets/_PLA/PLA3/Scenes/PLA3_Game.unity` | Chạy hết luồng trong Editor; **chưa build Luna** |

- `luna.json` của PLA2 và PLA3 vẫn là creative PLA1 (`applicationID` 43919) → cần creative mới từ user.
- PLA2: user đã tự xoá thư mục PLA1, `Core/Editor` (builder, font baker) và `PLA2/Editor`. 512 file không dùng (~64MB: Spine quái, VFX thừa, sprite Theme1...) được chuyển ra `HeroWar_PLA2/_Removed_Unused` (ngoài Assets, xoá hẳn khi user thấy ổn). Assets 96MB → 31MB.

## 2. PLA2 (chọn boss)

- Level Hero: `Assets/_Game/Data/Configs/Test/PLA_2_1.asset` (Boss_Skeleton 29, boss nữ) và `PLA_2_2.asset` (MiniBoss_Skeleton_3 45). Đường thẳng Node_1→5, 4 tap. User chốt 2 boss Skeleton, không có Demon.
- 1 scene 2 level (cùng vị trí world, bật 1 cái). Màn chọn = root `BossSelect` do **user tự dựng**: map riêng `MapSelecBoss` + 2 boss bản sao (`Select_Boss_Skeleton`, `Select_MiniBoss_Skeleton_3`), không power, không lớp tối. Camera đặt tại (13.56, 0) size 30.
- `Pla2Flow` (`Assets/_PLA/PLA2/Scripts`): mở game tắt hết level + hero → 2 boss gầm **cùng lúc** → "Choose Boss to fight" + bàn tay chỉ luân phiên → tap boss: fade đen (không gầm) → bật level, camera đặt ở chỗ boss → fade ra, boss gầm → "Tap to defeat monster", chơi như PLA1 → popup "VICTORY!" / "NEXT LEVEL" (có bàn tay UI) → store.
- Camera màn chọn: `PlaCameraRig.FitView(center, half)` (mới) với `selectViewSize` 30 × `selectViewAspect` 1080/1920 → máy hẹp hơn tự tăng size.
- Âm thanh màn chọn bị câm trên Chrome/điện thoại vì trình duyệt khoá audio tới lần chạm đầu (Luna `_audioManager.resumeContext`). Không phải lỗi; user không cần sửa.

## 3. PLA3 (cứu công chúa)

- Level Hero `Configs/Test/PLA_3.asset` (levelId 5, map `PLA3.prefab`): start Node_1 power 10; Node_2 Goblin 5, Node_3 Sword I +20, Node_4 Armor I +30, Node_5 Goblin 35, Node_6 Goblin 25, Node_7 Goblin_2 110, Node_8 MiniBoss_Goblin_3 222 + Princess.
- Project tạo bằng cách copy PLA2 (không Library). Scene dựng bằng menu **`PLA/Create PLA3 Scene (tu scene PLA2)`**: copy `PLA2_Game.unity` (giữ mọi chỉnh tay: Hero, PowerUp, UI, bàn tay popup, audio), xoá 2 level + BossSelect + Pla2Flow, `BuildLevel(PLA_3.json)` + gắn `Pla3Flow`, chữ popup tự co, cập nhật `UI/FontChars`, bake font.
- Menu vá scene (không dựng lại): `PLA/PLA3 Apply Boss Attack VFX + Die Sfx`, `PLA/PLA3 Apply Combo B`.
- `Pla3Flow`:
  1. Mở đầu: chỉ boss + công chúa hiện (quái/item khác ẩn), hero ở `introNodeId` Node_7, công chúa khóc, boss gầm, "Could you save her", bàn tay chỉ công chúa. `_state` = Busy tới khi intro xong (tránh tap sớm đánh 2 lần).
  2. Tap công chúa/node boss → hero lao tới, boss đánh (có VFX `SoftPunchMedium`), hero chết (`sfx_Player_Die`) → popup "OOPS!" / "LET'S RESTART" (bấm = chơi lại, không mở store).
  3. Fade đen → hero hồi sinh Node_1, power 10 (VFX + tiếng nhận điểm) → quái/item nảy ra lần lượt → chơi như PLA1, không cho thua lần 2 (node mạnh hơn → số power rung).
  4. Gợi ý: item trước, rồi **quái mạnh nhất thắng được** (bỏ Goblin 5). **Hạ boss là thắng**, không cần đánh hết quái → hero tới công chúa, `rope_untie`, công chúa `dance` (`sfx_princess_happy`), hero `dance_win`, confetti → "VICTORY!" / "NEXT BOSS" → store.
  - Đường test: Sword → 25 → Armor → 35 → 110 → boss (230 > 222), 6 tap.
- Combo kiếm: trận đầu **combo B**, sau đó xen kẽ A/B; **boss luôn combo A**. Combo C (6 nhát, cho boss trong Hero) không làm vì quá dài cho 30s.

## 4. Thay đổi lõi (`Assets/_PLA/Core`)

| Thay đổi | PLA1 | PLA2 | PLA3 |
|---|---|---|---|
| `PlaBattle.SetLevel`, `PlaCameraRig.SetLevel` + `FitView` | | ✔ | ✔ |
| Builder `partial`, `BuildLevel(json, replaceOld)`, font UI → Nunito | | (đã xoá) | ✔ |
| Boss nữ gầm `sfx_Female_Boss_Roar` (`PlaEnemy.roarSfx`, export `isMale`) | | ✔ | ✔ |
| Item giáp: `clothesSkin` (export `skinData`), `PlaHero.SetClothes`, nhặt vũ khí **hoặc** giáp đều `dance_reward` | | ✔ | ✔ |
| VFX nhận điểm `PowerUp_Blue` dưới `Hero/Model/SlotVFX`, bật lại mỗi lần (coroutine tự tắt 1.5s) | ✔ | ✔ | ✔ |
| Orb nhận điểm dùng `PlaPool`, chạm hero là tắt ngay (bỏ chờ 0.3s), `orbHold` 0.1s | ✔ | ✔ | ✔ |
| Tiếng nhận điểm phát ở `PlaHero.ChangePower` (đánh quái + nhặt đồ), clip `sfx_Get_Point` | ✔ | ✔ | ✔ |
| Builder `StripHero` đổi `Sprite-Unlit-Default` → `Sprites-Default` | ✔ | (đã xoá) | ✔ |
| `PlaPrincess`, export kind `princess`, `PlaUi.ShowPopup(title, button, Action)` + `HidePopup`, `PlaHero.Revive` | | | ✔ |
| Boss VFX đòn đánh (`PlaEnemy.attackVfx`, tạo sẵn trong `VFXSlot`), `PlaHero.dieSfx` | | | ✔ |
| Combo B (`stepsB` trong export, `PlaItem.weaponStepsB`, `PlaHero.PickCombo`) | | | ✔ |

VFX đòn đánh quái thường vẫn bỏ (nhẹ). Không pool VFX đòn đánh: `PlaParticleMirror.Fix` đổi dấu thông số mỗi lần spawn, dùng lại object sẽ lật sai.

## 5. Lỗi Luna mới tìm ra

| Vấn đề | Cách xử lý |
|---|---|
| Map không hiện trên Luna (PLA2/PLA3), console `'std430' : invalid layout qualifier` | Map/prefab Hero mới dùng material URP `Sprite-Unlit-Default` (guid `9dfc825a…`) dùng SSBO → WebGL không compile. Đổi sang built-in `Sprites-Default` (`fileID 10754, guid 0000000000000000f000000000000000, type 0`). Đã sửa scene + prefab PLA2/PLA3, builder tự đổi |
| Audio câm trước lần chạm đầu | Chính sách autoplay trình duyệt; Luna tự resume ở lần chạm đầu |
| VFX `URP/Particles/Unlit` (Epic Toon: PowerUp_Blue, SoftPunchMedium) | **Chưa kiểm chứng trên Luna**. Nếu lỗi → đổi sang shader `PLA/Particles/Blend` |

## 6. Việc còn lại

1. User build Luna PLA2 lại → kiểm tra map hiện, PowerUp_Blue, VFX kiếm đỏ, bàn tay popup.
2. Build Luna PLA3 (chọn scene `PLA3_Game` trong cửa sổ Luna): kiểm tra map/công chúa (khung "Help me!" chữ rất nhỏ), VFX boss, combo B, thời lượng (~30s).
3. Creative Luna mới cho PLA2, PLA3; link store; export Unity Ads, đo dung lượng (< 3MB).
4. Dọn PLA3 giống PLA2 (asset không dùng, thư mục PLA1/PLA2 thừa) sau khi chốt scene.
5. Tuỳ chọn: chữ popup thua (`restartTitle`/`restartButton` trên object `Game`, đổi xong bake font lại); bàn tay popup đè chữ "L" của "LET'S RESTART".

## 7. Lệnh hay dùng

```
# export level (PLA3 có princess + combo B + clothesSkin)
cd "/g/Project Unity/HeroWar_PLA3/Tools" && python -I export_level.py "/g/Project Unity/Hero Tower" "Assets/_Game/Data/Configs/Test/PLA_3.asset" "../Assets/_PLA/Data/PLA_3.json"
# chép prefab/asset thiếu
python -I copy_deps.py "/g/Project Unity/Hero Tower" .. "<Assets/...>" --no-scripts --skip Assets/Spine/ --skip Assets/Adverty5/ --skip Assets/_Game/Prefabs/AdVerty/ --skip Assets/_Game/Sprites/Ads/ --skip "Assets/Plugins/Easy performant outline/" --skip Assets/_Game/Prefabs/Particle/Debuff.prefab
# debug build Luna: serve LunaTemp/stage4/develop rồi mở http://127.0.0.1:8765/iframe.html trong browser pane
cd "<project>/LunaTemp/stage4/develop" && python -I -m http.server 8765 --bind 127.0.0.1
```
