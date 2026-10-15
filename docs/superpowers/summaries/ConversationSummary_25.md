# Conversation Summary 25 — Hero Tower (Phase Start Banner, sóng chữ TMP, Relic Intro)

Tiếp nối `ConversationSummary_24.md` (cùng thư mục). Session 2026-10-14 → 10-15, branch `relic-system`. Chỉ ghi hình dạng kỹ thuật để AI tiếp tục.

**Session này:**
- Phase Start Banner thay `PhaseLabelUI` (đã xoá).
- Banner dùng Image fill thay Slider; bật/tắt object con thay vì CanvasGroup.
- `TMPWaveText`: sóng chữ cho label banner.
- Relic Intro (bản đơn giản hoá so với GD 8 bước).
- Ẩn Power + vòng Energy trong lúc Relic Intro.
- Nút tab Relic luôn hiện ở level có relic; khoá nút suốt intro.

**User đã commit hết:** `6e5440c0` (phần summary 24 + banner + sóng chữ), `7ada51b0` (Relic Intro + khoá tab). EditMode **118/118**.

## 0. Quy tắc làm việc (giữ nguyên)

- Tiếng Việt, **xưng "mình", gọi user "bạn"**. Đọc code thật trước khi đề xuất; nhiều lựa chọn thì hỏi; sửa đúng chỗ.
- **Không `git commit`/`git add`**. Cuối việc thì "Báo file".
- Unity MCP: `refresh_unity` (force + compile) → `read_console` lọc error → `run_tests` EditMode.
  - Kiểm type mới bằng `execute_code` (codedom): duyệt `AppDomain.GetAssemblies()` tìm `Assembly-CSharp` rồi `GetType`. `System.Type.GetType("X, Assembly-CSharp")` có lúc trả null dù đã compile.
- Folder thật là `GamePlay/` (git phân biệt hoa thường), không phải `Gameplay/`.
- Encoding: các file có BOM gồm `HomePanel.cs`, `InGameUI.cs`, `DataManager.cs`, `PlayDataEditorSO.cs`, `LevelIntroFlow.cs`, `PlayerController.cs`. Phần lớn file khác là LF, không BOM.

## 1. Luật GD / user chốt

- **Không có Win Popup giữa các phase** (GD ghi nhầm). Vẫn giữ cửa thoát: đi vào cửa → fade → load → camera intro → banner → gameplay.
- **Banner** hiện ở level ≥2 phase. 2 phase: `Phase 1/2` → `FINAL PHASE`, 2 điểm. Mặc định GD xếp 3 phase.
- **Relic Intro** chỉ ở phase 1 (cả khi Restart và Skip intro). Bản đơn giản: ngôi sao hiện tại nút tab → bay lên đầu → VFX player → chờ → bay về nút → thu nhỏ, tắt. Không làm anim gồng/aura.
- Vòng Energy dưới chân (bước 5 GD) = `EnergyRingView` có sẵn, không làm thêm.
- Bấm tab khi chưa có relic → mở panel trống.

## 2. Thứ tự luồng đầu phase (level ≥2 phase)

Camera intro (hoặc Skip / Restart không intro) → HUD enter tween → **Relic Intro** (chỉ phase 1) → **Banner** → tutorial (nếu có) → mở input + countdown + `RelicManager.RunIdleQueue()`.

- Suốt chuỗi: khoá input player, camera, HUD; countdown chưa chạy.
- Level 1 phase: luồng cũ, không đổi.

## 3. Phase Start Banner

- **File:** `UI/PhaseStartBannerUI.cs` (namespace `HeroTower.UI`). Đã xoá `UI/PhaseLabelUI.cs` và chỗ gọi `PhaseLabel.Show` trong `GameManager.EnterNextPhaseFlowAsync`.
- **`UIManager`:** `phaseLabel` → `phaseStartBanner` (+ `PhaseStartBanner`).
- **Ref:**
  - `contentRoot` (bắt buộc): object con chứa text/ảnh, bật lúc chạy, tắt khi xong/huỷ. Root giữ script luôn active.
  - `group` (CanvasGroup, tuỳ chọn): gán thì fade, trống thì bật/tắt ngay.
  - `label`; `sliderImage` (Image, code tự đặt Filled / Horizontal / Left); `dotTrack`; `dots: List<PhaseDot { root, onRoot }>`.
