# Shadow Prince Hero Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Thêm hero Shadow Prince: lưỡi hái, sách, tay không, áo choàng, combo Boss. VFX lốc xoáy / cầu tím bay tới mục tiêu, bí ngô rơi nổ.

**Architecture:**
- Hero là skin data-driven: `HeroDataSO` + `WeaponDataSO`/`SkinDataSO`, dựng bằng script editor giống Simian.
- Code mới gồm 3 phần:
  - travel cho `WeaponAttackWorldVFXEvent` (pipeline);
  - view tự chạy `PumpkinDropView`;
  - 2 helper C# thuần có test.
- Gameplay không biết view: bí ngô là prefab VFX tự lo vòng đời, hit vẫn theo delay trong data.

**Tech Stack:** Unity, Spine-Unity 4.2, DOTween, UniTask, NUnit EditMode, Unity CLI (`unity command eval_file`, `run_tests`).

**Spec:** `docs/superpowers/specs/2026-12-08-shadow-prince-hero-design.md`

## Global Constraints

- **Không `git add` / `git commit`.** User tự commit. Bước "Commit" của template được thay bằng "báo file".
- Hành vi hero Default / Chrono / Simian và luật cung giữ nguyên. `travelFromCaster = false` thì phải giống hệt code cũ.
- Không thêm singleton, event toàn cục hay DI container. Comment tối thiểu.
- Trước khi `run_tests`, kiểm `Main.unity` có dirty không (CLI có thể tự save scene). Nếu dirty thì hỏi user.
- Không sửa tay `hero_Shadow_prince.json`. Gặp lỗi slot / anim thì báo user.
- Hero id `Shadow_prince`, giá `4.99`, icon `Assets/_Game/Sprites/Icon Skin/Shadow_prince.png`, address `Hero_ShadowPrince`, group `Hero_Models`.

## Review Focus

1. **Hero quay trái:**
   - lốc / cầu vẫn bay đúng từ hero tới quái;
   - lướt sách đi về phía quái, không đi ngược.
   - Kiểm ở Task 4 bằng Play test 2 hướng.
2. **Đòn bị huỷ giữa chừng** (hero chết, đổi phase, rời scene):
   - VFX travel không bay tiếp vào chỗ trống mà tự huỷ;
   - `PumpkinDropView` không lỗi khi object bị Destroy.
   - Test: `WorldVfxTravel` với t ngoài [0,1] bị kẹp (Task 1). View kill tween trong `OnDestroy` (Task 3).
3. **Node nhiều quái:** chỉ một VFX ở `nodePosition`, mọi quái vẫn nhận hit (spec 7b). Kiểm bằng Play test.
4. **Hero khác vẫn dùng world VFX cũ** (`Simian_CloudEngulf`): phải spawn đúng chỗ cũ. Test `SpawnPosition(travel: false)` = anchor + offset (Task 1).
5. **Hit tới sau khi anim kết thúc** (bí ngô ~1.9s, anim sách ~1.37s): attack vẫn chờ hit xong, không trả lượt sớm. Kiểm bằng Play test bí ngô; pipeline đã `WhenAll(hitTasks)`.

---

### Task 1: Helper C# thuần + test

**Files:**
- Create: `Assets/_Game/Scripts/Gameplay/Player/WorldVfxTravel.cs`
- Create: `Assets/_Game/Scripts/Gameplay/Hero/PumpkinDropTimeline.cs`
- Test: `Assets/_Game/Scripts/ToolEditor/Editor/Tests/Hero/WorldVfxTravelTests.cs`, `PumpkinDropTimelineTests.cs`

**Interfaces:**
- Produces:
  - `HeroTower.Player.WorldVfxTravel`:
    - `static Vector3 SpawnPosition(Vector3 anchor, Vector3 caster, Vector3 offset, bool travel)` → travel ? caster + offset : anchor + offset.
    - `static Vector3 Evaluate(Vector3 from, Vector3 to, float t)` → Lerp với t kẹp [0,1].
  - `HeroTower.Hero.PumpkinDropTimeline`:
    - `static float ImpactTime(float appearDuration, float appearTimeScale, float hold, float fall)` = appearDuration / max(appearTimeScale, 0.01) + hold + fall.

