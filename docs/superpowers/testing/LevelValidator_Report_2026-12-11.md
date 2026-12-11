# Level Validator

Thời điểm: 2026-12-11 13:10 — mô phỏng: bật, 300 lượt/kịch bản

## Bộ Normal: 100 level — LỖI 2, chỉ cảnh báo 11, OK 87

### Level 5 (Level_5_P1) — thắng 100 % (Sensible)
- ⚠️ Phase 3 (Level_5_P3): 'Enemy_Demon_1' (theme Demon) nằm trong level theme Goblin — node Node_11 (phục kích).

### Level 10 (Level_10_P1) — thắng 100 % (Sensible)
- ⚠️ Phase 3 (Level_10_P3): 'Enemy_Demon_1' (theme Demon) nằm trong level theme Goblin — node Node_9 (phục kích).

### Level 17 (Level_17) — thắng 100 % (Sensible)
- ⚠️ SO có dữ liệu thừa so với prefab 'Map_Level17' (bỏ qua khi kiểm tra): Level_17: intro camera node thừa: Node_17. → mở LevelConfig / MapGraph, bấm "Kiểm tra node / đường thừa" để xoá.

### Level 19 (Level_19) — thắng 100 % (Sensible)
- ⚠️ 'Boss_Skeleton' (theme Skeleton) nằm trong level theme Demon — node Node_20.

### Level 47 (Level_47) — thắng 100 % (Sensible)
- ⚠️ SO có dữ liệu thừa so với prefab 'Map_Level47' (bỏ qua khi kiểm tra): Level_47: intro camera node thừa: Node_13, Node_17, Node_9. → mở LevelConfig / MapGraph, bấm "Kiểm tra node / đường thừa" để xoá.

### Level 48 (Level_48) — thắng 100 % (Sensible)
- ⚠️ SO có dữ liệu thừa so với prefab 'Map_Level48' (bỏ qua khi kiểm tra): Level_48: intro camera node thừa: Node_17. → mở LevelConfig / MapGraph, bấm "Kiểm tra node / đường thừa" để xoá.

### Level 55 (Level_55_P1) — thắng 100 % (Sensible)
- ⚠️ Phase 3 (Level_55_P3): 'Enemy_Goblin_1' (theme Goblin) nằm trong level theme Demon — node Node_13 (phục kích).

### Level 60 (Level_60_P1) — thắng 100 % (Sensible)
- ⚠️ Phase 3 (Level_60_P3): SO có dữ liệu thừa so với prefab 'Map_Level_60_P3' (bỏ qua khi kiểm tra): Graph có 4 node không có trong prefab: Node_23, Node_24, Node_25, Node_26 (xoá cả vị trí, hàng xóm, đường đi). → mở LevelConfig / MapGraph, bấm "Kiểm tra node / đường thừa" để xoá.

### Level 81 (Level_81_TJ)
- ⛔ levelType = Normal nhưng nội dung là chỉ Boss → phải là Boss.
- ⛔ Mô phỏng: Phase 1: không có goal (Princess / EndRoom, hoặc Boss ở level Boss).
- ⛔ Không mô phỏng được (lỗi ở trên) — coi như KHÔNG thắng được, sửa rồi quét lại.
- ⚠️ SO có dữ liệu thừa so với prefab 'Map_Level81_TJ' (bỏ qua khi kiểm tra): Level_81_TJ: spawn ở node không có trong prefab: Node_17, Node_16, Node_20, Node_21, Node_23, Node_25, Node_26, Node_31, Node_22, Node_19, Node_27, Node_28, Node_29, Node_32, Node_30, Node_18, Node_34, Node_24, Node_33 (xoá cả entity). → mở LevelConfig / MapGraph, bấm "Kiểm tra node / đường thừa" để xoá.

### Level 85 (Level_85_TJ) — thắng 100 % (Sensible)
- ⚠️ SO có dữ liệu thừa so với prefab 'Map_Level85_TJ' (bỏ qua khi kiểm tra): Graph có 4 node không có trong prefab: Node_21, Node_22, Node_23, Node_24 (xoá cả vị trí, hàng xóm, đường đi). Level_85_TJ: spawn ở node không có trong prefab: Node_22, Node_24, Node_21, Node_23 (xoá cả entity). → mở LevelConfig / MapGraph, bấm "Kiểm tra node / đường thừa" để xoá.

