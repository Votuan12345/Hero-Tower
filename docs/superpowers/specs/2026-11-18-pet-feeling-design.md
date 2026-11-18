# Pet Feeling — Design (2026-11-18)

Chat tính năng, nhánh `relic-system`. Nối tiếp Pet (`specs/2026-11-17-pet-system-design.md`, `summaries/FeatureChat_Summary_4.md`). Nguyên tắc: `C:\Users\VoTuan\.claude\principles\code-architecture-principles.md`.

Ký hiệu: **(user chốt)** = user đã quyết; **(đề xuất)** = mình tự quyết, user kiểm khi đọc.

## 1. Mục đích

Chức năng 8 pet đã chạy đúng (user Play test 2026-11-18), nhưng chưa có "feeling". Mục tiêu: mọi việc pet làm phải **nhìn thấy rõ**, để người chơi biết ngay "pet của mình vừa làm việc này" **(user chốt)**.

Mỗi khoảnh khắc đi theo thứ tự: pet diễn anim → tới event spine `hit` → hiệu ứng xảy ra kèm popup số / chữ + VFX + SFX / rung.

Art spine pet chưa có. Code chuẩn bị đủ ô cấu hình để art về chỉ cần gắn vào asset. Hiện tại dùng spine quái tạm thì vẫn chạy được nhờ thời gian dự phòng.

## 2. Mục tiêu / không làm / tránh

**Mục tiêu**
- **Event `hit`:** mỗi anim có hiệu ứng có 1 event tên chung `hit` **(user chốt)**. Asset có ô đổi tên riêng cho từng anim.
- **Popup** **(user chốt)**:
  - pet cộng power cho player → **"+N" xanh lá** trên đầu player;
  - pet trừ power quái → **"−N" đỏ** trên đầu quái, kèm **VFX debuff có sẵn** của quái.
- **Popup "BLOCK"** khi Mushroom / pet 8 chặn đòn **(đề xuất)**.
- **Mỗi khoảnh khắc có ô cấu hình:** SFX, rung máy, rung camera, VFX. Để trống thì bỏ qua.
- **Knight:** hiện 1 viên sáng cho **mỗi quái** bị giết (sửa mục nhỏ còn nợ từ Summary_4).

**Không làm**
- Đổi luật / số liệu talent.
- Popup cho nguồn khác (item, relic, booster).
- Làm art, VFX, SFX thật.

**Tránh**
- Hiệu ứng (cộng power, giết quái…) xảy ra trước khi anim tới `hit`, nếu anim có event.
- Thiếu anim / event / VFX / SFX làm treo flow hoặc mất hiệu ứng gameplay. Hiệu ứng gameplay **luôn** xảy ra.
- Pet / Gameplay gọi UI. Popup là object trong world (TextMeshPro), giống popup damage hiện có của player.
- Popup hiện số khác với số power thật thay đổi.

## 3. Hiện trạng code

- **`DamagePopupView`** (prefab world TextMeshPro, bay lên rồi mờ):
  - chỉ có `Play(int amount, ...)` → "−N" màu `damageColor`;
  - player dùng qua `PlayerDamagePopupController.ShowDamage` (pool, `spawnAnchor` + `spawnOffset`);
  - relic dùng qua `RelicPowerFeedback` (UI presenter) để hiện "−N" trên quái + VFX debuff.
- **VFX đặt sẵn:**
  - `EnemyEntity.RelicDebuffVfx` / `PlayerController.RelicDebuffVfx`: object đặt sẵn trên prefab, chỉnh vừa từng model; bật lại từ đầu bằng `SetActive(false)` rồi `SetActive(true)`;
  - player có `vfxPowerUp`, bật khi `SetPower(..., isVfx: true)`.
