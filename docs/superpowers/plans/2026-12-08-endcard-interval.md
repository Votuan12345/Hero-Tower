# Native EndCard Interval Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** EndCard Inter/Reward chỉ hiện mỗi N lần xem quảng cáo (N từ Remote, mặc định 2).

**Architecture:** Bộ đếm session-only nằm trong `AdsEndCardFlow` (mỗi loại 1 instance), N đọc qua `Func<int>` từ `AdsSegmentService.Current`. `ManagerAds` chỉ truyền N và báo thêm lần Inter Native dự phòng.

**Tech Stack:** Unity C#, NUnit EditMode, Firebase Remote Config (qua AdsSegmentConfig).

**Spec:** `docs/superpowers/specs/2026-12-08-endcard-interval-design.md`

## Global Constraints
- Key: `ads_inter_endcard_interval`, `ads_reward_endcard_interval`; mặc định 2; tối thiểu 1; 0/sai → 2 + warning.
- Không lưu bộ đếm. Sửa ManagerAds gắn tag `// [EndCard]`. Không git add/commit.

## Review Focus
- Remote trả N=1 → đúng hành vi cũ (mọi lần) — test `Interval1_EveryTime`.
- Native chưa sẵn sàng đúng lượt → lượt sau vẫn được (không mất) — test `DueButNotReady_KeepsCount`.
- Max lỗi hiển thị không được đếm — test `Cancel_DoesNotCount`.
- Native timeout không reset — test `Timeout_DoesNotReset`.
- `Func<int>` trả ≤0 → coi như 1 — test `IntervalBelowOne_TreatedAsOne`.

---

### Task 1: Remote keys
**Files:** Modify `Assets/_Game/Ads/AdsSegmentConfig.cs`, `Assets/_Game/Ads/AdsSegmentService.cs` (QA log), Test `Assets/_Game/Scripts/ToolEditor/Editor/Tests/AdsSegment/AdsSegmentConfigTests.cs`
**Produces:** `AdsSegmentConfig.InterEndCardInterval`, `RewardEndCardInterval` (int), `KeyInterEndCardInterval`, `KeyRewardEndCardInterval`, `DefaultEndCardInterval = 2`.
- [ ] Test `Parse_EndCardIntervals_ValueAndFallback`: "3"→3, "1"→1, "0"/"abc"/missing→2; defaults dict contains both keys as `(long)2`.
- [ ] Add consts/fields; parse via `ParseInt(..., DefaultEndCardInterval, 1)`; add to `ToRemoteDefaults`; add to QA log line.

### Task 2: Counter in AdsEndCardFlow
**Files:** Modify `Assets/_Game/Ads/AdsEndCardFlow.cs`, Test `AdsEndCardFlowTests.cs`
**Produces:** ctor `AdsEndCardFlow(GameObject overlay, Func<bool> isNativeReady, Action showNative, Action abortNative, Func<int> interval = null)` (null → 1); `void CountAdWithoutEndCard()`; `int AdsSinceEndCard { get; }`.
- `TryShowAfterMax` (only when armed): count++; count < N → Reset, false; not ready → keep count, false; ready → show.
- `Arm`: overlay on only if count+1 ≥ N and ready. `NotifyNativeOpened` (WaitingNativeOpen) → count = 0. Cancel/timeout don't touch count.
- [ ] Tests: `Interval2_EndCardOnEverySecondAd`, `Interval1_EveryTime`, `DueButNotReady_KeepsCount`, `Cancel_DoesNotCount`, `Timeout_DoesNotReset`, `Arm_NotDue_OverlayOff`, `CountAdWithoutEndCard_Counts`, `IntervalBelowOne_TreatedAsOne`. Existing tests unchanged (default N=1).

### Task 3: Wire ManagerAds
**Files:** Modify `Assets/_Game/Ads/ManagerAds.cs:78-79, 621-626`
- [ ] Pass `() => AdsSegmentService.Current.InterEndCardInterval` / `RewardEndCardInterval` to the two flows.
- [ ] In `ShowInterside` Native fallback branch call `_endCardFlow?.CountAdWithoutEndCard();`.
- [ ] Recompile, run all EditMode tests; report.
