# Feature Chat Summary 10: Pet follow, sorting, scale, Slime nuốt, tutorial, Home pet

Chat 2026-11-23, nhánh `relic-system`. **Đọc file này trước khi làm tiếp pet.** Các tài liệu trước:
- `FeatureChat_Summary_9.md`: polish 6 pet, texture VFX, Dragon, Phoenix.
- `_6`: khung VFX pet.
- `_4`: hook và kiến trúc pet.

Nguyên tắc code: `C:\Users\VoTuan\.claude\principles\code-architecture-principles.md`. User tự commit.

## 0. Trạng thái

- **Tất cả CHƯA commit, CHƯA Play test kỹ.** User nhận xét "Pet làm khá ổn rồi".
- Test EditMode lần cuối: **910/915**. 5 test fail đều là GraphToMap, có từ trước, không liên quan.
- Working tree còn thay đổi riêng của user, không phải của chat này: sprite Shop/Home, prefab pet, asset pet, `AudioManager.cs`, `ToonyTinyPeople/`, font, URP…

## 1. Slime VFX: bỏ nước bắn, chỉ giữ gợn nước

- Xoá layer `SplashCrown` trong `Slime_Ripple` và `Slime_WinLand`. Tắt (không xoá) `Droplets` / `Splash`.
- 3 vòng gợn toả lần lượt, nằm trong `Ground` (Ground đã ép dẹt scale Y 0.3):
  - Ripple: RingInner 0s / 1.8, RingOuter 0.12s / 2.8, RingFar 0.24s / 3.6.
  - WinLand: RingMid / RingGold / RingBig / RingFar 4.8.
- Script: `docs/superpowers/scripts/slime_ripple_vfx.cs` (chạy lại an toàn).
- Đã xoá texture `slime_splash_2x2` và material `M_Slime_Splash`. Đã gỡ phần splash khỏi `pets_batch2_vfx_textures.cs`.

## 2. Pet đi theo dấu chân player

- Spec: `specs/2026-11-23-pet-follow-trail-design.md`. Plan: `plans/2026-11-23-pet-follow-trail.md`.
- Logic thuần trong `Gameplay/Pet/PetFollowLogic.cs`, có 15 test `PetFollowLogicTests`. `PetController.LateUpdate` chỉ là cầu nối.
- **Ghi dấu chân:** lưu một điểm mỗi khi player đi thêm 0.2. Player đi ngược lại đoạn cũ thì xoá phần đó, nên pet không đi xuyên qua player.
- **Khi nào đi:** đứng yên nếu cách player ≤ D (D = `|followOffset.x|`). Đi khi cách hơn D + 0.3.
- **Tốc độ:** `followSpeed` (7.75) + `catchUpGain` × độ lệch, tối đa `maxFollowSpeed` (16).
- **Phanh:** tốc độ tối đa = khoảng còn thiếu × `ArriveGain` (20), nên dừng đúng D. Mỗi frame không đi quá khoảng còn thiếu, nên không bao giờ vào gần hơn D. Lúc player đi đều, pet theo cách khoảng D + 0.4.
- **Hướng mặt:** đang đi thì nhìn theo hướng đi, đứng thì nhìn cùng hướng player.
- **Nhảy ra sau lưng:** player quay mặt về phía pet và đứng yên ≥ 0.3s thì pet nhảy vòng (`PetArc`) ra sau lưng.
  - Chỗ đáp tìm trên đường thật: `MapController.Current.GetWaypoints(CurrentNode → neighbors)`, qua `PetFollowMath.BehindSpot`.
  - Phía sau không có đường thì pet đứng yên, chỉ quay mặt (user chốt).
- **Teleport** (nhảy > 6 trong 1 frame): pet đặt lại sau lưng player.
- **Lúc talent:** vẫn ghi dấu chân. Hết talent thì `Resume` cắt dấu chân tới điểm gần pet nhất.
- `followOffset.y` = độ cao bay (Dragon, Reaper, Phoenix = 2).
- `FollowTarget()` trả về `RestSpot` trên dấu chân. Đang dùng ở: Phoenix revive context, Nấm nhảy về, snap.
- Field trên `PetDataSO`: `followSpeed`, `maxFollowSpeed`, `turnHopHeight`, `turnHopDuration`.
- Field trên `PetController`: `followHysteresis`, `trailRecordStep`, `followCatchUpGain`, `followArriveGain`, `turnHopWait`.

## 3. Sorting pet trước / sau player

- `SyncSortingWithPlayer`: so `MapNode.GetWorldSortingOrder(chân pet)` với của player. Pet ở trước thì order = player + 1, ở sau thì = player − 1.
- Có vùng đệm `sortingDeadZone` = 5 để không nháy khi pet đi ngang qua player.

## 4. `PetDataSO.visualScale` (hệ số nhân, 1 = giữ nguyên prefab)