- **Event spine:** hero / quái nghe `AnimationState.Event` và so tên (`EnemySpineAnimator.PlayShootAsync`: `arrow_release`).
- **Feedback chung:** `AudioManager.PlaySFX(clip)`, `EventBus<CameraShakeRequestedEvent>` (`CameraShakeType`, có `None`), `EventBus<VibrationRequestedEvent>` (`VibrationType` Light / Medium / Heavy, không có None).
- **Pet:** `PetController.PlayAnimAsync(role, ct)` chờ anim xong (Complete / Interrupt / End). Thiếu anim thì return ngay.

## 4. Phương án

| | Cách | Đánh đổi |
|---|---|---|
| **A (chọn)** | Ô cấu hình feedback theo vai trò anim nằm trong `PetDataSO`. `PetController` có `PlayAnimAsync(role, ct, onHit)` và pool popup riêng. Talent gọi `onHit` để làm hiệu ứng | Ít file. Mỗi pet chỉnh trong asset của nó. Đúng hướng phụ thuộc: popup là world object do pet / player tự hiện |
| B | `PetFeedbackPresenter` bên UI (như `RelicPowerFeedback`), Gameplay gọi qua interface | Nhất quán với Relic, nhưng popup vốn là world object (player đã tự hiện), thêm lớp không cần thiết |
| C | Mỗi talent tự bật VFX / popup trong code | Nhanh, nhưng lặp code, khó chỉnh khi art về |

Chọn A **(đề xuất)**. User đã duyệt hướng "ô cấu hình trong asset, art về chỉ gắn".

## 5. Thiết kế

### 5.1 Config — thêm vào `PetDataSO`

```csharp
[Serializable] public class PetMomentFeedback
{
    public string hitEvent = "hit";          // trống = không chờ event, dùng fallbackHitDelay
    [Min(0f)] public float fallbackHitDelay = 0.3f; // anim thiếu event / thiếu anim
    public AudioClip sfx;
    public bool vibrate; public VibrationType vibration = VibrationType.Light;
    public CameraShakeType cameraShake = CameraShakeType.None;
    public GameObject vfx;                   // spawn tại pet lúc hit
}
```

- `PetDataSO` thêm `skillFeedback`, `protectFeedback`, `attackFeedback`, `reviveFeedback` (vai trò không có hiệu ứng như Idle / Move / Win thì không cần ô).
- Thêm `PetMomentFeedback GetFeedback(PetAnimRole role)`.
- **Save cũ / asset cũ:** field mới có giá trị mặc định. 8 asset hiện có tự nhận `hit` + 0.3s.

### 5.2 Anim + event — `PetController`

`UniTask PlayAnimAsync(PetAnimRole role, CancellationToken ct, Action onHit = null)`:
1. Lấy `feedback = data.GetFeedback(role)`.
2. **Có anim:** nghe `AnimationState.Event`, khi tên event == `feedback.hitEvent` thì gọi hit.
3. **Anim có nhưng không chứa event đó, hoặc thiếu anim, hoặc `hitEvent` trống:** gọi hit sau `fallbackHitDelay` (scaled time).
4. **Hit chạy đúng 1 lần mỗi lần gọi:**
   - chạy feedback: SFX, rung nếu `vibrate`, camera shake nếu khác None, VFX tại pet;
   - rồi gọi `onHit`.
5. **Kết thúc:**
   - anim xong / bị ngắt mà hit chưa chạy thì chạy hit ngay trước khi return, để hiệu ứng gameplay không bao giờ bị mất;
   - huỷ token: không chạy hit (lượt chơi đã bị huỷ).
- Kiểm event có trong anim bằng `SkeletonData.FindAnimation(name)` → `EventTimeline` có event cùng tên (builder chọn cách gọn, kiểm 1 lần rồi cache theo tên anim).
- Gỡ đăng ký `Event` trong `finally`.

### 5.3 Popup

**`DamagePopupView`**
- Thêm `PlayText(string text, Color color, Vector3 worldPosition, Action onComplete)`.
- `Play(int amount, ...)` hiện có gọi lại hàm này với "−N" + `damageColor` (hành vi cũ giữ nguyên).