- [ ] **Step 1: Viết test fail**
  - `SpawnPosition_NoTravel_IsAnchorPlusOffset`: anchor (5,0,0), caster (1,0,0), offset (0,1,0) → (5,1,0).
  - `SpawnPosition_Travel_IsCasterPlusOffset` → (1,1,0).
  - `Evaluate_ClampsT`: t = −1 → from; t = 2 → to; t = 0.5 → trung điểm.
  - `ImpactTime_Default`: (2.367, 2, 0.1, 0.25) ≈ 1.5335 (±0.001).
  - `ImpactTime_ZeroScale_NoDivideByZero`: trả số hữu hạn.
- [ ] **Step 2:** `AssetDatabase.Refresh()`, `unity command run_tests --mode EditMode`. Mong đợi: lỗi compile / FAIL.
- [ ] **Step 3:** Viết 2 class (static, không MonoBehaviour).
- [ ] **Step 4:** Chạy lại EditMode. Mong đợi: test mới PASS, chỉ còn 5 baseline fail (`TerrainBlockPlanner`×3, `TerrainWriter`×2).

### Task 2: Travel cho world VFX

**Files:**
- Modify: `Assets/_Game/Scripts/Data/SO/Entity/WeaponDataSO.cs` (class `WeaponAttackWorldVFXEvent`, ~dòng 527)
- Modify: `Assets/_Game/Scripts/Gameplay/Player/PlayerAttackPipeline.cs` (`OnStepStarted` ~dòng 72, `ScheduleWorldTargetVFX` / `PlayWorldTargetVFXAsync` ~dòng 273–305)

**Interfaces:**
- Consumes: `WorldVfxTravel.SpawnPosition`, `WorldVfxTravel.Evaluate` (Task 1).
- Produces: field `public bool travelFromCaster;` và `[Min(0.01f)] public float travelDuration = 0.4f;` (ẩn khi `!travelFromCaster`, dùng `ShowIf` như các field khác trong file). Task 4 sẽ set 2 field này.

- [ ] **Step 1:** Thêm 2 field. Tooltip: "Spawn tại chân hero rồi bay tới anchor trong travelDuration. Hit delay tự canh = delay + travelDuration."
- [ ] **Step 2:** Đổi chữ ký thành `ScheduleWorldTargetVFX(WeaponAttackStep step, Vector3 anchorWorldPosition, Transform caster, CancellationToken ct)`.
  - Gọi với `_spine.transform`.
  - Đọc `caster.position` **sau** delay, vì hero có thể đã lướt.
- [ ] **Step 3:** Trong `PlayWorldTargetVFXAsync`, spawn tại `WorldVfxTravel.SpawnPosition(...)`. Nếu travel:
  - mỗi frame (`UniTask.Yield`, `ct`) đặt position = `Evaluate(from, anchor + offset, elapsed / travelDuration)` theo scaled time;
  - `ct` bị huỷ hoặc instance null → `Destroy(instance)` rồi thoát;
  - `autoDestroyAfter` tính từ lúc spawn như cũ.
  - Không travel → giữ nguyên code cũ.
- [ ] **Step 4:** `unity recompile`, đọc console không lỗi, chạy EditMode như Task 1 Step 4.

### Task 3: `PumpkinDropView` + prefab VFX tạm

**Files:**
- Create: `Assets/_Game/Scripts/Gameplay/Hero/PumpkinDropView.cs`
- Create (bằng script Task 4): `Assets/_Game/Prefabs/Character/Heroes/ShadowPrince/Vfx/Shadow_PumpkinDrop.prefab`, `Shadow_PumpkinBoom.prefab`

