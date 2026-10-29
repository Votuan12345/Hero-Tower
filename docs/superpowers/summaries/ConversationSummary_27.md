# Conversation Summary 27 — Hero Tower (tutorial cửa thoát phase, portal shader cho cửa thoát phase)

Tiếp nối `ConversationSummary_26.md` (cùng thư mục). Session 2026-10-28, branch `relic-system`. Chỉ ghi hình dạng kỹ thuật để AI tiếp tục.

**Chưa commit:** toàn bộ nội dung dưới đây (user tự commit). Unity MCP hoạt động trong session này (compile/shader check qua `execute_code`, `ShaderUtil.ShaderHasError`).

## 0. Quy tắc làm việc (giữ nguyên)

- Tiếng Việt, xưng "mình", gọi user "bạn". Đọc code thật trước khi đề xuất; nhiều lựa chọn thì hỏi; sửa đúng chỗ.
- Không `git commit`/`git add`. Cuối việc thì "Báo file".
- Folder thật là `GamePlay/` (git phân biệt hoa thường; `git diff` với path `Gameplay/` không ra gì).

## 1. Tutorial chỉ tay vào cửa thoát phase

- Spec/plan: `docs/superpowers/specs/2026-10-28-phase-door-tutorial-design.md`, `docs/superpowers/plans/2026-10-28-phase-door-tutorial.md`.
- `Manager/Tutorial/PhaseDoorTutorialManager.cs` (mới, khuôn `TeleportTutorialManager`): `tutorialLevelId` (Inspector, user đặt **4** = level 5), chỉ phase index 0, cờ `PlayerData.isPhaseDoorTutorialDone` (+ reset).
  - `HasPendingTutorial(phaseIndex)`, `PlayAsync(door, ct)`: khoá HUD/player/camera → camera focus cửa song song anim mở → `TutorialTargetingUtility.FocusHighlightWaitSelectionAsync` (cameraController null, đã focus) chờ tap node cửa → lưu cờ; finally mở lại input. Huỷ (Restart/Home) → không lưu cờ.
- `GameManager.PhaseExitRevealFlowAsync`: có tutorial pending → `door.Open()` (KHÔNG `RevealPhaseExitAsync`/camera reveal/Skip) → `ResumeAfterPhaseGoal()` → `await PlayAsync` → return. `IsPhaseExitRevealRunning` giữ true suốt tutorial → hàng chờ Idle Relic không chen vào. Field `phaseDoorTutorialManager` + property.
- Bug gặp: field `GameManager.phaseDoorTutorialManager` chưa gán (GameManager là prefab instance trong `Main.unity`, gán qua override) → đã gán qua MCP, user Save scene.

## 2. Portal shader trong lòng cửa thoát phase

Spec: `docs/superpowers/specs/2026-10-28-phase-door-portal-design.md` (bản đầu là Shader Graph; hướng dẫn node cũ: `...-portal-shadergraph.md` — đã bỏ, xem dưới).

### Diễn biến
- Thử Shader Graph `Shaders/PortalDoor.shadergraph` (user tự nối) → xấu (sáng trắng, vân vòng tròn như gợn nước, seam polar). Chuyển sang **HLSL viết tay** (user đồng ý: "chỉ cần phù hợp"). Graph cũ vẫn compile (dùng `ArchMask_float` trong `.hlsl`), không dùng nữa.

### File
- `Assets/_Game/Shaders/PhaseDoorPortal.shader` — `HeroTower/PhaseDoorPortal`, URP, pass mặc định (SRPDefaultUnlit), `Blend SrcAlpha OneMinusSrcAlpha`, `Cull Off ZWrite Off`, nhân vertex color của SpriteRenderer. `_MainTex` [PerRendererData] không dùng.
- `Assets/_Game/Shaders/PhaseDoorPortal.hlsl` — toàn bộ tính toán (`PhaseDoorPortal(...)`) + `ArchMask_float/_half` (cho graph cũ).
- Material: `Shaders/PhaseDoorPortal_Theme1/2/3.mat`. Theme1 xanh lá, **Theme2 đổi sang xanh dương** (giống teleport), Theme3 tím.

### Hiệu ứng
- Lòng sâu: `lerp(DeepColor, MidColor, pow(edge, DepthPower))` — tối giữa, sáng ra mép.
- Xoáy: fbm noise **xoay quanh tâm** (không polar → không seam), gần tâm xoắn mạnh (`SwirlTwist/(r+0.25)`); `n1` fbm 3 tầng + `n2` 1 tầng.
- Viền: `rimColor * rim * RimIntensity` — **RimIntensity = 0** trên cả 3 material (user muốn bỏ viền trắng). Rim Color HDR > 1 không Bloom → bạc trắng.
- Đốm sáng: lưới log-polar (số cột nguyên → không seam), xoắn hút vào tâm, dùng `RimColor`.
- `_Reveal` (0..1): hiện dần từ giữa ra mép theo dáng vòm.

