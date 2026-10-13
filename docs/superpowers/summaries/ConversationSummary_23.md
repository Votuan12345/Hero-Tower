# Conversation Summary 23 — Hero Tower (bẫy bom theo ItemDataSO, VFX debuff đặt sẵn, popup relic chờ số Power)

Tiếp nối `ConversationSummary_22.md` (cùng thư mục, nằm trên branch `relic-system`), `docs/superpowers/ConversationSummary_19/20.md`, `Hero Tower/Hero Tower/ConversationSummary_1–18.md`, `AI_CONTEXT.md`, `PROJECT_OVERVIEW.md`. Session 2026-10-07 → 10-08, branch `relic-system`. Chỉ ghi hình dạng kỹ thuật để AI tiếp tục.

**Session này:** xử lý mục 1 ở §5 của summary 22 (bẫy bom phase kế), đổi cách hiện VFX debuff relic, cho popup relic chờ số Power chạy xong. Trả lời 2 câu hỏi về luật (phạm vi Boom Master, thời điểm hiện popup). **Toàn bộ code đã được user commit** trên `relic-system` (`b7b5657c` Phase 3.3, `b4fa1031` Vfx Debuff, `dcfd8b63` Phase 3.4, `e3db40bd` UpdateAddressable). EditMode **116/116**.

> Lúc viết file này, working tree đang ở branch `main` (user đang làm Ads/TapJoy). File này tạo ở working tree hiện tại, chưa commit; nếu cần giữ chung với summary 21/22 thì chuyển sang `relic-system`.

## 0. Quy tắc làm việc (giữ nguyên)

- Tiếng Việt, **xưng "mình", gọi user "bạn"**. Đọc code thật trước khi đề xuất; nhiều lựa chọn thiết kế → AskUserQuestion; sửa đúng chỗ.
- **Không `git commit`/`git add`**, cuối việc "Báo file".
- Unity MCP: `refresh_unity` (force + compile request) → `read_console` error → `run_tests` EditMode. Nếu `refresh_unity` timeout (Editor không focus), kiểm bằng `execute_code` (codedom, reflection) xem field/method mới đã có trong `Assembly-CSharp` chưa.
- Encoding: Edit tool hoặc python `encoding='utf-8', newline=''`, giữ CRLF của file gốc (`ItemDataSO.cs` là LF; `PlayerController.cs` có BOM).

## 1. Bẫy bom: cờ chuyển từ prefab sang `ItemDataSO.isBombTrap`

**Bug (user test 3 phase, P1 và P3 có bẫy bom, P2 không có):** ở P2 Boom Master không ra, trong khi luật là "mechanic có ở phase hiện tại **hoặc phase kế**". Nguyên nhân: `PhaseContentScanner` quét phase kế chỉ đọc `ItemDataSO.prefab`, mà `Boom.asset` để `prefab` trống (dùng `addressablePrefab`) nên không biết là bẫy bom.

**Sửa (bỏ hẳn cờ ở prefab, user đồng ý là thừa):**
- `ItemDataSO.isBombTrap` (`[ShowIf DeBuff]`). `Data/Configs/Items/DeBuff/Boom.asset` đã tick `isBombTrap: 1`.
- `TrapEntity`: bỏ `[SerializeField] isBomb`. `IsBomb => _itemData != null && _itemData.isBombTrap`. `OnEnable` luôn subscribe `RelicAcquiredEvent`/`RunResetEvent` (vì data gán ở `Initialize`, chạy sau `OnEnable` khi lấy từ pool); `RefreshBombVisual` return sớm nếu `!IsBomb`.
- `RelicMechanicClassifier` (trong `MapContentTracker.cs`): bỏ `IsBombTrapPrefab`. `ClassifyItem(data, type, ad)` đọc `data.isBombTrap`, dùng chung cho entity runtime và quét tĩnh.
- Test `MapContentTrackerTests`: helper `TrapItem(bool)` không tạo prefab; `BombTrap_AddressableNoPrefab_CountsBombAndNegativeItem`, `NormalTrap_NotBomb`.
- `Boom.prefab` còn dòng YAML `isBomb: 1` cũ, vô hại (Unity tự xoá khi save lại).

## 2. Giải đáp luật

