# GameManager 3a (Reward Fly + dead code) Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** GameManager chỉ cộng data thưởng; diễn hoạt bay coin/key thuộc UI (`RewardFlyPresenter`); xoá code chết.

**Architecture:** Interface `IRewardFlyPresenter` (Gameplay) — UI implement và tự đăng ký vào GameManager. GameManager bắt đầu fly → cộng data → await fly.

**Tech Stack:** Unity 6000.0, UniTask, Unity CLI (`unity command eval_file`, `run_tests`).

**Spec:** `docs/superpowers/specs/2026-11-04-gamemanager-3a-reward-fly-design.md`

## Global Constraints
- Giữ `LogRewardedAdCompleteForLevel` (ManagerAds dùng).
- Copy tham chiếu scene **trước** khi xoá field cũ.
- Không comment thừa; không commit → báo file.

## Review Focus
- HUD coin không nhảy trước khi coin bay tới (thứ tự start-fly → cộng data) — Play check.
- Presenter thiếu/disabled → data vẫn cộng, Treasure vẫn bật — Play check.
- Restart giữa lúc bay (ct cancel) → `EndManualUpdate` trong finally, HUD đúng số — giữ finally như cũ.
- Đủ 3 key → `_pendingTreasure` + `AllKeysCollectedEvent` vẫn raise — giữ `CheckAllKeysCollected` sau `AddKeyCollected`.
- OnDisable presenter khi GameManager đã huỷ (thoát game) → không NRE (`GameManager.Instance?`).

---

### Task 1: Interface + Presenter + đăng ký
**Files:** Create `Gameplay/Level/IRewardFlyPresenter.cs`, `UI/RewardFlyPresenter.cs`; Modify `Manager/GameManager.cs`.
- [ ] `IRewardFlyPresenter { UniTask PlayCoinFlyAsync(int startValue, int amount, Vector3 worldPosition, CancellationToken ct); UniTask PlayKeyFlyAsync(...same); }` namespace `HeroTower.Level`.
- [ ] `RewardFlyPresenter : MonoBehaviour, IRewardFlyPresenter` (HeroTower.UI) — fields `rewardCollector, coinRewardPrefab, keyRewardPrefab, currencyDisplay (CurrencyDisplay), keyDisplay (KeyDisplay)`; body chuyển từ GameManager; OnEnable/OnDisable đăng ký.
- [ ] GameManager: `SetRewardFlyPresenter(IRewardFlyPresenter)`, `ClearRewardFlyPresenter(IRewardFlyPresenter)`. Compile.

### Task 2: Scene wiring (Editor đang mở)
- [ ] eval_file: tìm `UIManager` trong scene Main, AddComponent `RewardFlyPresenter` (nếu chưa có), gán 3 ref từ SerializedObject của GameManager + `UIManager.CurrencyDisplay` + `InGameUI.RewardKeyDisplay`; mark scene dirty. In ra 5 ref non-null.

### Task 3: Grant + callers + xoá
**Files:** `Manager/GameManager.cs`, `Gameplay/Player/PlayerInteractionHandler.cs`, `Gameplay/State/Player/PlayerEndRoomState.cs`.
- [ ] `GrantCoinRewardAsync(int amount, Vector3 worldPosition, CancellationToken ct)` / `GrantKeyRewardAsync(...)` theo spec; xoá `PlayCoin/KeyRewardFlyAsync`, `WorldToUiPosition`, `_mainCamera`, 3 field fly, code chết.
- [ ] 4 caller đổi tên.
- [ ] Unity CLI recompile + EditMode all PASS; grep sạch.
