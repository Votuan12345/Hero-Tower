# Level Power Balancer — Summary 3 (relic quyết định thắng, B18)

Chat 2026-10-15, nhánh `merge/relic-into-main`. Nối tiếp Summary 1 (tool) và Summary 2 (12 lỗi Minor, session riêng). **Chưa commit.** EditMode **325/325**, đọc 160/160 level, console 0 lỗi.

## GD chốt (spec B18)
"Cùng đường nhưng chọn relic khác = 2 hướng", nhưng chỉ tính **relic quyết định thắng**: bỏ relic đó (cùng chuỗi node, cùng các lá khác) thì lượt đó thua. Relic đi kèm bị bỏ khỏi chữ ký → không nổ thành hàng chục "hướng" vì tổ hợp relic.

## Code
| File | Thay đổi |
|---|---|
| `BalanceRouteSignature.cs` | `SetDecisive(ids)`, `DecisiveRelics` (null → mọi relic, giữ tương thích); `Key(true, …)` chỉ ghi relic quyết định. |
| `BalanceScenarioRunner.cs` | `Run`: kịch bản có relic → `MarkDecisiveRelics` (chạy lại theo cặp từng popup của mỗi lượt thắng) trước khi gom hướng. |
| `BalanceDifficultyEvaluator.cs` | `RelicContributedRoutes`: hướng chính có ≥1 relic quyết định, đường không có trong baseline; trả `Key` (đường + relic quyết định) → cùng đường khác relic = 2. |
| `BalanceRelicAnalyzer.cs` / `BalanceWarnings.cs` | NewRoutes và Mandatory Relic dùng relic quyết định. |
| `BalanceRunSimulator.cs` | Đối chứng: popup thừa ngoài lượt gốc (ít relic hơn nên mở thêm popup) cũng **không nhận** relic, không coi là replay hỏng. |

Test mới: `Signature_DecisiveRelics_OnlyDecisiveInKey`, `RelicRoutes_SamePathDifferentDecisiveRelic_CountsSeparately` (3 relic boost khác id → 3 hướng), `RelicRoutes_NonDecisiveRelicsCollapsed` (boost + relic vô dụng → 1 hướng), `ForcedPicks_ExtraPopupBeyondOriginal_TakesNothing_NotBroken`.

## Kết quả thật
Level_MP_P1: Analyze 1,6 s → 2,4 s; "hướng nhờ relic" = 0 — đúng vì baseline thắng 100% (relic không quyết định đường nào). Level 1 phase không đổi.

## Việc còn lại
- User commit. GD thử tool, chỉnh Config.
- Muốn thấy "relic đóng góp 2 hướng" ở Normal thì level nhiều phase phải có đường chỉ qua được khi có relic (Level_MP_P1 hiện quá dễ).
