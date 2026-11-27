# Feature Chat Summary 3 — Hero Tower

Session 2026-11-17, nhánh `relic-system`. Chat "thêm tính năng", nối tiếp `FeatureChat_Summary_2.md`. **Đọc file này trước khi tiếp tục chat feature.**

Nguyên tắc: `C:\Users\VoTuan\.claude\principles\code-architecture-principles.md`. Chuỗi refactor kiến trúc đã đóng (`ArchitectureRefactor_Summary_6.md`). Refactor chỉ làm khi tính năng đụng tới.

**Trạng thái:** mọi việc dưới đây đã được user Play test và commit:
- Level analytics trong `0effdafb`;
- Shop Coin trong `d1962a5e`.

## 1. Đã làm

| # | Việc | File chính | Commit |
|---|---|---|---|
| 1 | Firebase `Level_start` / `Level_end` theo sheet "Event tracking", chạy song song event cũ | `Data/Runtime/LevelAttemptRecord.cs`, `Manager/LevelAnalytics.cs`, hook trong `GameManager` | `0effdafb` |
| 2 | Shop Coin: popup, 6 gói IAP + gói xem ads + Remove Ads, nút "+" trên ô coin | spec `2026-11-17-coin-shop-design.md`, plan `plans/2026-11-17-coin-shop.md` | `d1962a5e` |

### 1.1 Level analytics

**Event**
- `Level_start(level, play_index, lose_index)`
- `Level_end(level, lose_index, result, revive_count, duration [, lose_reason])`
  - `result`: win / lose / quit / exit
  - `lose_reason`: combat / timeout, chỉ có khi thua
- Level gửi lên tính từ 1. Event cũ (`Level_start_N`, `level_complete`…) giữ nguyên.

**Luật (user chốt)**
- Một lượt chơi = 1 start + 1 end; hồi sinh không mở lượt mới.
- `lose` chỉ bắn khi rời popup Lose (Restart / Home). Nếu kill app lúc đang ở popup Lose thì lần mở level sau bắn `lose`.
- Replay hoặc Home giữa trận → `quit`, không tăng `lose_index`.
- `exit`: kill app giữa trận → bắn ở lần `StartLevel` kế tiếp, `duration` = 0.
- Lượt thua đầu tiên: `lose_index` ở `Level_start` = 0, ở `Level_end` = 1.

**Code**
- `LevelAttemptRecord` (trong `PlayerData`) đếm cho level hiện tại; game chỉ đi tiến nên đổi level là reset.
- `DataManager.BeginLevelAttempt` / `MarkLevelAttemptLost` / `MarkLevelAttemptRevived` / `TryEndLevelAttempt` **không save ngay**. User không muốn save tràn lan; dựa vào save khi mất focus / thoát app.
- 9 test `Tests/Level/LevelAttemptRecordTests`.
- Cần đăng ký custom dimension trên Firebase Console để lọc theo `level`, `result`, `lose_reason`.

### 1.2 Shop Coin

**UI**
- Popup riêng `CoinShopPopup`, đặt cạnh RemoveAdsPopup trong `Main.unity`.
- Mở bằng nút "+" (`CoinShopEntryButton` trên `CurrencyDisplay`). Nút đi theo `GameplayHudStateChangedEvent.HudInputEnabled`: ẩn khi load / intro / tutorial / Win / Lose / Treasure. Bấm bị chặn khi `timeScale == 0` (vd. lúc chọn Relic).
- Mở ở Home và trong trận. Khi mở: `timeScale = 0`; khi đóng: trả về giá trị trước đó.
- Remove Ads hiện cả trong trận; mua rồi thì ẩn.

**Data**
- `CoinShopConfigSO` (`Data/Configs/Shop/CoinShopConfig.asset`) chứa gói, nhãn, giá dự phòng, token Adjust, cùng cooldown 1800s / 5 lượt mỗi ngày của gói free (0 = không giới hạn).
- Product id demo `com.count.and.conquer_coinpack_1..5`, chờ id thật.
- `RewardedCoinPackRecord` (trong `PlayerData`): cooldown theo UTC, lượt theo ngày local.
- Coin IAP và coin gói free được **save ngay** (khác analytics).

**IAPManager** (tag `// [CoinShop]`)
- Tải gói coin dạng Consumable từ config. Config gán trong `Loading.unity`.
- Mua xong: `DataManager.GrantPurchasedCoins` → Adjust (nếu có token) → `CoinPackPurchasedEvent`.
- Luồng Remove Ads giữ id `com.count.and.conquer_removeads` (đúng).

**UI placeholder:** prefab `Prefabs/UI/Shop/CoinPackItem.prefab`. Khi có design thì làm lại prefab, code giữ nguyên.

**Test:** 11 test trong `Tests/Data/`. EditMode 766/771 (5 fail GraphToMap có sẵn).

## 2. Lộ trình tính năng (user chốt)