**Player — `PlayerDamagePopupController`**
- Thêm `ShowGain(int amount)`: "+N" màu `gainColor` (`[SerializeField]`, mặc định xanh lá `#3CE65A`), cùng vị trí với popup damage.
- `PlayerController.ShowGainPopup(int amount)`.

**Quái / chặn — `PetController`**
- `[SerializeField] DamagePopupView popupPrefab` + pool (mẫu `PlayerDamagePopupController`). Prefab gán là prefab popup đang dùng cho player.
- `ShowEnemyLoss(EnemyEntity enemy, int amount)`:
  - "−N" đỏ tại `enemy.transform.position + up * enemy.GetDisplayHeight()` (giống relic);
  - bật lại `enemy.RelicDebuffVfx` (`SetActive(false)` rồi `SetActive(true)`), tắt sau `debuffVfxDuration` (`[SerializeField]`, mặc định 1s).
- `ShowBlock()`: chữ `blockText` (`[SerializeField]`, mặc định "BLOCK"), màu `blockColor` (mặc định trắng), tại `BlockPoint`.

**Tách hàm thuần để test** (namespace `HeroTower.Pet`):
- `PetPopupText.Gain(int) => "+N"`;
- `PetPopupText.Loss(int) => "-N"`.

### 5.4 Theo từng talent

| Talent | Anim (role) | Lúc `hit` | Popup / hiển thị |
|---|---|---|---|
| Frost | Skill | VFX khiên trên player, `SetPower(+10)` | player **+10** xanh |
| Reaper | Skill | Quái chết (`PlayDieAsync` + `OnDefeated`), hồn bay về player | hồn đến player thì `SetPower(+tổng)` + player **+tổng** xanh (1 popup tổng) |
| Dragon | Skill | Thùng nổ, mỗi quái −5 | mỗi quái **−5** đỏ + VFX debuff (thay `PlayPowerDrain` hiện tại; `SetRuntimePower` giữ nguyên) |
| Knight | Skill (Swallow) | Mỗi quái bị giết: viên sáng bay từ **từng quái** vào pet → tới nơi chạy Swallow → hit | player **+1** xanh mỗi quái. Power đã cộng lúc commit kill, popup chỉ để hiển thị |
| Mushroom | Protect | Đạn quái chạm `BlockPoint` (lúc đạn trúng do quái quyết định) | **BLOCK** tại pet; Protect chạy cùng lúc, feedback Protect chạy ở hit của nó |
| Pet 8 | Protect | Mỗi đòn của quái phục kích (theo `GetAttackHitEvents` delay, giống nhánh trừ máu hiện có) | **BLOCK** mỗi đòn |
| Pet 7 | Attack | Đạn bay ra (gọi `EnemyRangedAttack.PlayAsync`) | bẫy nổ khi đạn trúng (như hiện tại) |
| Phoenix | Revive | `player.Revive(revivePower)` | player **+revivePower** xanh |

**Ghi chú**
- **Knight:** `PlayKillReaction` đổi thành nhận danh sách vị trí quái bị giết (`IReadOnlyList<Vector3>` hoặc gọi 1 lần / quái). 3 chỗ gọi:
  - combat: mọi `EnemyEntity` trên node;
  - sword: mọi quái trúng kiếm;
  - phản đòn rương: 1.
- **Mushroom / pet 8:** thời điểm chặn do đòn của quái quyết định, không chờ event `hit` của pet. `protectFeedback` vẫn chạy ở hit của anim Protect (chỉ SFX / VFX / rung).
- **Pet 7:** hiện tại `ShootAsync` bắn ngay. Đổi thành bắn ở `hit` của Attack.
- **Phoenix:** hiện tại `player.Revive` gọi ngay. Đổi thành gọi ở `hit` của Revive.
- **Phoenix (đề xuất, sau builder check):**
  - mọi bước đỡ player dậy (`player.Revive`, `SetInputEnabled(false)`, `ShowRevivePowerVFX`, `_hud.Unlock(LevelEnd)`, popup +N) và `reviveVfx` đều dời vào `hit`;
  - token bị huỷ (Restart / Home) thì không revive: lượt chơi đó đã bị bỏ và lượt mới tự reset.
