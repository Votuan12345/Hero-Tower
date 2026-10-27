# Inter Native Remote Toggle Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:executing-plans (user chose Native, inline). Steps use checkbox (`- [ ]`) syntax. Do NOT commit (user commits).

**Goal:** Remote key `ads_inter_native_enabled` (bool, default true) chặn mọi Inter Native (fallback + EndCard).

**Architecture:** Thêm trường vào `AdsSegmentConfig`; gate duy nhất ở `ManagerAds.CanShowInterNative()` (EndCardFlow dùng nó qua delegate). QA overlay có toggle đi chung config QA.

**Tech Stack:** Unity 6000.0.73f1, Firebase Remote Config, NUnit EditMode.

**Spec:** `docs/superpowers/specs/2026-10-26-inter-native-remote-toggle-design.md`

## Global Constraints

- Key: `ads_inter_native_enabled`; hằng `KeyInterNativeEnabled`, `DefaultInterNativeEnabled = true`, trường `InterNativeEnabled`.
- Mọi dòng sửa trong `ManagerAds.cs` gắn tag `// [AdsSegment]`.
- Không commit.

## Review Focus

- Remote trả `"TRUE"`, `" false "`, `"1"`, `"0"` → bool.TryParse (sau Trim) nhận true/false không phân biệt hoa thường; `"1"`/`"0"`/rác → default true + warning. Test trong Task 1.
- JSON cũ trong PlayerPrefs không có trường → `true` (C6). Test trong Task 1.
- QA config cũ đã lưu (chưa có trường) → `true`, không vô tình tắt Native. Cùng đường `FromJson`, đã phủ ở Task 1.
- Tắt giữa lúc Native đang hiện → chỉ chặn lần show sau (gate chỉ ở `CanShowInterNative`).
- EndCard khi tắt: `Arm` không bật màn đen, `TryShowAfterMax` trả false → banner hiện lại như Max thường.

---

### Task 1: AdsSegmentConfig + tests

**Files:** Modify `Assets/_Game/Ads/AdsSegmentConfig.cs`; Test `Assets/_Game/Scripts/ToolEditor/Editor/Tests/AdsSegment/AdsSegmentConfigTests.cs`

- [ ] Tests: `Default_Values` thêm `Assert.IsTrue(c.InterNativeEnabled)`; `Parse_AllValid` thêm `"false"` → false; mới `Parse_InterNative_BoolAndFallback` ("TRUE"/" false "/""/"1"/"abc"); `FromJson_OldSavedConfig_KeepsKnownFields` thêm `IsTrue(InterNativeEnabled)`; `RemoteDefaults_Types` Count 4 + `d["ads_inter_native_enabled"] == true`.
- [ ] Code: `ParseBool(getRaw, key, fallback)`; `FromJson` dùng `JsonUtility.FromJsonOverwrite(json, CreateDefault())` để trường thiếu giữ mặc định; `ToRemoteDefaults` thêm bool.

### Task 2: Gate + log

- [ ] `ManagerAds.CanShowInterNative()` thêm `AdsSegmentService.Current.InterNativeEnabled &&` (tag).
- [ ] `AdsSegmentService.ApplyFromRemoteConfig` QA log thêm `interNative=`.

### Task 3: QA overlay

- [ ] `QaSegmentOverlay`: field `_interNative`, toggle trong CONFIG ADS, hiển thị giá trị hiệu lực, `ApplyAds` truyền vào config, `LoadFields` đọc ra.

### Task 4: Verify

- [ ] `unity recompile` 0 lỗi, có và không có `QA_SEGMENT`; EditMode toàn bộ pass cả hai.
