# Feature Chat Summary 5 — Hero Tower (Hero Skin)

Session 2026-11-18 → 19, nhánh `relic-system`. Nối tiếp `FeatureChat_Summary_4.md` (Pet). **Đọc file này trước khi tiếp tục Hero skin.**

Nguyên tắc: `C:\Users\VoTuan\.claude\principles\code-architecture-principles.md`. User tự commit.

Tài liệu: spec `specs/2026-11-18-hero-skin-design.md`, plan `plans/2026-11-18-hero-skin.md`, ledger `.superpowers/sdd/2026-11-18-hero-skin/progress.md` (git-ignored, có mọi Ruling).

## 0. Trạng thái

| Task | Nội dung | Test | Play test |
|---|---|---|---|
| 1 | Đòn Chest + fallback ô trống (Chest→C→A, B→A) | OK | OK |
| 2–3 | `HeroModelView`, tách prefab `Hero_Default` lồng dưới `Player/Model` | OK | OK |
| 4–7 | `HeroDataSO`/`HeroDatabaseSO`/`HeroLoadout`, dịch đồ, anim nền, idle sau đòn, anim mặc đồ, hình item theo hero | OK | OK (4–7) |
| 8 | `ApplyHeroAsync` (Addressables) gọi trước khi load map | OK (Test Runner) | OK |
| 9 | Save `HeroCollectionRecord`, DataManager, popup chọn hero, nút HERO, QA | OK | OK |
| 10 | Hero test (`Hero_Test`, scale 1.25, Sword_1 map sprite = Sword_III) | — | OK |

EditMode 856/861 (5 fail GraphToMap có sẵn). Review cuối (Opus): 0 Critical; I2 đã sửa; minor M1–M8 đã sửa, M10 giữ nguyên; I1 (xoá Hero_Test trước build) còn mở.

## 1. Luật đã chốt (user)

- Hero chỉ khác hình + đòn, không đổi luật. Skeleton riêng mỗi hero (phương án A: prefab Model/hero).
- Cận chiến phản đòn quái rương (đòn **Chest**), tầm xa bắn bẫy (đòn **B**). Mọi hero kể cả mặc định có ô Chest.
- 3 nấc giáp + 3 nấc vũ khí mỗi hero; đồ God riêng mỗi hero (trống = giữ đồ đang cầm, chỉ VFX).
- Item trên map + icon rương đổi hình theo hero (`mapSprite`). UI ngoài trận (Home/Win/Lose/Banner) giữ hero mặc định.
- Mở khoá bằng QA + chọn ở Home; mua IAP + tab Shop chung Pet/Skin để sau.

## 2. Kiến trúc

```
UI (HeroSelectPopup, HeroItemView, nút HERO, QaPanel) → DataManager (HeroCollection), HeroDatabaseSO
GameManager.ApplyEquippedHeroAsync → PlayerController.ApplyHeroAsync(hero, defaultHero, ct)
PlayerController → HeroModelView (prefab hero) ; SetWeapon/SetSkin/God → HeroLoadout (C# thuần)
LevelLoader → IHeroItemVisualTarget (ItemEntity, RewardRoomEntity, EndRoomEntity) ← player.Loadout
```

- **Đồ khoá theo asset hero mặc định** (item trên map trỏ asset đó) → không sửa level, không thêm field tier.
- `Player/Model` = khung (motion root, flip, SlotVFX, Shadow). Hero model là con của Model. Hero khác: Addressables group `Hero_Models`, chỉ 1 model trong RAM.
- `PlayerBaseState.spineAnimator` nay là getter (trước giữ cache).
- Anim nền: `HeroDataSO.locomotion` (`HeroLocomotionTable`); `WeaponAttackSequence.idleAfterAttack` / `moveResumeAnimation`; `WeaponDataSO`/`SkinDataSO.equipAnimation` (chạy trong `ItemCollectInteraction`). Thiếu anim → log 1 lần, dùng mặc định.

## 3. Thêm hero mới (cho art / GD)

1. Prefab hero: nhân bản `Prefabs/Character/Heroes/Hero_Default.prefab` (hoặc dựng mới) — root có `HeroModelView`, `SkeletonAnimation`, `PlayerSpineAnimator`, `SpineAimController`, `PlayerAppearanceController`, `BowVfxAnchor` (BoneFollower), `ArrowWeaponIdle/Fly`. Đánh dấu Addressable (group `Hero_Models`).
2. Bộ anim tối thiểu: `idle`, `move`, `hurt`, `die`, `dance_win`, `dance_reward`, `unshackle`; event `arrow_release`; bone mũi tên / IK khai trên `PlayerSpineAnimator` / `SpineAimController`.
3. Nhân bản `Data/Configs/Hero/Hero_Default.asset` → đổi id, `modelPrefab`, điền cột `hero` cho 7 vũ khí + 4 áo, God, `locomotion`. Inspector báo ô trống.
4. Thêm vào `HeroDatabase.asset`.

## 4. Còn mở

1. ~~Play test Task 8–10~~ → **OK (user, 2026-11-19)**. Checklist cũ: QA "Hero: All" → chọn Test Hero → vào trận (model to 1.25×, Sword I trên map hiện hình Sword III, nhặt vào vẫn dùng đồ Sword 1); đánh thường/Boss/rương/bẫy, God, teleport, multi-phase, revive, win; restart / level kế / về Home đổi lại mặc định; Profiler chỉ 1 model hero.
2. **I1: xoá `Hero_Test` khỏi `HeroDatabase` trước khi build** (asset ở `Data/Configs/Hero/Test/`).
3. Minor **đã sửa + play test OK 2026-11-19**:
   - M1+M2: `PlayerController` xếp hàng `equipAnimation` khi đồ thật sự đổi qua `SetWeapon`/`SetSkin`; `ItemCollectInteraction` và `RewardRoomInteraction` gọi `PlayPendingEquipAnimationsAsync` trước điệu nhảy → đồ từ rương / end room cũng chạy anim, ô có cả vũ khí + giáp chạy cả 2.
   - M3: `ItemEntity.PickItemSpriteRenderer` (bỏ qua renderer ads, có test).
   - M4: load model theo `destroyCancellationToken`, flow bị huỷ chỉ ném sau khi load; dọn handle thừa bằng `AddressableHandleCache.ReleaseAllExcept`.
   - M5/M6: thiếu `defaultHeroModel` / prefab lỗi → log 1 lần mỗi hero, các level sau dùng thẳng hero mặc định.
   - M7: `HeroLoadout.From(hero, logMissing)` — hero mặc định không log (có test). M8: không bind lại model đang dùng.
   - M10 giữ nguyên (cùng mẫu Pet).
4. Đợt sau: UI ngoài trận theo hero, IAP + tab Shop Pet/Skin, kiểu chết theo đòn (Shadow Prince), analytics hero.

## 5. Mẹo Unity CLI (bổ sung)

- `run_tests` có thể kẹt và chặn mọi lệnh Pipeline (eval/status đều timeout) → chỉ khởi động lại Editor mới gỡ được; khi đó nhờ user chạy Test Runner.
- Editor chạy nền: `eval_file` hay báo "Main thread operation timed out" nhưng vẫn chạy → ghi kết quả ra file (`System.IO.File.WriteAllText(@"...")`, nhớ `@` cho đường dẫn Windows) rồi đọc file.
- Script `eval_file` dài: ghi bằng tool Write, tránh heredoc bash (lỗi quote).
- Sau khi sửa code mà Unity chưa focus thì không recompile; Editor.log là nơi đọc lỗi `error CS` chắc chắn nhất.
