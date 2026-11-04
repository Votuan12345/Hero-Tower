# Reward EndCard Implementation Plan

> **For agentic workers:** Native, inline (superpowers:executing-plans). Do NOT commit (user commits).

**Goal:** Reward Max đóng xong thì hiện Native EndCard (ID riêng). Bật / tắt bằng key Remote `ads_reward_endcard_enabled`.

**Architecture:** Thêm `InterNativeAd _rewardEndCard` và một instance `AdsEndCardFlow _rewardEndCardFlow` dùng chung `endCardOverlay`. Không sửa `AdsEndCardFlow`.

**Spec:** `docs/superpowers/specs/2026-11-03-reward-endcard-design.md`

## Global Constraints

- Key `ads_reward_endcard_enabled`; `KeyRewardEndCardEnabled`, `DefaultRewardEndCardEnabled = true`, trường `RewardEndCardEnabled`.
- Field Inspector `adRewardEndCardId` (mặc định rỗng). Event `SHOW_ENDCARD_REWARD`, revenue `native_endcard_reward`.
- Mọi dòng sửa trong `ManagerAds` có tag `// [EndCard]`.

## Review Focus

- Đóng Reward sớm: `TryShowAfterMax` vẫn chạy trong Hidden; `CompleteRewardedIfNoReward` không bị ảnh hưởng.
- Reward show lỗi: `Cancel` tắt màn đen, `isAdsShowing = false` như cũ.
- Native EndCard không mở trong 3 giây: Abort → Destroy + reload, `isAdsShowing = false`, banner hiện.
- Closed và CloseClick cùng bắn: chỉ xử lý lần đầu (guard bằng `_rewardEndCardShowing`).
- ID rỗng: không load, `CanShowRewardEndCard` false → luồng Reward y như cũ.

### Task 1: Config + tests
- [ ] `AdsSegmentConfigTests`: Default true; Parse_AllValid "false" → false; `Parse_RewardEndCard_BoolAndFallback`; FromJson cũ → true; RemoteDefaults Count 5.
- [ ] `AdsSegmentConfig`: thêm key / trường / parse (`ParseBool`) / defaults.

### Task 2: ManagerAds
- [ ] Field ID, object, flow (Awake), Tick (Update), Dispose (OnDestroy).
- [ ] Init object trong `InitBridges`, load sau `LoadInterNative()` lúc init; các callback load / retry / opened / closed / failed / paid; `CanShowRewardEndCard`, `ShowRewardEndCard`, `AbortRewardEndCard`, `FinishRewardEndCard`.
- [ ] `ShowRewarded` → `Arm`; Hidden → `TryShowAfterMax` (true thì giữ `isAdsShowing`, không `ShowBanner`); FailedToDisplay → `Cancel`.

### Task 3: Log + QA overlay
- [ ] Log RC thêm `rewardEndCard=`; QA toggle "EndCard Reward".

### Task 4: Verify
- [ ] recompile 0 lỗi + EditMode pass, có và không có `QA_SEGMENT`.