### Level 86 (Level_86_TJ) — thắng 100 % (Sensible)
- ⚠️ SO có dữ liệu thừa so với prefab 'Map_Level86_TJ' (bỏ qua khi kiểm tra): Level_86_TJ: intro camera node thừa: Node_17. → mở LevelConfig / MapGraph, bấm "Kiểm tra node / đường thừa" để xoá.

### Level 90 (Level_90_P1)
- ⛔ Multi-Phase: Phase 1 ('Level_90_P1'): cần đúng 1 cửa thoát phase, đang có 2.
- ⛔ Phase 2 (Level_90_P2): enemyTheme = Nam phải đi với Map4, đang là Map3.
- ⛔ Phase 3 (Level_90_P3): enemyTheme = Nam phải đi với Map4, đang là Map3.
- ⛔ Mô phỏng: Phase 1 ('Level_90_P1'): cần đúng 1 cửa thoát phase, đang có 2.
- ⛔ Không mô phỏng được (lỗi ở trên) — coi như KHÔNG thắng được, sửa rồi quét lại.
- ⚠️ Phase 1 (Level_90_P1): SO có dữ liệu thừa so với prefab 'Map_Level_90_P1' (bỏ qua khi kiểm tra): Graph có 1 node không có trong prefab: Node_30 (xoá cả vị trí, hàng xóm, đường đi). Level_90_P1: spawn ở node không có trong prefab: Node_30 (xoá cả entity). → mở LevelConfig / MapGraph, bấm "Kiểm tra node / đường thừa" để xoá.

### Level 95 (Level_95_TJ) — thắng 0 % (Sensible)
- ⚠️ SO có dữ liệu thừa so với prefab 'Map_Level95_TJ' (bỏ qua khi kiểm tra): Graph có 11 node không có trong prefab: Node_24, Node_25, Node_26, Node_27, Node_28, Node_29, Node_30, Node_31, Node_32, Node_33, Node_34 (xoá cả vị trí, hàng xóm, đường đi). Level_95_TJ: spawn ở node không có trong prefab: Node_25, Node_26, Node_31, Node_27, Node_28, Node_29, Node_32, Node_30, Node_34, Node_24, Node_33 (xoá cả entity). → mở LevelConfig / MapGraph, bấm "Kiểm tra node / đường thừa" để xoá.

## Bộ TapJoy: 100 level — LỖI 2, chỉ cảnh báo 11, OK 87

### Level 5 (Level_5_P1) — thắng 100 % (Sensible)
- ⚠️ Phase 3 (Level_5_P3): 'Enemy_Demon_1' (theme Demon) nằm trong level theme Goblin — node Node_11 (phục kích).

### Level 10 (Level_10_P1) — thắng 100 % (Sensible)
- ⚠️ Phase 3 (Level_10_P3): 'Enemy_Demon_1' (theme Demon) nằm trong level theme Goblin — node Node_9 (phục kích).

### Level 14 (Level_14_TJ) — thắng 100 % (Sensible)
- ⚠️ SO có dữ liệu thừa so với prefab 'Map_Level14_TJ Variant' (bỏ qua khi kiểm tra): Level_14_TJ: intro camera node thừa: Node_17. → mở LevelConfig / MapGraph, bấm "Kiểm tra node / đường thừa" để xoá.

### Level 19 (Level_19_TJ) — thắng 100 % (Sensible)
- ⚠️ 'Boss_Skeleton' (theme Skeleton) nằm trong level theme Demon — node Node_20.

### Level 47 (Level_47_TJ) — thắng 100 % (Sensible)
- ⚠️ SO có dữ liệu thừa so với prefab 'Map_Level47' (bỏ qua khi kiểm tra): Level_47_TJ: intro camera node thừa: Node_13, Node_17, Node_9. → mở LevelConfig / MapGraph, bấm "Kiểm tra node / đường thừa" để xoá.

### Level 48 (Level_48_TJ) — thắng 100 % (Sensible)
- ⚠️ SO có dữ liệu thừa so với prefab 'Map_Level48' (bỏ qua khi kiểm tra): Level_48_TJ: intro camera node thừa: Node_17. → mở LevelConfig / MapGraph, bấm "Kiểm tra node / đường thừa" để xoá.

### Level 55 (Level_55_P1) — thắng 100 % (Sensible)
- ⚠️ Phase 3 (Level_55_P3): 'Enemy_Goblin_1' (theme Goblin) nằm trong level theme Demon — node Node_13 (phục kích).

