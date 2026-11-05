# GameManager 3b-1 (Result screens + Fade/Home events) Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** GameManager không còn mở popup / gọi FadeUI / ShowHome / HideLoadingLevel; UI phản ứng qua event, fade qua `IScreenFader`.

**Architecture:** 4 event mới + `IScreenFader`; `LevelResultPresenter` (UI) giữ luồng popup kết quả; UIManager nghe Home/LoadCanceled và đăng ký fader.

**Tech Stack:** Unity 6000.0, UniTask, EventBus, Unity CLI.

**Spec:** `docs/superpowers/specs/2026-11-04-gamemanager-3b-ui-events-design.md`

## Global Constraints
- Chỉ đụng nhóm 1 + 2 trong GameManager; nhóm 3 để 3b-2.
- Copy `offerPopupDelayAfterWinShown` sang presenter trước khi xoá field.
- Comment chỉ ở chỗ phức tạp; không commit → báo file.

## Review Focus
- Treasure: `HasTreasure` lấy từ `_pendingTreasure` lúc raise, rồi clear — level sau không hiện lại.
- Không có fader (UIManager chưa Awake) → GoHome/Revive vẫn chạy, không NRE.
- Offer/Rate đang chờ khi Restart/Home → bị huỷ (LevelStarted/HomeEntered/OnDisable).
- Lose popup Revive bấm 2 lần → `Revive()` đã có guard `_reviveCount`.
- `HomeEnteredEvent` raise đúng chỗ cũ (sau unload, trước fade out).

---

### Task 1: Event + interface + presenter
**Files:** Modify `Gameplay/GameEvents.cs`, `UI/FadeUI.cs`, `Manager/UIManager.cs`, `Manager/GameManager.cs` (chỉ thêm `SetScreenFader`, `Revive()`); Create `Gameplay/Level/IScreenFader.cs`, `UI/LevelResultPresenter.cs`.
- [ ] `LevelWonEvent { int NextLevelId; int CoinEarned; bool HasTreasure; }`, `LevelLostEvent { bool CanRevive; }`, `HomeEnteredEvent`, `LevelLoadCanceledEvent`.
- [ ] `IScreenFader { UniTask FadeInAsync(float duration, float delay); UniTask FadeOutAsync(float duration, float delay); }` (HeroTower.Level); FadeUI explicit impl.
- [ ] UIManager: Awake `GameManager.Instance?.SetScreenFader(fadeUI)`; OnEnable/OnDisable subscribe Home→ShowHome, LoadCanceled→HideLoadingLevel.
- [ ] Presenter theo spec. Compile.

### Task 2: Scene
- [ ] eval_file: AddComponent `LevelResultPresenter` lên UIManager, copy `offerPopupDelayAfterWinShown` từ GameManager; in giá trị.

### Task 3: GameManager
- [ ] WinFlow raise `LevelWonEvent` (+clear `_pendingTreasure`); 2 chỗ Lose raise `LevelLostEvent`; GoHome dùng `_screenFader` + raise `HomeEnteredEvent`; Revive ×2 dùng `_screenFader`; 2 HideLoadingLevel → `LevelLoadCanceledEvent`.
- [ ] Xoá hàm/field popup theo spec; `OnDisable` bỏ `CancelPendingPopupsAfterWin`.
- [ ] Recompile + EditMode PASS; grep `UIManager` trong GameManager chỉ còn nhóm 3.