- **Điểm:** con trực tiếp của `dotTrack` thì code đặt anchor X = (i+1)/N. Điểm thừa ẩn. Điểm phase trước bật sẵn.
- **`PlayAsync(phaseIndex, phaseCount, token)`:** fill từ i/N → (i+1)/N → bật điểm + punch → giữ → fade out. Unscaled, `KillAndCancelAwait`, `finally` → ẩn. Có `IsPlaying`.
- **Text:** `phaseFormat = "Phase {0}/{1}"`, `finalPhaseText = "FINAL PHASE"`.
- **Gắn vào `LevelIntroFlow`:** `ShouldPlayPhaseStart()` (= `PhaseRun.IsMultiPhase`) + `PlayPhaseStartAsync(token)` (Relic Intro nếu cần → banner nếu có), dùng ở 2 nhánh:
  - `EnableGameplayInputAfterIntroAsync`: `SetIntroMode(..., enableHudInputOnComplete: !playPhaseBanner)`, sau banner mới `SetGameplayHudInputEnabled(true)` + `EnableGameplayInput()` + `RunIdleQueue`.
  - `CompleteIntroWithTutorialsAsync`: chạy trước tutorial; cuối nhánh `RunIdleQueue` nếu đã chạy.
- **`RelicManager.IsIdleGateOpen`:** chặn khi `PhaseStartBanner.IsPlaying` hoặc `introView.IsPlaying`.

## 4. `TMPWaveText` (UI/TMPWaveText.cs)

- Gắn lên `label` banner. Chạy từ `OnEnable`, trong `LateUpdate`: `ForceMeshUpdate` → cộng offset Y = sin(t·speed − i·charPhaseGap)·amplitude → `UpdateVertexData`.
- `duration` (≤0 = chạy suốt), `settleDuration` giảm biên độ về 0 rồi dừng hẳn (`ForceMeshUpdate` trả phẳng). Unscaled.
- Nằm trong `contentRoot` nên banner tắt là không tốn update.

## 5. Relic Intro

- **File mới:** `UI/Relic/RelicIntroView.cs`. Ngôi sao là **object world** (kèm VFX), không phải UI.
- **Ref:** `star`, `tabButton`, `tabPoint` (tuỳ chọn; trống = tâm nút tab `TransformPoint(rect.center)`), `uiCanvas`, `worldCamera` (trống = `Camera.main`), `headOffset`, các thời gian + ease.
- **Đổi toạ độ:** UI → screen (`RectTransformUtility.WorldToScreenPoint`, camera UI = null vì mọi canvas trong `Main.unity` là Overlay) → `ScreenToWorldPoint` (depth theo player), z = player. Vị trí nút tính lại lúc bay về.
- **`PlayAsync(player, token)`:** `finally` tắt star + `player.RelicIntroVfx`, `player.SetRelicIntroHidden(false)`.
- **`RelicManager`:** `[SerializeField] introView`, `ShouldPlayIntro(phaseIndex)` (= system bật && phase 0 && view có ref), `PlayIntroAsync(token)`.
- **`PlayerController`:** `relicIntroVfx` (đặt sẵn trong `vfxSlot`, tắt), `headAnchor` (trống = `PowerDisplayAnchor`), `SetRelicIntroHidden(bool)`.
- **Lỗi đã sửa:** ngôi sao xuất phát trên đầu player. Nguyên nhân: `RelicTabButton.flyTarget` trong scene trỏ vào object `StaticCanvas/RelicIconFlyView` (gần giữa màn hình). Intro giờ dùng tâm nút. **User cần kiểm/xoá `flyTarget` đó**, vì icon bay khi nhận relic (`RelicIconFlyView`) cũng dùng nó.