### Level 60 (Level_60_P1) — thắng 100 % (Sensible)
- ⚠️ Phase 3 (Level_60_P3): SO có dữ liệu thừa so với prefab 'Map_Level_60_P3' (bỏ qua khi kiểm tra): Graph có 4 node không có trong prefab: Node_23, Node_24, Node_25, Node_26 (xoá cả vị trí, hàng xóm, đường đi). → mở LevelConfig / MapGraph, bấm "Kiểm tra node / đường thừa" để xoá.

### Level 81 (Level_81_TJ)
- ⛔ levelType = Normal nhưng nội dung là chỉ Boss → phải là Boss.
- ⛔ Mô phỏng: Phase 1: không có goal (Princess / EndRoom, hoặc Boss ở level Boss).
- ⛔ Không mô phỏng được (lỗi ở trên) — coi như KHÔNG thắng được, sửa rồi quét lại.
- ⚠️ SO có dữ liệu thừa so với prefab 'Map_Level81_TJ' (bỏ qua khi kiểm tra): Level_81_TJ: spawn ở node không có trong prefab: Node_17, Node_16, Node_20, Node_21, Node_23, Node_25, Node_26, Node_31, Node_22, Node_19, Node_27, Node_28, Node_29, Node_32, Node_30, Node_18, Node_34, Node_24, Node_33 (xoá cả entity). → mở LevelConfig / MapGraph, bấm "Kiểm tra node / đường thừa" để xoá.

### Level 85 (Level_85_TJ) — thắng 100 % (Sensible)
- ⚠️ SO có dữ liệu thừa so với prefab 'Map_Level85_TJ' (bỏ qua khi kiểm tra): Graph có 4 node không có trong prefab: Node_21, Node_22, Node_23, Node_24 (xoá cả vị trí, hàng xóm, đường đi). Level_85_TJ: spawn ở node không có trong prefab: Node_22, Node_24, Node_21, Node_23 (xoá cả entity). → mở LevelConfig / MapGraph, bấm "Kiểm tra node / đường thừa" để xoá.

### Level 86 (Level_86_TJ) — thắng 100 % (Sensible)
- ⚠️ SO có dữ liệu thừa so với prefab 'Map_Level86_TJ' (bỏ qua khi kiểm tra): Level_86_TJ: intro camera node thừa: Node_17. → mở LevelConfig / MapGraph, bấm "Kiểm tra node / đường thừa" để xoá.

### Level 90 (Level_90_P1)
- ⛔ Multi-Phase: Phase 1 ('Level_90_P1'): cần đúng 1 cửa thoát phase, đang có 2.
- ⛔ Phase 2 (Level_90_P2): enemyTheme = Nam phải đi với Map4, đang là Map3.
- ⛔ Phase 3 (Level_90_P3): enemyTheme = Nam phải đi với Map4, đang là Map3.
- ⛔ Mô phỏng: Phase 1 ('Level_90_P1'): cần đúng 1 cửa thoát phase, đang có 2.
- ⛔ Không mô phỏng được (lỗi ở trên) — coi như KHÔNG thắng được, sửa rồi quét lại.
- ⚠️ Phase 1 (Level_90_P1): SO có dữ liệu thừa so với prefab 'Map_Level_90_P1' (bỏ qua khi kiểm tra): Graph có 1 node không có trong prefab: Node_30 (xoá cả vị trí, hàng xóm, đường đi). Level_90_P1: spawn ở node không có trong prefab: Node_30 (xoá cả entity). → mở LevelConfig / MapGraph, bấm "Kiểm tra node / đường thừa" để xoá.

### Level 95 (Level_95_TJ) — thắng 0 % (Sensible)
- ⚠️ SO có dữ liệu thừa so với prefab 'Map_Level95_TJ' (bỏ qua khi kiểm tra): Graph có 11 node không có trong prefab: Node_24, Node_25, Node_26, Node_27, Node_28, Node_29, Node_30, Node_31, Node_32, Node_33, Node_34 (xoá cả vị trí, hàng xóm, đường đi). Level_95_TJ: spawn ở node không có trong prefab: Node_25, Node_26, Node_31, Node_27, Node_28, Node_29, Node_32, Node_30, Node_34, Node_24, Node_33 (xoá cả entity). → mở LevelConfig / MapGraph, bấm "Kiểm tra node / đường thừa" để xoá.