- **Knight nhiều kill (đề xuất):** mỗi quái 1 viên sáng. Swallow chạy **1 lần** sau khi viên cuối tới; tại `hit` hiện N popup "+bonusPerKill". Cách này tránh `SetAnimation` liên tiếp ngắt nhau làm popup dồn cục.
- **Pet 7 (đề xuất):**
  - bỏ field `IceScorpionPetSO.fallbackHitDelay`, chuyển giá trị cũ sang `attackFeedback.fallbackHitDelay` bằng Editor script **trước** khi xoá;
  - thiếu anim / event → bắn sau `attackFeedback.fallbackHitDelay`;
  - thiếu shooter / config đạn → bẫy nổ ngay tại `hit`.
- **Dragon:** popup hiện `before - after` (có thể < 5 vì power tối thiểu 1).
- **Reaper:** 1 popup tổng (đề xuất). Lý do: số cộng là tổng của 3 quái, 3 popup chồng nhau trên đầu player khó đọc.

### 5.5 Hướng phụ thuộc

```
Talent (C# thuần) → IPetActor.PlayAnimAsync(role, ct, onHit), ShowEnemyLoss, ShowBlock
PetController → DamagePopupView (world), AudioManager, EventBus (shake / rung), EnemyEntity.RelicDebuffVfx
Gameplay (interaction / state) → player.Pet (như cũ), player.ShowGainPopup
```

- Không thêm Singleton, không gọi UI.
- `IPetActor` thêm:
  - tham số `onHit` cho `PlayAnimAsync`;
  - `ShowEnemyLoss(EnemyEntity, int)`;
  - `ShowBlock()`;
  - `ShowPlayerGain(int)` (gọi `player.ShowGainPopup`).

## 6. Giữ nguyên hành vi

- Số power, luật, thứ tự kill / thắng thua giữ như hiện tại. Chỉ dời **thời điểm** hiệu ứng tới `hit`, không đổi kết quả.
- Popup damage của player ("−N" đỏ) không đổi.
- Không trang bị pet → không có gì thay đổi.

## 7. Kiểm tra

**EditMode**
- `PetPopupText`: Gain(10) = "+10", Loss(5) = "-5".
- `PetDataSO.GetFeedback`: trả đúng ô theo role; role không có ô (Idle) → null.
- `PetMomentFeedback` mặc định: `hitEvent == "hit"`, `fallbackHitDelay == 0.3f`.
- Asset cũ load lên (`JsonUtility` / `CreateInstance`) có giá trị mặc định.
- Toàn bộ EditMode (chuẩn 799/804, 5 fail GraphToMap).

**Play test** (spine quái tạm, chưa có event → chạy theo `fallbackHitDelay`)
1. **Frost / Reaper / Dragon:** popup đúng số, đúng màu, đúng chỗ; quái của Dragon có VFX debuff.
2. **Knight:** node có 2 quái → 2 viên sáng, 2 popup +1.
3. **Mushroom / pet 8:** chữ BLOCK, không mất power.
4. **Pet 7:** bẫy nổ sau khi đạn bay. **Phoenix:** player dậy kèm +N xanh.
5. **Thêm 1 event `hit` vào spine tạm (nếu tiện):** hiệu ứng khớp đúng event.
6. **Xoá / thiếu anim:** gameplay vẫn chạy, popup vẫn hiện sau `fallbackHitDelay`.

## 8. Để builder tự quyết

- Cách kiểm và cache event trong anim.
- Vị trí popup chặn / màu mặc định cụ thể (chỉnh được trong prefab / Inspector).
- Chia bước code (gợi ý: popup + `PlayAnimAsync(onHit)` → từng nhóm talent).