Shop Coin (xong) → **Pet** (đang brainstorm) → Hero skin (sau cùng, phụ thuộc art nặng nhất).

Nguồn: `C:\Users\VoTuan\Downloads\Count and Conquer_Hero Power-Weup.xlsx`, các sheet IAP shop, Pet, Hero, Skin. Id, tên, giá trong sheet là demo.

## 3. Pet — brainstorm đang dở (tiếp tục ở chat sau)

**User đã chốt**
- Mục tiêu đợt này: **bản chơi được với đủ 8 talent theo sheet** + khung code tốt để sau thêm anim / mở rộng talent không phải sửa lại.
- Chức năng pet trong sheet coi như ổn định. Id / tên đặt tạm.
- Chưa có spine pet: thiếu anim thì **log rồi bỏ qua**, gameplay vẫn chạy. User sẽ gắn tạm spine của quái để test.
- Pet luôn đi theo player; mỗi lần trang bị 1 pet; có thể sở hữu nhiều pet.

**Phát hiện từ code**
- 8 talent chia 3 nhóm:

  | Nhóm | Pet | Talent |
  |---|---|---|
  | Vào trận | Frost_fox | +10 power |
  | | Mini_Reaper | diệt 3 quái gần nhất, cộng power cho player |
  | | Dominance_dragon | nổ hết thùng thuốc nổ + −5 power mọi quái, kể cả Boss |
  | Thụ động | Knight_slime | +1 mỗi lần giết |
  | | Mushroom_buddy | chặn đạn quái bắn xa |
  | | pet 7 | bắn thùng nổ từ xa, không cần cung |
  | | pet 8 | quái trong rương không trừ máu |
  | Chặn chết | Red_Phoenix | miễn chết 1 lần |

- Relic có khung hook giống hệt (`Gameplay/Relic/RelicInterfaces.cs`: `IKillRewardModifier`, `IBombValueModifier`, `IOnRevived`, `IOnEnemyKilled`…; mỗi relic là `RelicDataSO` + `RelicRuntime`). **Nhưng Relic chỉ bật ở màn multi-phase** (`RelicManager.BeginRun`: `_systemEnabled = PhaseRun.IsMultiPhase`), còn Pet phải chạy mọi màn → cần đường hook riêng, có thể học theo cách Relic chia hook.

**Câu hỏi đang chờ user trả lời: người chơi có pet bằng cách nào?**
- (a) Chỉ chọn pet trong QA panel / Inspector để test; không mua, không lưu.
- (b) **(mình đề xuất)** Lưu "đã sở hữu / đang trang bị" vào save + màn chọn pet đơn giản; mua tạm thời mở khoá thẳng (QA). Phần lưu này là nền chung cho Hero sau này.
- (c) Đầy đủ: tab Pet trong shop, mua bằng coin / IAP theo sheet.

**Còn hỏi sau khi chốt câu trên:**
- Red_Phoenix "miễn chết 1 lần": hồi sinh tại chỗ, không hiện popup Lose, có tính vào `revive_count` không?
- Thứ tự / thời điểm talent "vào trận" so với intro / banner / Relic Intro.
- Mushroom_buddy chặn mọi đạn quái đánh xa (cả quái Ranged theo data mới) hay chỉ `Range_enemy`?

**Quy trình tiếp:** brainstorm (hết câu hỏi) → 2–3 phương án → user chọn → spec → plan → code.

## 4. Mẹo / sự cố

**Unity CLI khi Editor chạy nền**
- `eval_file` / `recompile` báo "Main thread operation timed out" → nhờ user đưa cửa sổ Unity lên trước.
- Lệnh có thể đã chạy dù báo timeout: kiểm file / scene trước khi chạy lại.
- `run_tests` ngay sau compile hay lỗi "Network error" (domain reload); `unity status --until-ready` rồi chạy lại.
- `run_tests` có `--filter "HeroTower.Tests.Data"` để chạy một nhóm.

**Tạo UI bằng `eval_file`**
- Script idempotent; dừng nếu scene dirty.
- Kiểm `git diff` scene: Unity sắp xếp lại khối YAML khi Save (diff to nhưng không mất object). Kiểm bằng cách so header `--- !u!` bị xoá / thêm.

**Thư mục sinh ra**
- `.superpowers/` ở gốc repo có từ trước; ledger thực thi plan để trong scratchpad cho khỏi thêm file untracked.

## 5. Còn mở

1. Shop Coin: điền product id thật + token Adjust vào `CoinShopConfig.asset`, tạo sản phẩm Consumable trên store; thay UI placeholder khi có design.
2. Có thể rà toàn bộ chỗ gọi `SavePlayerData` / `SaveRelicData` để giảm save thừa (user quan tâm hiệu năng). Chưa làm, chờ user yêu cầu.
3. Mục còn mở từ Summary_2 (art quái súng / trượng, `PlayRangedEnemyHitsAsync` chưa có hitstop…) vẫn còn.