- **Boom Master:** relic sở hữu theo cả lượt chơi (`EnterPhase` không xoá; chỉ `BeginRun` (level mới, Restart, Home) xoá; Revive giữ). Áp cho mọi bom gặp **từ lúc nhận trở đi**, ở mọi phase sau: `BombHazard` (Bomber) và bẫy `isBombTrap`. Không tính ngược cho bom đã nổ.
- **Lúc popup relic hiện:** giết quái → `GainEnergy` đầy + đủ ≥ 3 relic hợp lệ + chưa đủ 5 relic → chỉ bật `HasPendingPopup`. Popup mở ở lần **Idle** kế tiếp mà `IsIdleGateOpen()` đúng (`RunIdleQueueAsync`: yield 1 frame → Debt → Popup → Last Resort, mỗi lượt Idle tối đa 1 việc UI). Bị chặn thì giữ cờ, mở lại khi chuỗi Debt/Sacrifice/Last Resort xong hoặc đóng Relic Book (đều gọi `RunIdleQueue()`).

## 3. VFX debuff relic (`RelicPowerFeedback`)

- Lần 1: tạo VFX làm con của `vfxSlot` thay vì gốc entity (vị trí giữ ở gốc entity). Thêm `VfxSlot` (fallback `transform`) ở `EnemyEntity` và `PlayerController`. User sau đó bỏ `enemyPopupOffset` khỏi `RelicPowerFeedback`.
- Lần 2 (user chọn vì model to nhỏ khác nhau, vẫn xấu): **VFX đặt sẵn trong prefab**. Field tuỳ chọn `relicDebuffVfx` (GameObject, để tắt, con của `vfxSlot`, chỉnh tay vừa model) + property `RelicDebuffVfx` trên `EnemyEntity` và `PlayerController`. `RelicPowerFeedback.PlayVfx(preset, position, parent)`: có preset → `SetActive(false)` rồi `true`, trả về để `HidePreset` tắt sau `DelayAsync` (kể cả khi bị huỷ); chưa gán → `Instantiate(debuffVfxPrefab)` như cũ. Particle nên bật Play On Awake.

## 4. Popup relic chờ số Power chạy xong

- **Vấn đề:** `PlayerAttackState.ExecuteWinSequence` → `ApplyPower` → `SetPower` (bật `vfxPowerUp` + tween đếm số `powerDuration` 0.35s) → `ChangeState(Idle)` ngay. Popup mở frame sau và `RelicChoosePopup.Show` đặt `timeScale = 0`, làm số và VFX đứng hình.
- **Sửa (user chọn "chờ xong rồi mới mở"):**
  - `PlayerController.IsPowerAnimating` (`_powerTween` active + playing).
  - `RelicManager.popupOpenDelay` (SerializeField, mặc định 0.3s).
  - `RelicManager.WaitPowerFeedbackAsync()`: số không chạy → mở ngay. Đang chạy → `BeginSequence` + khoá input → chờ tween xong → chờ `popupOpenDelay` → `EndSequence` (trả false nếu bị `CancelSequences` thay thế) → `RestorePlayerInput` → trả `IsIdleGateOpen()`.
  - Nhánh popup trong `RunIdleQueueAsync` gọi hàm này trước `TryConsumePendingPopup`; gate đóng trong lúc chờ thì giữ cờ chờ.
- Phương án song song (tween `SetUpdate(true)` + particle unscaled) không chọn.

## 5. Việc user còn phải làm / kiểm

- Gán `relicDebuffVfx` trong prefab Player và từng Enemy (tắt sẵn). Chỉnh `popupOpenDelay` nếu VFX bị cắt hoặc chờ lâu.
- Tick `isBombTrap` cho ItemDataSO bẫy bom khác nếu có (hiện chỉ `Boom.asset`).
- Từ summary 22 (chưa xác nhận đã làm): xoá object `RelicTargetingView` (Missing Script) trong `Main.unity`; kiểm gán `BoosterManager.relicSwordTargeting`, `RelicPowerFeedback.popupPrefab`, `InGameUI.relicBookButton`; gỡ `Level_MP_*` khỏi `LevelDatabase` trước build store.

## 6. Còn treo (từ summary 22 §5, chưa làm)

- Dính bẫy bom có Boom Master vẫn chạy anim hurt.
- `MapNode` nodeDisplay (nhiều entity) vẫn nền đỏ khi có trap bom.
- Text item / ô Reward Room hiện giá trị gốc (chưa qua relic).
- Last Resort finally `ResumeCountdown` cả khi level kết thúc; huỷ kiếm đỏ lúc intro (Restart/Home).
- Hỏi GD: MiniBoss `energyTier` (IV?), Power Growth reset theo phase (hiện không), Risk Rebound giữ qua phase (hiện có).

## 7. Bước tiếp theo

Chat mới về relic: checkout `relic-system`, đọc file này + summary 22 → hỏi user muốn làm mục nào ở §6 hay tính năng mới. Không có plan nào đang dở.
