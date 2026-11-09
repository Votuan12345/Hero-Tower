# VFX Mobile Shader Summary 1 — Hero Tower

Session 2026-11-06 → 2026-11-09, branch `relic-system`. Chat **tối ưu** (không phải refactor). Spec `docs/superpowers/specs/2026-11-06-vfx-mobile-particle-shader-design.md`, plan `docs/superpowers/plans/2026-11-06-vfx-mobile-particle-shader.md`. **Chưa commit** (user tự commit).

## 1. Đã làm

- Shader HLSL URP Unlit thay Shader Graph Hovl, **hình giống hệt** (parity tự động):
  - `HeroTower/VFX/Particle Blend` (thay `HS_Blend_CG`) — keyword `_NOISE_ON`, `_FLOW_ON`, `_CENTERGLOW_ON` (toggle `_UseNoise`, `_UseFlow`, `_Usecenterglow`). Render state từ property material (`_SrcBlend/_DstBlend/...`).
  - `HeroTower/VFX/Sword Slash` (thay `HS_SwordSlash`) — keyword `_FLOW_ON`; render state **cố định** như graph.
  - File: `Assets/_Game/Shaders/VFX/VfxParticleCommon.hlsl`, `VfxParticleBlend.shader`, `VfxSwordSlash.shader`.
- Tool `HeroTower/VFX/Mobile Shader Migration` (`Assets/_Game/Scripts/ToolEditor/Editor/Vfx/`): Scan (Addressables + build scenes + `_Game`), Parity Check (render cũ/mới cạnh nhau, so pixel), Apply (đổi shader + keyword, Undo). Logic thuần `VfxShaderMigration.cs`, phần Unity `VfxMaterialMigrator.cs`, `VfxParityRenderer.cs`.
- **Đã Apply 60 material**: 55 → Particle Blend, 5 → Sword Slash (`SwordSlash2` + 4 bản màu trong `_Game/Materials/Particle/Sword`, `Bow/Trails73cg2`). Parity trước Apply: 60/60 OK (đa số 0–2/255; có Flow tối đa 9/255 ở ≤0,25% pixel).
- Test: `Tests/Vfx/` (shader asset, migration, parity) 55 test; toàn bộ EditMode **659/659**.

## 2. Hiệu quả (GLSL GLES3, đếm câu lệnh — ước lượng)

| | Fragment cũ → mới | Texture sample |
|---|---|---|
| Blend chỉ MainTex (đa số) | 180 → 36 | 5 → 1 |
| Blend Noise | 180 → 40 | 5 → 2 |
| Blend Noise+Flow+CenterGlow | 180 → 57 | 5 → 4 |
| SwordSlash | 132 → 109 | 4 → 3 |

## 3. Sự thật về graph Hovl (đã xác minh bằng code sinh ra — `ShaderGraphImporter.GetShaderText` qua reflection)

- Sample dùng `GetTransformedUV` → **có áp `_ST`**. Pan = `uv*ST + speed*t`; cộng thời gian ở **fragment** (nội suy thời gian lớn từ vertex mất chính xác).
- Thời gian là `_TimeParameters.x` (khác `_Time.y` ở Edit mode).
- `_Color` của Blend_CG **không nối** → bỏ qua. Fresnel/Depth/OnlyColor không material nào dùng.
- Noise random offset `fmod(uv0.w, 0.9999)`; emMul = `clamp(uv0.x == uv1.x ? 0 : uv1.x, 1, 1e6)`.
- SwordSlash: dissolve `thr >= d`, Hue Normalized + Saturation (chép code node).

## 4. Bẫy kỹ thuật

- Parity: render 2 material **trong cùng một lần render** (cùng thời gian), tắt `ShaderUtil.allowAsyncCompilation` + render khởi động 1 lần (lần đầu sau import có thể ra placeholder).
- Test parity phải dựng material gốc bằng shader Hovl + `CopyPropertiesFromMaterial` (asset giờ đã là shader mới).
- Texture Clamp + scroll theo thời gian → rỗng khi Editor chạy lâu; test scroll dùng texture Repeat.
- Hai chat cùng chạy test trên một Editor → treo pipeline CLI (phải restart Unity). Chạy test tuần tự.
- `eval_file` không thấy type của Assembly-CSharp-Editor → gọi qua reflection; không dùng `using` trong eval.

## 5. Còn lại

1. **Play test** (user): đòn chém (4 màu), mũi tên thường/lửa/băng/ánh sáng, flash trúng, trail; Frame Debugger thấy `HeroTower/VFX/*`; so ảnh trên máy thật.
2. Lượt sau (chưa làm): `HS_Blend_TwoSides`, `HS_BlendDistort`, `HS_Explosion`, các `.shader` Hovl (5 material); tính năng làm đẹp (gradient ramp, channel packing, custom vertex streams); giảm overdraw.
3. Atlas UI (đã thảo luận: chia theo vòng đời — Common, Ingame, Relic, mỗi popup một atlas; nền/khung popup lớn để ngoài, ưu tiên 9-slice; `Sprites/UI/Demo` không dùng, phải tách khỏi atlas). Chưa tạo atlas.
