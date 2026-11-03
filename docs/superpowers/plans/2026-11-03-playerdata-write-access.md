# PlayerData Write Access Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** PlayerData chỉ còn getter + hàm sửa có ý nghĩa; mọi nơi ghi data đi qua DataManager.

**Architecture:** Thêm enum `TutorialId`; PlayerData map enum → 6 field bool cũ (giữ format save). DataManager bọc các hàm sửa (tutorial save ngay; volume/rung giữ hành vi save khi mất focus). Sửa 6 tutorial manager, SettingPopup, AudioManager gọi qua DataManager.

**Tech Stack:** Unity C#, NUnit EditMode (Assembly-CSharp-Editor, không asmdef).

**Spec:** `docs/superpowers/specs/2026-11-03-playerdata-write-access-design.md`

## Global Constraints

- Giữ nguyên tên 6 field serialized `isTutorialDone, isTeleportTutorialDone, isWeaponTrapTutorialDone, isAmbushTutorialDone, isLeverTutorialDone, isPhaseDoorTutorialDone` (save cũ).
- Không comment thừa; không commit (user tự commit) — bước commit thay bằng "báo file".
- Compile/test qua Unity CLI (MCP không dùng).

## Review Focus

- Save cũ đã qua tutorial X → `IsTutorialDone(X)` true (test map đúng field — Task 1).
- `CompleteTutorial` gọi 2 lần không save lại lần 2 (no-op — Task 2).
- Volume ngoài [0,1] → clamp, `IsSoundOn/IsMusicOn` đồng bộ (test — Task 1).
- AudioManager init khi DataManager chưa sẵn → không NRE (giữ guard null như cũ — Task 2).
- `TutorialId` không hợp lệ (cast int lạ) → `IsTutorialDone` false, `CompleteTutorial` không làm gì (test — Task 1).

---

### Task 1: TutorialId + PlayerData API

**Files:**
- Create: `Assets/_Game/Scripts/Data/Runtime/TutorialId.cs`
- Modify: `Assets/_Game/Scripts/Data/Runtime/PlayerData.cs`
- Test: `Assets/_Game/Scripts/ToolEditor/Editor/Tests/Data/PlayerDataTests.cs`

**Interfaces — Produces:**
- `public enum TutorialId { Gameplay, Teleport, WeaponTrap, Ambush, Lever, PhaseDoor }` (global namespace, như PlayerData)
- `PlayerData.IsTutorialDone(TutorialId id) : bool`, `PlayerData.CompleteTutorial(TutorialId id) : void`
- `PlayerData.SetSoundVolume(float)`, `SetMusicVolume(float)`, `SetVibrate(bool)`, `MarkFirstTreasurePopupDone()`
- Getter-only: `IsSoundOn, IsMusicOn, SoundVolume, MusicVolume, IsVibrateOn, IsFirstTreasurePopupDone`. Xoá 6 property `Is…TutorialDone`, xoá `SetCurrency`.

- [ ] **Step 1: Test** (`namespace HeroTower.Tests.Data`, class `PlayerDataTests`):
  - `CompleteTutorial_EachId_OnlyThatIdDone`: với mỗi id, PlayerData mới → `CompleteTutorial(id)` → `IsTutorialDone(id)` true, mọi id khác false.
  - `IsTutorialDone_ReadsLegacyJsonField`: `JsonUtility.FromJson<PlayerData>("{\"isLeverTutorialDone\":true}")` → `IsTutorialDone(TutorialId.Lever)` true, `PhaseDoor` false.
  - `UnknownTutorialId_IsFalseAndNoOp`: `(TutorialId)99` → false, Complete không throw.
  - `SetSoundVolume_Clamps_AndSyncsIsSoundOn`: 1.5 → 1, IsSoundOn true; −1 → 0, IsSoundOn false. Tương tự Music.
  - `SetVibrate_And_MarkFirstTreasure`: SetVibrate(false) → IsVibrateOn false; Mark → IsFirstTreasurePopupDone true.
- [ ] **Step 2:** Implement như Interfaces (switch map vào field; volume logic giữ như setter cũ).
- [ ] **Step 3:** Compile + chạy EditMode filter `HeroTower.Tests.Data` → PASS (compile toàn project sẽ lỗi ở caller cho tới Task 2 — làm Task 2 trước khi chạy).

### Task 2: DataManager + callers

**Files:**
- Modify: `Assets/_Game/Scripts/Manager/DataManager.cs`
- Modify: `Manager/Tutorial/{Gameplay,Teleport,WeaponTrap,Ambush,Lever,PhaseDoor}TutorialManager.cs`
- Modify: `Assets/_Game/Scripts/UI/SettingPopup.cs`, `Assets/_Game/Scripts/Manager/AudioManager.cs`

**Interfaces — Consumes:** Task 1. **Produces:**
- `DataManager.IsTutorialDone(TutorialId) : bool`
- `DataManager.CompleteTutorial(TutorialId)` — đã xong → return; ngược lại complete + `SavePlayerData()`
- `DataManager.SetSoundVolume(float)`, `SetMusicVolume(float)`, `SetVibrate(bool)` — không save ngay
- `SetFirstTreasurePopupDone()` dùng `MarkFirstTreasurePopupDone()`

- [ ] **Step 1:** DataManager thêm hàm trên.
- [ ] **Step 2:** 6 tutorial manager: điều kiện đọc `DataManager.Instance.IsTutorialDone(TutorialId.X)` (giữ guard null hiện có), `MarkTutorialDone()` → `DataManager.Instance?.CompleteTutorial(TutorialId.X)`.
- [ ] **Step 3:** SettingPopup `OnVibrateChanged` → `DataManager.Instance?.SetVibrate(isOn)`.
- [ ] **Step 4:** AudioManager bỏ property `AudioData`; init đọc `DataManager.Instance.PlayerData.MusicVolume/SoundVolume`; `SetMusic/SetSound` gọi `DataManager.Instance?.SetMusicVolume/SetSoundVolume`.
- [ ] **Step 5:** Grep không còn `\.(Is\w*TutorialDone|IsVibrateOn|SoundVolume|MusicVolume|IsFirstTreasurePopupDone)\s*=[^=]` ngoài PlayerData; không còn `AudioData`.
- [ ] **Step 6:** Unity CLI: compile sạch + toàn bộ EditMode PASS.
- [ ] **Step 7:** Báo file cho user + checklist Play (save cũ, volume/rung sau khi thoát vào lại, Delete Save → tutorial hiện + lưu).
