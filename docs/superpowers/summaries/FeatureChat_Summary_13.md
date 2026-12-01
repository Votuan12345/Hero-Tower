# Feature Chat — Summary 13 (2026-11-27 → 2026-12-01)

Nhánh làm việc: `relic-system` (merge sang `main` và push Bitbucket ở giữa chat).

## 1. Remove Ads popup V2 — cooldown 300s ✅ đã commit (b30ddb44)

**Vấn đề:** kịch bản V2 (Remote `remove_ads_offer_v2_enabled = true`): sau khi mở khoá, popup hiện ở **mỗi lần** vào Home / mở game → user thấy quá dày.

**Giải pháp:** sau mỗi lần hiện, chặn 300 giây (giờ thật UTC, lưu save).

| File | Thay đổi |
|---|---|
| `Assets/_Game/Ads/AdsSegmentConfig.cs` | Remote key `remove_ads_offer_cooldown_sec` (int, mặc định 300, `0` = tắt, âm/sai → 300) |
| `Assets/_Game/Scripts/Data/Runtime/PlayerData.cs` | Field save `removeAdsOfferLastShownUtcTicks` (save cũ thiếu → 0 = chưa hiện), `MarkRemoveAdsOfferShown(long)` |
| `Assets/_Game/Scripts/Manager/DataManager.cs` | `MarkRemoveAdsOfferShown(long)` + save |
| `Assets/_Game/Ads/RemoveAdsOfferV2Rule.cs` | `ShouldShow(..., bool inCooldown)` + `IsInCooldown(last, now, cooldownSec)` (C# thuần) |
| `Assets/_Game/Ads/AdsOfferManager.cs` | Tính cooldown trước khi hiện; khi phát `RemoveAdsOfferRequestedEvent` thì ghi mốc `UtcNow` |
| Tests | `RemoveAdsOfferV2RuleTests` (+3), `AdsSegmentConfigTests` (+1, remote defaults = 7 key) |

**Quy tắc đã chốt:**
- Không timer runtime: chỉ so mốc lưu trong save với `DateTime.UtcNow` lúc cần xét → tắt game vẫn tính, không phụ thuộc `timeScale`.
- Cooldown chặn **mọi** trigger V2 (SessionStartHome, ReturnHome, InterstitialFinished). Bị chặn → bỏ qua, không xếp hàng.
- Lần hiện mở khoá đầu tiên không bị chặn (chưa có mốc).
- Đồng hồ máy chỉnh lùi (`now < last`) → coi như hết cooldown.
- Remote = false (luật cũ) và VideoMeter không đổi. QA overlay **không** có ô cooldown (user không cần) → QA luôn 300s.

**Test:** EditMode 933/938 — 5 fail là GraphToMap có sẵn từ trước. **Chưa Play test.**

**Firebase:** tạo key `remove_ads_offer_cooldown_sec` (Number) nếu muốn chỉnh; không tạo → 300.

## 2. Slime trial cutscene — tốc độ đi ⏸ chưa sửa

- `PetTrialCutscene.walkSpeed` = **4** đơn vị/giây (`Assets/_Game/Scripts/Gameplay/Level/PetTrialCutscene.cs:24`), không bị override ở scene/prefab.
- Anim Move tự scale theo tốc độ (`speed / moveAnimSpeed`, kẹp 0.6–2.5).
- Đề xuất **5.5**; user **chưa chốt số** → code vẫn là 4.

## 3. Merge `relic-system` → `main` + push Bitbucket ✅

- Merge thử `--no-commit`: chỉ conflict `ProjectSettings/ProjectSettings.asset` (2 dòng version). User chọn bản relic-system: `bundleVersion 1.1.0`, `AndroidBundleVersionCode 19`.
- User tự commit merge `90abad98`. Claude push `main` → remote `bitbucket` (`bitbucket.org/weup/count-and-conquer_hero-power`): `2eaf981e..90abad98`, đã xác nhận khớp.
- Remote: `bitbucket` (team) và `origin` (GitHub cá nhân). `main` local đang track `origin/main`.
- ⚠ Bitbucket cảnh báo Git Credential Manager bản cũ bị chặn từ **30/11/2026** → cần `winget upgrade --id Git.Git` nếu push/pull HTTPS lỗi.

## 4. Shop — nút Shop ở Home mở tab Coins ⏳ chưa commit

- `Assets/_Game/Scripts/UI/HomePanel.cs` `OnClickPet` (nút Shop, field tên cũ `petButton`): `ShowPetSelectPopup()` → `ShowShop(ShopTab.Coins)`.
- Giữ nguyên: bấm con pet ở Home (`HomePetView`) vẫn mở tab Pet; nút "+" coin trong màn chơi chỉ tab Coins.
- `UIManager.ShowPetSelectPopup()` giờ không còn ai gọi (để lại, chưa xoá).
- Compile OK. **Chưa Play test.**

## Việc còn lại

1. Chốt tốc độ Slime trial (đề xuất 5.5) → sửa `walkSpeed`.
2. Play test cooldown Remove Ads:
   - Mở khoá → chơi 1 màn → về Home ngay: không hiện.
   - Đợi > 5 phút → về Home: hiện.
   - Hiện xong tắt game mở lại ngay: không hiện; > 5 phút: hiện.
   - Đã mua Remove Ads: không bao giờ hiện.
3. Play test Shop: nút Shop → tab Coins; mở lại vẫn Coins; bấm pet ở Home → tab Pet.
4. Commit `HomePanel.cs`.
5. Cập nhật Git for Windows (GCM) nếu Bitbucket báo lỗi xác thực.