### Dáng / khớp khung (quan trọng)
- Mask procedural: thân chữ nhật + vòm elip. `ArchWidth`, `ArchSpring` (chỗ bắt đầu cong), `ArchRadius`, `Skew` (nghiêng isometric phần vòm, âm = dốc xuống phải), `EdgeSoftness`, `PortalCenter`.
- **Đáy là đường thẳng riêng** `BottomLeft` → `BottomRight` (UV gốc, KHÔNG theo Skew) + `BottomSoftness` (0.005, sắc) — vì đáy cửa không có gì che, phải khớp ngưỡng.
- `edge = max(e, 1 - bottomGap/halfW)` → đáy cũng có độ sáng dần/viền như các mép.
- **`ShapeZoom`**: dáng bị giới hạn trong quad sprite; Zoom > 1 thu dáng vào giữa quad để chừa lề. Quy tắc: **scale sprite = 1.8 × ShapeZoom** (1.8 = scale gốc khi user căn vòm). Hiện: Zoom **2.5**, scale **4.5** → chân kéo xuống được tới ~−0.75.
- Portal object: `Square` (SpriteRenderer, sprite Square 256px ppu 256) con của `Model` trong prefab, đặt sau skeleton cửa.

### Code DoorEntity (`GamePlay/Entity/DoorEntity.cs`)
- `[Header("Phase Exit Portal")] portalRenderer`, `portalRevealDuration = 0.6`.
- `PlayOpenVisualAsync` → `PlayPortalReveal()` (DOTween 0→1, OutSine, SetLink). `PlayClosedVisual` → kill tween + `SetPortalReveal(0)` (pool reset).
- `SetPortalReveal`: `portalRenderer.enabled = value > 0` (cửa đóng → không draw call), set `_Reveal` qua MaterialPropertyBlock (Get trước để giữ `_MainTex`).

### Tối ưu mobile (đã làm)
- Renderer tắt khi cửa đóng; early-out `[branch]` khi alpha ≤ 0.001 (lề quad ~85–90% diện tích → gần như miễn phí); `n2` còn 1 tầng noise; `SparkleIntensity = 0` → bỏ cả khối đốm sáng. Không texture sample. Chưa đổi `half` (rủi ro vỡ noise do `_Time.y`).

### Còn lại / kiểm
- **`effectFloorRenderers` của 3 prefab `Door_PhaseExit_Theme1..3` đang rỗng** → portal KHÔNG tự nhận order cửa − 1; cần kéo `Square` vào list (hoặc kiểm sorting tay) — chưa báo user xử lý.
- `portalRenderer` đã gán ở cả 3 prefab. Kiểm scale 4.5 + material đúng theme ở cả 3 prefab; căn `BottomLeft/Right` từng theme.
- Play test: mở cửa phase → portal hiện dần cùng `cua_mo`; cửa thường không ảnh hưởng.

## 3. Camera (CHƯA SỬA — để nguyên)

- Đo bằng `Core/Camera/CameraJitterProbe.cs` (TEMP, `#if UNITY_EDITOR`, tự tạo khi Play, ghi `Temp/CameraJitter.csv`): tween/Cinemachine mượt (Anchor 20 u/s đều), giật do **nhịp frame** (15-15-20ms) + máy test Galaxy A22 4G màn 90Hz với `targetFrameRate = 60`, `androidUseSwappy: 0`.
- Đề xuất chờ user chọn: A = FPS theo refresh rate (có trần) + bật Optimized Frame Pacing; B = giữ 60 + chỉ Frame Pacing. Phụ: `introEase/focusEase = Linear` trong scene; `InvalidateVirtualCamera()` cuối tween gây snap nhỏ.
- Xoá `CameraJitterProbe.cs` khi xử lý xong camera.

## 4. Báo file (chưa commit)

- Mới: `Scripts/Manager/Tutorial/PhaseDoorTutorialManager.cs`, `Shaders/PhaseDoorPortal.shader`, `Shaders/PhaseDoorPortal.hlsl`, `Shaders/PhaseDoorPortal_Theme1/2/3.mat`, `Scripts/Core/Camera/CameraJitterProbe.cs` (temp), specs/plan 2026-10-28.
- Sửa: `PlayerData.cs`, `GameManager.cs`, `DoorEntity.cs`, 3 prefab `Door_PhaseExit_Theme1..3`, `Main.unity` (gán tutorial manager).
- Của user (không phải AI): `PortalDoor.shadergraph`, `PortalDoor Mat.mat`, `PhaseStartBannerUI.cs` (1 dòng).

## 5. Bước tiếp theo

Chat mới: đọc file này trước. Hỏi user: kéo portal vào `effectFloorRenderers`, kết quả Play test portal 3 theme, chọn A/B cho camera.
