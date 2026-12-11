# Feature Chat Summary 27 — Chrono nỏ + dọn asset, Khỉ bậc 2/3

Session 2026-12-11, nhánh `relic-system`. Chat trước: `FeatureChat_Summary_26.md` (Shadow Prince). Chrono bậc 2/3 có spec `specs/2026-12-11-chrono-knight-tiers.md`.

Trạng thái:
- **CHƯA commit**, Play test chưa làm hết.
- EditMode test do user chạy. Các test fail không liên quan:
  - `LevelDatabaseValidation` vẫn chờ 83 level, nay có 100;
  - `BalanceApply` lỗi Undo;
  - 5 test GraphToMap Terrain fail từ trước.

## 1. Chrono Knight — nỏ (bow bậc 2/3)

### Lỗi "bắn đạn ma"
- Prefab Chrono cấu hình theo súng: `releaseEventName = stard_attack` và luôn bắn từ đầu nòng.
- Nỏ dùng anim cung (event `arrow_release`) nên không bao giờ thả tên.

**Code (mới):**
- `WeaponDataSO`:
  - `releaseEventOverride` (trống = event mặc định của hero);
  - `launchOrigin`: enum `BowLaunchOrigin { HeroDefault, LaunchPoint, NockedArrow }`.
- `PlayerSpineAnimator`:
  - `SetWeaponArrowVisual` lưu 2 giá trị theo vũ khí đang cầm;
  - `ReleaseEventName` và `LaunchFromLaunchPoint` đọc từ vũ khí trước, rồi mới tới prefab.
- Data: nỏ = `arrow_release` + `NockedArrow`. Súng để trống, chạy như cũ.
- Test `ToolEditor/Editor/Tests/Hero/ChronoCrossbowWeaponDataTests.cs`.

### VFX nỏ
- Script `scripts/chrono_tiers_crossbow_vfx.cs`. Ghi đè prefab tại chỗ nên GUID không đổi.
- Mũi tên = sprite `ten.png` đúng kích thước. Lớp phụ:
  - aura tím ở đầu pha lê;
  - glow additive dọc thân (nằm dưới sprite);
  - trail 2 lớp (lõi trắng + tím);
  - gió xoắn tím (giữ từ IceArrow);
  - vòng rune đồng hồ theo đường bay;
  - sao vàng rơi.
- Lúc bắn: prefab `Chrono_BoltRelease` (sao vàng + vòng rune).
- Đã bỏ trail xanh trên người và VFX tụ: user tự xoá các step `vfxEvents`.
- Ảnh: `vfx-briefs/chrono_tiers/preview_crossbow_bolt.png` (đặt cạnh mũi tên băng để so).

### Dọn asset
- 103 file không dùng đã chuyển vào thùng rác qua AssetDatabase:
  - cả thư mục `Chrono Knight/Vfx/`;
  - bộ Shot_*/Combo_*/Wing_*;
  - các bản kiếm thử cũ;
  - texture Codex cũ (chop/dome/dust/...).
- Giữ lại `M_chrono_debris_2x2.mat` + `chrono_debris_2x2.png`: đây là material gốc mà các script tier copy ra.
- Các script cũ `chrono_chop*` và gun/sword build không chạy lại được nữa.

## 2. Divine Simian (Khỉ) bậc 2/3

### Bước 0: lỗi do 2D xuất lại Spine
2D không sửa được file Spine gốc, nên **mỗi lần xuất lại phải chạy**:
```
python docs/superpowers/scripts/simian_json_fixes.py
```
- Script chạy lại an toàn. Nó đổi key màu gậy `gay_nhu_y_fr` từ `rgb` sang `rgba`, alpha ff (sửa lỗi mất gậy ở `attack1`).
- Giáp `co_giap` đã đổi thành `clothes/giap1/2/3`.
- `cloud_ride` mất khi xuất lại: anim di chuyển khi cưỡi giờ dùng `anim_skin_new/idle`, không cần sửa json.
- Lỗi gậy mất khi `move`/`dance`: 2D đã sửa (slot `hand` mặc định = `hand3`).

### Bước 1: data
- Script `scripts/simian_tiers_data.cs`. Prefab đã có thì không động vào.
- User đã đổi tên asset bậc 1: `Weapon_Cloud_Simian1`, `Skin_Armor_Simian_1`, `Simian_CloneAttack_1`, `Sword1_`/`Armor1_`/`Bow1_`, `Simian_Cloud1`.
- Gậy 2/3 = `gay_nhu_y2` (trúc xanh) và `gay_nhu_y3` (vàng). Có thêm `Simian_CloneAttack_2/3` để phân thân cầm đúng gậy.
- Giáp 2/3 = `giap2/3`, icon `khan2/3`.
- Đồ cưỡi 2/3:
  - `Weapon_Cloud_Simian_2/3`;
  - mount `Simian_Cloud2` = **đài sen**, `Simian_Cloud3` = **hồ lô**.
- **Code:** `WeaponMountView` thêm `visualOffset` và `visualScale`, chỉnh được ngay lúc Play.
  - User đã tự chỉnh: sen `sortingOffset -1`, offset (0.28, -0.35), scale 1.2; hồ lô offset (-0.78, -0.6), scale 1.3.

### Bước 2: VFX
- **Đổi màu:** `scripts/simian_tiers_recolor_tex.py` rồi `scripts/simian_tiers_vfx.cs`.
  - Kết quả là `Particle Systems/Tiers/vfx_attack*_T2/_T3`, đã nối vào Staff_2/3 và Cloud_2/3.
  - Gậy: T2 xanh ngọc; T3 vàng kim, phần tối đỏ son.
  - Nắm đấm `attack4`: T2 hồng sen; T3 vàng đỏ.
- **Lớp phụ:** `scripts/simian_tiers_accents.cs`. **Chạy sau `simian_tiers_vfx.cs`**, vì script đó dựng lại prefab và làm mất lớp phụ.
  - Gậy T2: lá trúc. Gậy T3: mây cát tường + tia lửa.
  - `attack4.1` T2: cánh sen. T3: xoáy vàng + tia lửa.
  - Trap: `Cloud/Simian_LotusEngulf` (sen khép) và `Simian_GourdEngulf` (hồ lô hút).
  - Khi bay: con `FlyTrail` gắn vào `WeaponMountView.flyOnly` của sen/hồ lô.
- Texture Codex ở `Texture/VFX/Hero/DivineSimian/Tiers/`. Brief: `vfx-briefs/simian_tiers/BRIEF_simian_tier_accents.md`.
- Ảnh: `vfx-briefs/simian_tiers/preview_*.png`.

## 3. Việc còn mở
- Play test Chrono:
  - nỏ: mũi tên, loé lúc bắn, aim;
  - súng không đổi hành vi;
  - kiếm và giáp bậc 2/3.
- Play test Khỉ bậc 2/3: đổi đồ, đủ các đòn, Trap, khi bay (`FlyTrail` có thể thưa, chỉnh `Rate over Distance`).
- **Lớp phụ của nắm đấm `vfx_attack4.1_T2/_T3`** bung ở tâm flipbook khoảng giây 1,0, còn cú trúng ở giây 0,8 (step `attack4` của đòn Boss đồ cưỡi). Có thể lệch cả thời điểm lẫn vị trí: căn lại nếu user thấy lệch.
- Test `LevelDatabaseValidation` cần đổi số level mong đợi lên 100, nếu user xác nhận.