**Interfaces:**
- Consumes: `PumpkinDropTimeline.ImpactTime`.
- Produces: `PumpkinDropView : MonoBehaviour`.
  - `[SerializeField]`: `SkeletonAnimation pumpkin`, `GameObject explosionPrefab`, `float dropHeight = 4f`, `float appearTimeScale = 2f`, `float hold = 0.1f`, `float fall = 0.25f`, `float explosionLifetime = 1f`.
  - Hằng tên anim `vfx_xh_bingo` / `idle_bingo`.
  - `public float ImpactTime` (getter, gọi `PumpkinDropTimeline` với độ dài thật của anim). Build script dùng nó để tính hit delay.

- [ ] **Step 1:** Viết view. Thứ tự trong `Start`:
  1. Đặt `pumpkin` ở local y = `dropHeight`.
  2. Phát `vfx_xh_bingo` với `TimeScale` = `appearTimeScale`, rồi `idle_bingo` loop.
  3. Sau `appear + hold`: `DOLocalMoveY(0, fall).SetEase(Ease.InQuad)`.
  4. Xong thì spawn `explosionPrefab` tại `transform.position`, huỷ sau `explosionLifetime`, rồi `Destroy(gameObject)`.
  5. `OnDestroy` kill tween.
  - Theo scaled time.
- [ ] **Step 2:** recompile, console sạch.

### Task 4: Build script dựng hero + data đòn

**Files:**
- Create: `docs/superpowers/scripts/shadow_build.cs`. Mẫu: `simian_build.cs`, chạy bằng `unity command eval_file`, idempotent, log WARN thay vì throw.
- Create:
  - `Assets/_Game/Prefabs/Character/Heroes/ShadowPrince/Hero_ShadowPrince.prefab` (+ thư mục `Vfx/`);
  - `Assets/_Game/Data/Configs/Hero/ShadowPrince/{Hero_ShadowPrince, Weapon_Scythe_Shadow, Weapon_Book_Shadow, Weapon_Unarmed_Shadow, Skin_Original_Shadow, Skin_Armor_Shadow}.asset`.
- Modify: `HeroDatabase.asset`, Addressables group `Hero_Models`.

**Interfaces:**
- Consumes: field travel (Task 2), `PumpkinDropView.ImpactTime` (Task 3).

**Script làm theo thứ tự:**

- [ ] **Step 1: Prefab.**
  - Copy `Hero_Default.prefab` như Simian; skeleton `hero_Shadow_prince_SkeletonData`.
  - Skin đầu `clothes/khong_ao_choang`, idle `idle`.
  - Kiểm đủ anim (log WARN nếu thiếu).
  - **Probe slot:** với `luoi_hai` và `quyen_sach`, trong `idle` / `move` / `dance_win` / `dance_reward` / `die` / `unshackle` / `hurt`, slot vũ khí có attachment không. Ghi kết quả vào log để báo user.
- [ ] **Step 2: VFX prefab tạm** trong `ShadowPrince/Vfx/`, mỗi cái sorting `VFX`, tự huỷ:
  - `Shadow_Tornado`: SkeletonAnimation `vfx_attack2` loop.
  - `Shadow_SpinRing`: `vfx_attack3` 1 lần.
  - `Shadow_PumpkinBoom`: `bi_ngo_no/eff_vet_no`.
  - `Shadow_PumpkinDrop`: con `Pumpkin` = SkeletonAnimation `vfx_attack_bingo` + `PumpkinDropView` (explosion = Boom).
  - `Shadow_Orb`: tạm dùng prefab Epic Toon FX trong `Prefabs/Combat/Missiles/Shadow/`.
  - Nổ cầu: `Explosions/ShadowExplosion/`.
  - Codex xong thì thay prefab trong data.