- **Nhân theo:** visual, visual win, aura, trail, VFX bước chân (cả `stepOffset`, `trailOffset`), VFX feedback, Slime (hút / nuốt / orb), Nấm (đáp / aura / va chạm), Cáo (hơi thở + tuyết bay).
- Cách nhân: `PetVfx.Scale`. Mọi particle pet đều ở chế độ Hierarchy, root scale 1.
- **Không nhân:** khoảng follow, khiên quanh player, VFX ở player / quái (Reaper, Dragon, Phoenix).
- `IPetActor.VisualScale` đã thêm.
- Scale gốc prefab: Fox, Reaper, Phoenix = 0.7. Slime, Mushroom, Dragon = 1.

## 5. Slime nuốt: khoá player, cộng điểm lúc đớp

- `PetDataSO.skillAnimSpeed`: tốc độ anim Skill. Delay dự phòng khi thiếu event `hit` cũng chia theo.
- `PetController.PlayKillReactionAsync(killedAt, onSwallowed, ct)`:
  - `onSwallowed` (cộng điểm) + popup +N chạy đúng 1 lần, lúc đớp.
  - Thắng màn giữa chừng hoặc anim lỗi thì vẫn cộng.
  - Chỉ bỏ qua khi `BeginRun` hoặc pet bị huỷ.
- `InteractionResult.PetBonus`: phần thưởng pet vẫn nằm trong `PowerDelta`, nên dự đoán Power không đổi. `PlayerAttackState.ApplyPower` cộng `PowerDelta − PetBonus` trước, phần còn lại cộng lúc đớp.
- 3 luồng đều **await** Slime nuốt xong, player bị khoá trong lúc đó:
  - `PlayerAttackState`
  - `BoosterManager` (kiếm thần)
  - `RewardRoomInteraction` (quái phục kích)

## 6. Talent pet chạy cả ở level có tutorial

- `GameManager.BeginPetRun` giờ truyền `true`.
- `LevelTutorialGate` không còn ai dùng nhưng **chưa xoá** (hỏi user nếu muốn dọn).
- Đã soát: intro chạy talent pet xong mới tới tutorial. Tutorial chạm quái và tutorial kiếm thần chọn mục tiêu sau khi talent chạy. Reaper giết hết quái thì tutorial tự bỏ qua; log hạ từ Error xuống Warning.
- User chấp nhận tutorial có thể bị bỏ qua, miễn không lỗi game.

## 7. Pet ở Home: `UI/Pet/HomePetView.cs` (mới)

- Tạo `SkeletonGraphic` lúc chạy từ `visualPrefab` (và `winVisualPrefab`), dùng material của hero.
- Nghe `PetCollectionChangedEvent` để đổi hoặc ẩn pet.
- Chạy idle, cứ `winInterval` = 30s chạy win 1 lần. Dragon đổi sang skeleton win rồi đổi lại.
- **Vị trí:** sau lưng hero theo `followOffset` × `worldToHome`, cộng `extraOffset`. Hướng theo field `heroFacingRight` (hướng thấy trên màn hình, mặc định phải).
- **Lớp vẽ:** pet vẽ **đè lên hero** (user muốn pet hiện rõ).
- **User phải tự gắn component trong scene Main:** `database` = PetDatabase, `hero` = SkeletonGraphic hero của `HomePanel`.

## 8. Shop pet

- Bỏ `ShopPetCardView.FitToParent()`. Hàm này ép scale / vị trí / anchor Spine theo khung. Giờ giữ đúng giá trị user chỉnh trong inspector từng card.

## 9. Việc còn mở

1. Play test toàn bộ mục 2–8 (checklist ở các tin nhắn cuối chat). Chỉnh số: follow, `visualScale`, `skillAnimSpeed`. `orbFlySpeed` của Slime nếu orb tới muộn hơn lúc đớp.
2. Gắn `HomePetView` vào scene; chỉnh `worldToHome` / `extraOffset`; soi viền pet (material alpha có khớp không).
3. `LevelTutorialGate`: xoá hay giữ.
4. Việc mở từ Summary 9: Dragon SFX rống riêng + event `hit`; Reaper event `hit` cho `move`; Mushroom chỉnh số; bỏ `Hero_Test` trước khi build.

## 10. Lưu ý kỹ thuật

- Unity CLI hay mất job khi Editor reload (user bấm Play, sửa script, hoặc file mới được tự nhận).
  - Nên refresh và chờ `scriptCompilationFailed` / `isCompiling` qua eval rồi mới `run_tests`.
  - Chạy test nền: khoảng 5 phút.
- Bash heredoc dài hay hỏng → ghi script Python bằng Write rồi chạy.
- Ghi file trong lúc Unity / IDE giữ file có thể lỗi `Errno 22` (file không bị hỏng) → chạy lại.