## 6. Ẩn Power + vòng Energy trong Relic Intro

- **`PowerDisplay.SetRenderersVisible(bool)`:** ẩn bằng renderer (không SetActive), để `Show()` cập nhật số không bật lại giữa chừng.
- **`EnergyRingView.SetIntroHidden(bool)`:** visible = `_systemEnabled && !_introHidden`.
- **Ẩn:** `RelicManager.BeginRun` gọi `SetRelicIntroHidden(ShouldPlayIntro(0))`, tức ẩn ngay lúc load, trước khi lộ màn hình.
- **Bật lại:**
  - `finally` của intro;
  - `RelicManager.EndRun` (Home / Restart);
  - `EnterPhase` (phase 2/3);
  - level không có intro: `BeginRun` truyền false.

## 7. Nút tab Relic

- **`CurrentRelicsPanel`:** tab hiện khi `IsSystemEnabled && !_isOpen` (bỏ điều kiện ≥1 relic). Nghe thêm `RelicSystemStateChangedEvent`. `Open()` cho mở panel trống.
- **Khoá (`interactable`):**
  - `RelicTabButton.SetInteractable`; `CurrentRelicsPanel.SetTabInteractable` (khoá thì đóng panel nếu đang mở).
  - `LevelIntroFlow.SetRelicTabInteractable` (public static).
  - Khoá ở `LevelTransitionFlow.PrepareLevelTransition` và đầu `PlayIntroAsync`.
  - Mở ở `EnableGameplayInput`, cuối nhánh tutorial, và khi load thất bại.
- **Lý do:** lúc camera intro HUD vẫn nhận input (cho nút Skip). Bấm nhầm tab sẽ mở panel che màn hình.

## 8. Việc user còn phải làm / kiểm

- **Gán ref / setup:**
  - Banner: `contentRoot`, `sliderImage` (cần sprite), `dotTrack`, `dots`; `UIManager.phaseStartBanner`.
  - Relic Intro: `RelicIntroView` (star sorting trên player), `RelicManager.introView`; Player `relicIntroVfx`, `headAnchor`.
  - Xoá / gán lại `RelicTabButton.flyTarget`.
- **Test:**
  1. Phase 1: Power/vòng ẩn từ đầu, ngôi sao ra/vào đúng nút tab, sau đó banner.
  2. Home/Restart giữa intro: Power hiện lại, star/VFX tắt.
  3. Bấm tab trong intro/banner: không mở được.
  4. Phase 2/3: chỉ banner, điểm trước sáng sẵn, phase cuối `FINAL PHASE`.
  5. Level 1 phase: không tab, không intro, không banner, Power bình thường.
  6. Level có tutorial ở phase 1.
- **Lỗi Console thấy lúc user chỉnh scene** (chưa xem, không do code session này):
  - `EnergyRingView.cs:99` `ArgumentNullException` (`GetPropertyBlock` từ `OnEnable`, có thể `_block` null);
  - `PlayerController.cs:248` NRE trong `Update`.
- **Từ summary 24 (chưa xác nhận):**
  - test Relic Book / scroll;
  - gõ `shortDescription`;
  - xoá `RelicTargetingView` Missing Script;
  - gỡ `Level_MP_*` khỏi `LevelDatabase` trước khi build store.

## 9. Còn treo (user nói chưa cần)

- Dính bẫy bom khi có Boom Master vẫn chạy anim hurt.
- `MapNode` nhiều entity vẫn nền đỏ khi có trap bom.
- Text item / ô Reward Room hiện giá trị gốc, chưa tính relic.
- Relic Intro bản đầy đủ của GD (anim gồng, aura) khi có VFX.

## 10. Bước tiếp theo

Chat mới về relic: ở branch `relic-system`, đọc file này trước. Hỏi user kết quả test §8, rồi xử lý phản hồi hoặc việc mới. Không có plan nào đang dở.
