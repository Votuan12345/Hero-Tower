# PlayerData write access — Design (Refactor bước 1)

Ngày: 2026-11-03 · Branch: `relic-system` · Kích thước: thay đổi nhỏ.

## Mục đích

Áp quy tắc Data của dự án: PlayerData chỉ cho **đọc** qua getter, mọi thay đổi đi qua **hàm có ý nghĩa** của DataManager. Không còn class nào gán thẳng field/property của PlayerData. Đây là bước đầu tiên trong chuỗi refactor (sau đó: LevelTimer tách khỏi InGameUI → GameManager → PlayerController → PlayerInteractionHandler), dùng để chốt "khuôn" Data.

## Hiện trạng (vi phạm)

- 6 tutorial manager tự gán `dataManager.PlayerData.IsXxxTutorialDone = true` rồi tự `SavePlayerData()`.
- `SettingPopup` (UI) gán `PlayerData.IsVibrateOn`.
- `AudioManager` giữ field `AudioData = DataManager.Instance.PlayerData` và gán `MusicVolume` / `SoundVolume`.
- `DataManager.SetFirstTreasurePopupDone` dùng setter `IsFirstTreasurePopupDone`.
- `PlayerData.SetCurrency` không ai gọi; `IsSoundOn` / `IsMusicOn` có setter nhưng không ai dùng.

## Mục tiêu / Không làm

- Mục tiêu: PlayerData **không còn public setter**; các chỗ trên gọi qua DataManager.
- Không làm: không ẩn `DataManager.PlayerData` (21 file đang đọc — để bước riêng sau); không đổi format save; không đổi hành vi game.
- Anti-goal: người chơi cũ bị mất tiến độ tutorial / setting.

## Phương án (đã chọn A)

| | Cách | Trade-off |
|---|---|---|
| **A ✔** | enum `TutorialId` + `IsTutorialDone(id)` / `CompleteTutorial(id)` | Giữ 6 field bool → save cũ nguyên vẹn; thêm tutorial = 1 enum + 1 field + 1 case. Tốn 1 enum + switch. |
| B | Mỗi tutorial 1 cặp hàm riêng | Dễ đọc từng dòng nhưng DataManager +12 hàm, dễ copy sai. |
| C | `List<string>` tutorial đã xong | Gọn nhất nhưng cần migration save — rủi ro không đáng. |

User chọn **A**.

## Thiết kế

### TutorialId (file mới, cạnh PlayerData — `Data/Runtime/TutorialId.cs`)
`Gameplay, Teleport, WeaponTrap, Ambush, Lever, PhaseDoor` (tên khớp field hiện có).

### PlayerData
- Bỏ 6 property `IsXxxTutorialDone` → thay bằng `bool IsTutorialDone(TutorialId id)` và `void CompleteTutorial(TutorialId id)` (switch map vào 6 field bool cũ; giữ nguyên tên field → JSON cũ đọc đúng).
- `IsVibrateOn`, `SoundVolume`, `MusicVolume`, `IsSoundOn`, `IsMusicOn`, `IsFirstTreasurePopupDone`: chỉ còn getter.
- Thêm hàm sửa: `SetSoundVolume(float)`, `SetMusicVolume(float)`, `SetVibrate(bool)`, `MarkFirstTreasurePopupDone()` (giữ logic clamp + đồng bộ `isSoundOn/isMusicOn` như setter cũ).
- Xoá `SetCurrency` (không dùng).

### DataManager
- `bool IsTutorialDone(TutorialId id)`; `void CompleteTutorial(TutorialId id)` — no-op nếu đã xong, ngược lại set + `SavePlayerData()` (giữ hành vi "save ngay" của tutorial hiện tại).
- `SetSoundVolume`, `SetMusicVolume`, `SetVibrate` — **không** save ngay (giữ hành vi hiện tại: save khi mất focus / quit).
- `SetFirstTreasurePopupDone` gọi `PlayerData.MarkFirstTreasurePopupDone()` (hành vi giữ nguyên, không save ngay).

### Nơi gọi
- 6 tutorial manager: đọc `DataManager.IsTutorialDone(TutorialId.X)`, ghi `DataManager.CompleteTutorial(TutorialId.X)`; xoá đoạn tự `SavePlayerData()`.
- `SettingPopup`: `DataManager.Instance.SetVibrate(isOn)`.
- `AudioManager`: bỏ field `AudioData`; đọc volume ban đầu từ `PlayerData` lúc init; `SetMusic/SetSound` gọi `DataManager.Instance?.SetMusicVolume/SetSoundVolume`.
- `VibrationManager`, `SettingPopup` (đọc) giữ nguyên getter.
- Editor tool `PlayDataEditorSO` / `SaveDataEditorSO` thao tác field serialized (Odin) → không ảnh hưởng; kiểm tra compile.

## Quy ước code
- Theo style hiện có; không thêm comment thừa (chỉ comment chỗ thật sự quan trọng).
- Không commit — user tự commit; cuối việc báo file.

## Kiểm tra
- Compile sạch (Unity MCP hiện mất kết nối → user mở Unity kiểm tra console).
- Grep: không còn `\.(Is\w*TutorialDone|IsVibrateOn|SoundVolume|MusicVolume|IsFirstTreasurePopupDone)\s*=` ngoài PlayerData.
- Play: save cũ đã qua tutorial → tutorial không hiện lại; chỉnh volume/rung → thoát vào lại vẫn giữ; tutorial mới (Delete Save) → hiện và lưu đúng.