- [ ] **Step 3: Weapon.**
  - **`Weapon_Unarmed_Shadow`**: copy Unarmed mặc định, skin `weapon/tay_khong`.
  - **`Weapon_Scythe_Shadow`** (Sword, skin `weapon/luoi_hai`, `mapSprite` `Sprites/Weapon/Shadow/Shadow_vk1`):
    - A = `anim_tam_gan/attacks_1`, hit 1.0 (copy hit nặng Sword_1 A).
    - B = Trap = `attacks_2`: hit 1.25; world VFX `Shadow_Tornado` delay 0.85, travel 0.4, offset y 0.
    - Chest = `attacks_3`: hit 1.3; vfxEvent `Shadow_SpinRing` delay 0.067. Offset / scale đo sau bằng cách đo của Simian.
    - C = 3 step `attacks_1` (hit 1.0) → `attacks_3` (hit 1.3) → `attacks_2` + lốc (hit 1.25). Hit cuối dùng feel Boss như hit Boss mặc định.
  - **`Weapon_Book_Shadow`** (Bow, skin `weapon/quyen_sach`, `mapSprite` `Shadow_book`, mọi sequence `usesProjectileFlightTiming = false`, mọi step `disableAim`):
    - Bí ngô = 2 step:
      1. `anim_tam_xa/attack1.1`: motion Tween lướt tới 2 unit, delay 0.1, 0.2s, cùng quy ước dấu với step 1 `Weapon_Cloud_Simian`; world VFX `Shadow_PumpkinDrop` delay 0.4; hit = 0.4 + `ImpactTime`.
      2. `attack1.2`: `ReturnToOrigin` 0.25s.
    - Cầu = 2 step:
      1. `attack2.1`: lướt như trên; world VFX `Shadow_Orb` delay 0.45, travel 0.35, offset y 1; hit 0.8, `hitVfxPrefab` = ShadowExplosion.
      2. `attack2.2`: ReturnToOrigin.
    - A = Trap = bí ngô; B = Chest = cầu; C = cầu (2 step) + bí ngô (2 step).
  - Equip anim: để trống.
- [ ] **Step 4: Skin.** `Skin_Original_Shadow` = `clothes/khong_ao_choang`, `Skin_Armor_Shadow` = `clothes/co_ao_choang` (`mapSprite` `Shadow_ao_choang`). Skin 1/2/3 → Armor.
- [ ] **Step 5: Hero.**
  - `Hero_ShadowPrince`: id / giá / icon theo Global Constraints, displayName `Shadow Prince`.
  - Sword 1/2/3 → Scythe, Bow 1/2/3 → Book, Unarmed → Unarmed.
  - Locomotion:
    - mặc định `idle` / `move`;
    - weapon = Bow: idle `anim_tam_xa/idle_co_sach`, move `move`.
  - Home: skins `clothes/co_ao_choang` + `weapon/luoi_hai`, idle `idle`.
  - Thêm vào `HeroDatabase`, Addressable `Hero_ShadowPrince`.
  - Shop: làm theo cách Chrono/Simian (đọc `skin-shop-home` summary); `productId` trống.
- [ ] **Step 6:**
  - Chạy script; log sạch, chỉ có WARN đã biết.
  - Chạy `HeroDatabaseTests` / `HeroLoadoutTests` + toàn bộ EditMode như Task 1 Step 4.
  - Báo log probe slot cho user.

### Task 5: Brief texture cho ChatGPT

**Files:** Create `docs/superpowers/vfx-briefs/shadow_prince/`:
- `BRIEF_scythe_jump_trail.md`: vệt gió + sáng đầu lưỡi hái.
- `BRIEF_purple_orb.md`: cầu tím + nổ tím.
- `BRIEF_book_souls.md`: linh hồn quanh sách. Chỉ viết nếu probe Step 1 thấy slot `001` không có hình linh hồn.

- [ ] **Step 1:** Viết brief theo dạng các brief cũ (tiếng Anh, palette tím/cam theo `vfx_attack2` / `vfx_attack_bingo`, kích thước, số frame, nền đen / alpha).

### Task 6: Kiểm tra + bàn giao

- [ ] Chạy toàn bộ EditMode. Mong đợi: chỉ 5 baseline fail.
- [ ] Viết `docs/superpowers/summaries/FeatureChat_Summary_24.md` (file mới / sửa, quyết định, Play test checklist theo spec §9). Cập nhật memory.
- [ ] Báo user danh sách file + checklist Play test, không commit.
