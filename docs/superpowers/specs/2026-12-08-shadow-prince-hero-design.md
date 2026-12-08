# Shadow Prince — hero skin (lưỡi hái + sách)

Ngày 2026-12-08, nhánh `relic-system`. Hero thứ 3 trên framework skin (`FeatureChat_Summary_5.md`), làm theo cách của Divine Simian (`FeatureChat_Summary_21.md`, `_23.md`).

## 1. Mục đích

- Thêm hero **Shadow Prince** bán trong Shop (GDD sheet `Hero`: id `Shadow_prince`, giá 4.99, icon `Sprites/Icon Skin/Shadow_prince.png`).
- Hero chỉ là skin: luật chơi giữ nguyên, chỉ thay hình, anim và VFX.
- **Đòn Boss phải là combo dài, nhiều nhịp.** User thấy Boss chỉ một nhát là nhạt.
- **Anti-goal:** không đổi hành vi của hero Default, Chrono, Simian. Luật cung (đứng xa, bắn bẫy, ambush rương, Boss đứng sát) giữ nguyên.

## 2. Asset có sẵn (`Model_Spine/Character/Shadow Prince/`)

| Asset | Nội dung |
|---|---|
| `hero_Shadow_prince.json` (4.2.43) | Skin giáp `clothes/co_ao_choang` / `clothes/khong_ao_choang`. Skin vũ khí `weapon/luoi_hai`, `weapon/quyen_sach`, `weapon/tay_khong` |
| Anim cận chiến | `anim_tam_gan/attacks_1` (1.53s, event `start_vfx_attack` 0.967, `end` 1.3; nhảy tại chỗ 0.33–0.67) · `attacks_2` (1.6s, start 0.833, slot `fx_attack2` có sẵn) · `attacks_3` (1.67s, start 0.067, end 1.267) |
| Anim tầm xa | `anim_tam_xa/attack1.1` + `1.2`, `attack2.1` + `2.2` (mỗi nửa ~0.67s, không event, không dịch ngang). `idle_co_sach` (1.33s, slot `001` + sách bay `book2.1` + cầu `guangqiu`) |
| Tay không | `unarmed_attacks_1/2` cũ |
| `vfx_attack2` | Lốc xoáy tím, 20 frame, 0.667s → đòn lưỡi hái 2 |
| `vfx_attack3` | Vòng xoay vàng + vệt đâm, 37 frame, 1.2s → đòn lưỡi hái 3 |
| `vfx_attack_bingo` | Bí ngô: `vfx_xh_bingo` (hiện ra, 2.37s), `idle_bingo` (1.33s) |
| `bi_ngo_no` | `eff_vet_no` nổ 0.333s |
| `vfx_book_tu_luc1.png`, `vfx_book_tu_luc_no1.png` | Ánh sáng sách tụ lực |
| `Sprites/Weapon/Shadow/` | `Shadow_vk1` (lưỡi hái), `Shadow_book`, `Shadow_ao_choang` → `mapSprite` |

Codex đang chuyển `vfx_attack2` / `vfx_attack3` sang particle (user làm song song).

## 3. Đòn đánh (user chốt 2026-12-08)

### Lưỡi hái (Sword 1/2/3 → `Weapon_Scythe_Shadow`, không chia nấc, skin `weapon/luoi_hai`)

| Ô | Step | VFX |
|---|---|---|
| A | `attacks_1`: nhảy tới đập | vệt gió khi nhảy + sáng đầu lưỡi hái (**thiếu**, vẽ mới) |
| B, Trap | `attacks_2`: giơ cao đập → **lốc xoáy chạy từ hero tới quái**, hit lúc lốc tới | `vfx_attack2` |
| Chest | `attacks_3`: xoay đỡ trên không rồi đâm | `vfx_attack3` |
| Boss (C) | Combo 3 step `attacks_1` → `attacks_3` → `attacks_2` + lốc xoáy, ~4.8s. Mỗi step một hit, Boss chết ở hit lốc xoáy | như trên |

### Sách (Bow 1/2/3 → `Weapon_Book_Shadow`, skin `weapon/quyen_sach`, `WeaponType.Bow`)

Mỗi đòn có 2 step:

1. `x.1`: giơ tay, sách sáng, **lướt tới một quãng ngắn** (~2 unit về phía quái, không tới sát), rồi tung chiêu.
2. `x.2`: **lướt về chỗ cũ** (`ReturnToOrigin`).

Mọi step đặt `disableAim`.

| Ô | Đòn | Hit |
|---|---|---|
| A, Trap | Đòn 1: bí ngô hiện trên đầu quái, rơi xuống nổ | hit theo delay lúc bí ngô chạm quái (`usesProjectileFlightTiming = false`) |
| B, Chest | Đòn 2: ném quả cầu tím, bay tới quái rồi nổ | **không dùng projectile cung**: cầu là world VFX `travelFromCaster` (như lốc xoáy), hit theo delay lúc cầu tới, nổ = `hitVfxPrefab`. `usesProjectileFlightTiming = false` |
| Boss (C) | Combo: đòn 2 (cầu) → đòn 1 (bí ngô, kết) ~2.7s | 2 hit, Boss chết ở bí ngô |

### Tay không (`Weapon_Unarmed_Shadow`)

Copy `Weapon_Unarmed` mặc định, skin `weapon/tay_khong`.

### Giáp

`Skin_Original_Shadow` = `khong_ao_choang`, `Skin_Armor_Shadow` = `co_ao_choang`. Skin 1/2/3 → một giáp, không nấc (theo luật Chrono).

## 4. Code mới (nhỏ, chung cho mọi hero)

