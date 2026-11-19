# Frost Fox — Feeling (spec ngắn)

Ngày 2026-11-19, nhánh `relic-system`. Nối tiếp `specs/2026-11-18-pet-feeling-design.md`.

## Mục đích

Khi vào màn, Frost Fox gầm. Gió + tuyết phun từ miệng cáo bay vào hero, khiên băng hình thành dần quanh hero, rồi hoàn thành ở cuối tiếng gầm: +10 Power. Phải đọc được bằng mắt: "cáo truyền sức mạnh băng cho hero".

## Hiện trạng

- `FrostFoxTalent.RunAsync`: cáo quay về phía player, chạy `Skill` (`updrade_skill`, 1.43s).
- Ở `hit` (spine chưa có, nên rơi vào fallback 0.3s): spawn `shieldVfx` (đang trống), +10 Power, popup "+10".
- Spine cáo có event `roar_start` ×3 (0.33 / 0.6 / 0.87s) + `roar_end` (1.17s). Không có bone miệng, chỉ có `fox_head_*`.
- `PetController.PlayAnimAsync` chỉ nghe một event (`hitEvent`).

## Hướng phụ thuộc

Giữ nguyên: `FrostFoxTalent` (Gameplay) → `IPetActor` (interface, `PetController` implement) → Spine / VFX. Không chạm UI.

## Thiết kế (hướng A, user chọn)

1. **`IPetActor.PlayAnimAsync` thêm tham số tuỳ chọn `Action<string> onEvent`.**
   - `PetController` nghe mọi event spine của đúng track entry đó và báo tên ra ngoài.
   - Callback ném lỗi thì log, không làm treo Spine, giống `PetHitGate`.
   - Gỡ listener trong `finally`.
   - Các lời gọi cũ không đổi.
2. **`IPetActor.GetBonePoint(string bone, Vector2 localOffset)`**
   - Trả vị trí world của bone cộng offset trong hệ toạ độ của bone, nên tự theo đầu xoay và flip trái/phải.
   - Bone không có thì trả `Position` và log 1 lần.
3. **`FrostFoxPetSO`:**
   - Bỏ `shieldVfx`. Các field mới:
     - `mouthBone` (mặc định `fox_head_3`), `mouthOffset`;
     - `breathEvent` = `roar_start`;
     - `breathVfx`: phun tại miệng, quay hướng về hero;
     - `snowFlyVfx` + `snowFlyDuration` (0.25s): bay từ miệng vào tâm hero;
     - `shieldFormVfx`: khiên đang hình thành, spawn ở `roar_start` đầu tiên, scale từ `shieldStartScale` (0.3) lên 1 theo thời gian `shieldFormDuration` (0.85s);
     - `shieldCompleteVfx`: khiên loé sáng rồi vỡ thành tinh thể tan vào hero.
   - `skillFeedback.hitEvent` = `roar_end`, `fallbackHitDelay` = 1.17. SFX, rung, rung camera vẫn dùng ô `skillFeedback`.
4. **Luồng trong `RunAsync`:**
   - Mỗi lần có `breathEvent`: phun hơi + một vệt tuyết bay vào hero.
   - Lần đầu thì spawn khiên đang hình thành.
   - Khiên lớn theo **thời gian, không đếm nhịp**, nên art để 1 hay 3 event `roar_start` đều chạy được, không sửa code.
   - Ở `hit` (`roar_end`): huỷ khiên đang hình thành, spawn `shieldCompleteVfx`, +10 Power, popup "+10".
   - Huỷ token (Restart / thoát màn) thì huỷ khiên đang hình thành.
   - Anim không có `roar_start`: không có hơi thở và khiên, chỉ chốt ở hit. Log nhắc 1 lần.
5. **VFX (mình tự quyết):** ghép từ Epic Toon FX (`FrostMuzzle`/`SnowMuzzle`, `FrostMissile`/`SnowMissile`, `ShieldSoftBlue`, `NovaFrost`/`FrostExplosion`), thu nhỏ cho hợp cỡ pet. Lưu ở `Prefabs/Pet/Vfx/FrostFox_*`, bọc trong object cha sao cho trục +X là hướng phun.
6. `PetVfx.Spawn` thêm overload nhận rotation.

## Giữ nguyên hành vi

- Luật talent không đổi: +10 Power, chỉ phase đầu, tắt khi level còn tutorial chờ chạy.
- Các pet khác không đổi. Tham số mới là tuỳ chọn.
- Khác biệt có chủ đích: +10 xảy ra ở `roar_end` (khoảng 1.17s) thay vì 0.3s.

## Ngoài phạm vi

- SFX gầm / khiên: dự án chưa có, user gắn vào `skillFeedback.sfx` khi có.
- Art: thêm bone `mouth`, có thể gộp còn 1 event `roar_start`, sửa tên `updrade_skill`.

## Kiểm tra

- Test EditMode Pet chạy lại toàn bộ, phải pass.
- Play test (level đã qua tutorial, equip Frost Fox):
  - hơi phun đúng miệng, hướng về hero ở cả 2 phía;
  - tuyết bay trúng tâm hero;
  - khiên lớn dần, loé và vỡ đúng lúc `roar_end`;
  - +10 và popup cùng lúc vỡ khiên;
  - Restart giữa anim không để sót khiên.