1. **VFX đi từ hero tới mục tiêu** (lốc xoáy):
   - `WeaponAttackWorldVFXEvent` thêm `travelFromCaster` (bool) + `travelDuration`.
   - Bật thì spawn tại chân hero (+offset) rồi tween tới anchor của mục tiêu.
   - Tắt → hành vi cũ.
   - Pipeline truyền thêm vị trí hero vào `ScheduleWorldTargetVFX`.
2. **Bí ngô rơi**: prefab world-target `Shadow_PumpkinDrop` với component view `PumpkinDropView` (tự chạy, không biết gameplay):
   - Spine `vfx_attack_bingo` hiện ra trên cao (`vfx_xh_bingo`);
   - giữ `idle_bingo` một chút;
   - tween rơi xuống anchor;
   - spawn nổ `bi_ngo_no` rồi tự huỷ.
   - Thông số (độ cao, thời gian hiện, thời gian rơi) đặt trên component. Hit delay trong data canh theo tổng thời gian đó.
3. **Lướt ngắn cho sách**: dùng lại motion có sẵn (`Tween` localPosition về phía trước, `ReturnToOrigin` của Simian cloud). Nếu Tween không chạy đúng theo hướng mặt thì thêm mode chứ không sửa mode cũ.

Không thêm singleton hay event mới. Gameplay không biết view.

## 5. Hero / prefab / Home

- `Prefabs/Character/Heroes/ShadowPrince/Hero_ShadowPrince.prefab`: copy `Hero_Default` theo cách Simian. Addressable `Hero_Models`, address `Hero_ShadowPrince`.
- `Data/Configs/Hero/ShadowPrince/Hero_ShadowPrince.asset`: thêm vào `HeroDatabase`.
- **Locomotion:**
  - mặc định: `idle` / `move`;
  - cầm sách (Bow): idle `anim_tam_xa/idle_co_sach`.
- `mapSprite` lấy từ `Sprites/Weapon/Shadow/`. Home: `co_ao_choang` + `luoi_hai`, idle `idle`.
- Shop: theo cách đã làm cho Chrono/Simian. `productId` để trống.

## 6. VFX còn thiếu (brief cho ChatGPT, `docs/superpowers/vfx-briefs/shadow_prince/`)

- Vệt gió khi nhảy + ánh sáng đầu lưỡi hái (đòn 1).
- Quả cầu tím bay (projectile) + nổ tím.
- Linh hồn nhỏ bay từ sách lúc idle, **chỉ khi** slot `001` trong `idle_co_sach` chưa có sẵn hình.
- Ánh sáng sách lúc giơ tay: dùng 2 ảnh `vfx_book_tu_luc` có sẵn.

Chưa có VFX thì để trống hoặc dùng tạm, đòn vẫn chạy đủ hit.

## 7. Phương án đã cân nhắc

- **Bí ngô:**
  - *Chọn:* dùng thẳng Spine 2D + view tự rơi. Giữ đúng hình 2D, rơi bằng tween.
  - *Bỏ:* chuyển bí ngô sang particle (mất chi tiết, tốn công).
  - *Bỏ:* làm bí ngô thành `ArrowProjectile` rơi thẳng (projectile luôn bay từ hero, không hợp).
- **Lốc xoáy:**
  - *Chọn:* thêm "travel" cho world VFX, dùng chung được.
  - *Bỏ:* cho melee dùng projectile (đụng logic cung).
  - *Bỏ:* đặt lốc tại quái (không đúng GDD "đi về enemy").
- **Combo Boss:** ghép các anim có sẵn thành nhiều step. Không cần 2D làm anim mới.

## 7b. Quyết định của Claude sau builder check (user sửa được)

- **Cầu tím không đi đường projectile cung:** anim sách không có event `arrow_release`, mà projectile cung chỉ bắn theo event đó. Dùng chung tính năng "travel" của lốc xoáy, hit theo delay. Không sửa code cung.
- **Một VFX cho mỗi node** (lốc, bí ngô, cầu), đặt tại `nodePosition` giống `Simian_CloudEngulf`. Nhiều quái trong node vẫn nhận hit như hiện nay. Không spawn riêng cho từng quái.
- **Nhịp bí ngô:** `vfx_xh_bingo` gốc dài 2.37s, quá chậm. `PumpkinDropView` có `appearTimeScale` (mặc định 2), cộng giữ 0.1s và rơi 0.25s → từ lúc spawn tới lúc chạm khoảng 1.5s. Hero lướt về trong lúc bí ngô đang rơi là chấp nhận được. Combo Boss sách sẽ dài hơn ~2.7s; con số cuối chốt khi Play test.
- **VFX lốc/vòng xoay:** data trỏ tới prefab particle của Codex khi có. Trong lúc chờ thì dùng prefab Spine `vfx_attack2/3` làm tạm. Travel chỉ tween transform gốc nên dùng được cho cả hai. `travelDuration` mặc định 0.4s, hit delay = spawn + travel.

## 8. Rủi ro / kiểm tra khi dựng

- Slot vũ khí có thể mất trong `move` / `dance_*` / `die` (lỗi giống Simian §7). Phải kiểm bằng Spine runtime; nếu bị thì báo user, không tự sửa json khi chưa hỏi.
- Event name sau khi 2D xuất lại.
- Độ dài combo Boss: chỉnh được bằng cách bỏ step trong data.

## 9. Play test

1. Chọn Shadow Prince: idle, đi, áo choàng.
2. Lưỡi hái:
   - A / B (lốc chạy tới quái, quái chết lúc lốc tới) / Trap;
   - Chest (vòng xoay);
   - Boss combo 3 nhịp.
3. Sách:
   - idle sách bay;
   - A bí ngô (lướt tới → bí ngô rơi nổ → lướt về);
   - B cầu tím;
   - Trap từ xa;
   - Boss combo;
   - ambush rương.
4. Tay không. Quay trái / phải. Home + Shop.
