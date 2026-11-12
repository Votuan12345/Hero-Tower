# VFX Mobile Particle Shader — Design

Ngày: 2026-11-06 · Branch: `relic-system` · Chat: tối ưu (không phải refactor)

## 1. Mục đích

VFX cung/chém trong game dùng Shader Graph của Hovl, quá nặng cho mobile. Viết shader HLSL URP Unlit thay thế, **hình ảnh giống hệt bản cũ** (lượt này không thêm tính năng làm đẹp), nhẹ hơn rõ rệt.

- **Goals:** cùng kết quả pixel với bản cũ trong điều kiện game hiện tại; chỉ tính phần material thực sự dùng; tương thích SRP Batcher; đổi shader không mất giá trị material.
- **Non-goals:** gradient ramp, channel packing, Custom Vertex Streams mới, giảm overdraw/particle count (lượt sau). Không đụng HS_Blend_TwoSides / HS_BlendDistort / HS_Explosion / các `.shader` Hovl khác (5 material, lượt sau).
- **Anti-goals:** hiệu ứng nhìn khác đi (màu, độ sáng, độ trong, tốc độ trôi UV); phải gán lại prefab; xoá/sửa file shader Hovl gốc.

## 2. Hiện trạng (đã đo)

Truy từ Addressables + `_Game` → material → shader:

| Shader | Material dùng trong game |
|---|---|
| `HS_Blend_CG.shadergraph` | 54 (29 Alpha, 25 Additive qua material override) |
| `HS_SwordSlash.shadergraph` | 1 (`SwordSlash2.mat`) |

Tính năng bật trên 54 material Blend_CG: Noise 11, Flow 8, Mask 6, Center glow 3, Fresnel 0, Use only color 0. Depth bật 30 nhưng **vô tác dụng**: URP-Mobie tắt Depth Texture, camera theo pipeline, sprite/Spine không ghi depth. Fog trong `Main.unity` tắt. Unity 6000.0.73f1, URP 17.0.4.

Vấn đề: mọi toggle là Branch trên float → luôn sample 4 texture + Fresnel + Scene Depth cho mọi pixel. SwordSlash đổi RGB↔HSV mỗi pixel.

## 3. Approaches

| | Cách | Trade-off |
|---|---|---|
| **A (chọn)** | Shader HLSL viết tay, `shader_feature_local` cho từng tính năng | Nhẹ nhất, kiểm soát hoàn toàn; art không sửa bằng node |
| B | Nhân bản Shader Graph, Branch → Keyword | Nhanh, art sửa được; code sinh ra vẫn nặng hơn |
| C | Chỉ chỉnh asset (overdraw, texture) | Rủi ro thấp; không sửa gốc vấn đề |

User chọn A, lượt đầu "giống hệt trước".

## 4. Thiết kế

### 4.1 File

```
Assets/_Game/Shaders/VFX/
  VfxParticleCommon.hlsl          // struct, CBUFFER helper, pan UV
  VfxParticleBlend.shader         // thay HS_Blend_CG  → "HeroTower/VFX/Particle Blend"
  VfxSwordSlash.shader            // thay HS_SwordSlash → "HeroTower/VFX/Sword Slash"
Assets/_Game/Scripts/ToolEditor/Editor/Vfx/
  VfxShaderMigration.cs           // logic thuần: material props → keywords/cảnh báo
  VfxShaderMigrationWindow.cs     // EditorWindow: quét, báo cáo, áp dụng
Assets/_Game/Scripts/ToolEditor/Editor/Tests/Vfx/
  VfxShaderMigrationTests.cs
```

Hai shader riêng (chung một include) thay vì một uber gộp: toán của SwordSlash (dissolve, hue, add color) khác hẳn Blend_CG, gộp chỉ thêm keyword và khó đọc. *(call của mình)*

Không có code runtime; không đụng Gameplay/UI.

### 4.2 Hợp đồng chung

- **Giữ đúng tên property** mà material đang lưu (`_MainTex`, `_Noise`, `_Flow`, `_Mask`, `_SpeedMainTexUVNoiseZW`, `_DistortionSpeedXYPowerZ`, `_Emission`, `_Opacity`, `_Usecenterglow`, `_MainTexture`, `_EmissionTex`, `_Dissolve`, `_SpeedFlow`, `_Flowpower`, `_AddColor`, `_Remap`, `_Desaturation`, `_Usesmoothdissolve`…) → đổi `m_Shader` là giữ giá trị.
- Render state (Particle Blend) lấy từ property có sẵn trên material, default khớp graph `_SrcBlend 1, _DstBlend 0, _SrcBlendAlpha 1, _DstBlendAlpha 0`: `Blend [_SrcBlend] [_DstBlend], [_SrcBlendAlpha] [_DstBlendAlpha]`, `ZWrite [_ZWrite]`, `ZTest [_ZTest]`, `Cull [_Cull]`. **Sword Slash: render state cố định** như graph (`Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha`, Cull Off, ZWrite Off, ZTest LEqual) — graph không bật material override nên `_SrcBlend` trên material bị bỏ qua.
- Queue `Transparent`, 1 pass `UniversalForward`, không ShadowCaster/DepthOnly. Không fog, không instancing.
- `CBUFFER_START(UnityPerMaterial)` chứa mọi property (kể cả `_ST`) → SRP Batcher.
- Vertex input: `TEXCOORD0` float4, `TEXCOORD1` float4, `COLOR` — đúng như Shader Graph đọc (custom data của Particle System nằm ở `.zw` / UV1).
- Panning theo `_Time.y` tính ở **vertex** (tuyến tính → nội suy chính xác). UV giữ `float` (thời gian lớn), màu dùng `half`. Không `frac` offset (texture Clamp sẽ đổi hình).
- **Sửa 2026-11-09 (đọc code sinh ra từ graph):** Shader Graph sample bằng `GetTransformedUV` → **có áp `_ST`** cho mọi texture. Pan `(uv + speed/tiling*t)*ST + offset` = `uv*ST.xy + ST.zw + speed*t`; phần `+ speed*t` cộng ở fragment (nội suy giá trị thời gian lớn từ vertex mất độ chính xác). Thời gian dùng `_TimeParameters.x` như graph (khác `_Time.y` ở Edit mode).
- Texture null → sample texture mặc định của property graph (xác minh `white`/`grey`/`black` từng property trong graph và đặt default `.shader` khớp).

### 4.3 VfxParticleBlend (≡ HS_Blend_CG với Fresnel = 0, Depth = vô hiệu)

Công thức (đọc từ graph):

```
t        = _Time.y
flowOff  = 0
#if _FLOW_ON
  flowUV  = uv0.xy + _DistortionSpeedXYPowerZ.xy / tiling(_Flow) * t
  flowOff = (Flow(flowUV) * Mask(uv0.xy)).xy * _DistortionSpeedXYPowerZ.z / tiling(_MainTex)
#endif
mainUV   = uv0.xy + _SpeedMainTexUVNoiseZW.xy / tiling(_MainTex) * t - flowOff
col      = MainTex(mainUV)                      // rgba
#if _NOISE_ON
  noiseUV = uv0.xy + _SpeedMainTexUVNoiseZW.zw / tiling(_Noise) * t + fmod(uv0.w, 0.9999)   // hằng số trong graph là 0.9999
  col    *= Noise(noiseUV)
#endif
rgb      = col.rgb
#if _CENTERGLOW_ON
  m    = Mask(uv0.xy)
  rgb *= saturate(m * saturate(m - (1 - uv0.z)))   // graph dùng rgba, lấy .rgb
#endif
emMul    = clamp((uv0.x == uv1.x) ? 0 : uv1.x, 1, 1e6)   // tính ở vertex
outRGB   = rgb * _Emission * vertexColor.rgb * emMul
outA     = saturate(vertexColor.a * col.a * _Opacity)
```

- **`_Color` KHÔNG được dùng** — trong graph property `_Color` không nối vào đâu. Material có `_Color` khác trắng hiện không có tác dụng; shader mới cũng bỏ qua để giữ y hình.
- Noise null + `_NOISE_ON` tắt ≡ nhân texture mặc định của graph — builder xác minh default là white (nếu không, keyword bật theo default thật).
- Flow: bật `_FLOW_ON` khi `_DistortionSpeedXYPowerZ.z != 0` (kể cả Flow null — graph vẫn sample texture mặc định → lệch UV cố định). `.z == 0` → offset luôn 0 → tắt.
- Mask null khi Center glow/Flow bật → sample default (white) như graph.
- Fresnel, Use only color, Multiply texture, Texture opacity, Depth power: **không có trong shader mới** (Fresnel = 0 ở mọi material → các nhánh này không ảnh hưởng). Tool cảnh báo nếu gặp material bật Fresnel/Use only color.

### 4.4 VfxSwordSlash (≡ HS_SwordSlash)

```
flow     = Flow(uv0.xy + _SpeedFlow.xy / tiling(_Flow) * t) * _Flowpower      // _FLOW_ON khi _Flowpower != 0
mainA    = MainTexture(uv0.xy - flow.xy / tiling(_MainTexture) + _SpeedMainTexUVNoiseZW.xy / tiling(_MainTexture) * t).a
disUV    = uv0.xy + _SpeedMainTexUVNoiseZW.zw / tiling(_Dissolve) * t + float2(0, uv1.w)
d        = Dissolve(disUV).r
thr      = step(1 - uv0.x, uv0.w) * (_Usesmoothdissolve ? 1 : uv0.z)
mask     = (thr >= d) ? 1 : 0          // Comparison GreaterOrEqual (đã xác minh)
emTex    = EmissionTex(uv0.xy - flow.xy / tiling(_EmissionTex))
c        = Saturation(Hue(emTex.rgb, uv1.z), 1 - _Desaturation)
c        = clamp(remap(c, 0..1 → _Remap.xy), 0, 1)
outRGB   = _AddColor.rgb * vc.rgb + _Emission * c * vc.rgb
outA     = vc.a * saturate(mainA * _Opacity) * mask
```

- Hue/Saturation: giữ đúng toán của node Shader Graph (Hue mode **Normalized**, đã xác minh). **Luôn tính, không keyword**: `SwordSlash2` có `_Desaturation = 0.8` nên luôn cần, và chỉ có 1 material.
- Đã xác minh (2026-11-06): texture default của mọi property là `white`; Comparison của Blend_CG (`emMul`) là Equal; UV không nối của TilingAndOffset/Sample là UV0.

### 4.5 Tool chuyển material

`VfxShaderMigration` (C# thuần, test được):
- Input: snapshot property của material (float/vector/texture-null) + tên shader cũ.
- Output: shader đích, danh sách keyword bật, danh sách cảnh báo (Fresnel/Use only color bật, property thiếu, giá trị lạ).

`VfxShaderMigrationWindow` (menu `HeroTower/VFX/Mobile Shader Migration`):
1. **Quét**: material dùng 2 shader cũ **và** là dependency của nội dung build (Addressables entries + scene trong Build Settings + `_Game` prefab/scene) qua `AssetDatabase.GetDependencies(recursive)`.
2. **Báo cáo**: bảng material → keyword → cảnh báo. Không ghi gì.
3. **Áp dụng**: đổi shader, set keyword, `EditorUtility.SetDirty`, `AssetDatabase.SaveAssets`. Có Undo.
4. **Parity check** (nút riêng): render mỗi material lên quad 256×256 bằng shader cũ và shader mới cùng một frame vào RenderTexture, báo sai khác pixel lớn nhất. Quad có vertex color và custom data cố định trên UV0.zw / UV1 để đi qua cả nhánh center glow, emMul, random noise offset, dissolve.

Material Hovl đang có thay đổi chưa commit (`Circle82cg`, `Fire1cg`, `Mask39bcg`, `Smoke3bcg`, `SmokeBCG`, `Snow4cg`, `Trail26bcg`…): báo user trước khi Áp dụng. Rollback = git.

## 5. Giữ nguyên hành vi

- Hình ảnh như cũ trong điều kiện hiện tại (Depth Texture tắt, Fresnel không dùng). Khác biệt có chủ đích: nếu sau này bật Depth Texture, shader mới **không** có soft particle (bản cũ sẽ có).
- Prefab, Addressables, Particle System không đổi; chỉ `m_Shader` + keyword trên material.
- Shader Hovl gốc giữ nguyên trong project.

## 6. Kiểm tra

- EditMode: `VfxShaderMigrationTests` — mapping keyword (Noise/Flow/CenterGlow/SwordSlash), cảnh báo Fresnel/OnlyColor, material thiếu field. Chạy toàn bộ EditMode sau khi xong.
- Compile shader không lỗi/warning trên Android (GLES3/Vulkan).
- Parity check trong tool: sai khác ≤ 2/255 mỗi kênh (sai số half/nén).
- So sánh số lệnh: "Compile and show code" GLES3 bản cũ vs mới cho material Blend_CG chỉ MainTex, có Noise+Flow, và SwordSlash2.
- Play test (user): đòn chém, các loại mũi tên/flash/trail ở 1–2 level; Frame Debugger thấy shader `HeroTower/VFX/*`; so ảnh chụp trước/sau.

## 7. Để builder quyết

Tên keyword cụ thể, cấu trúc include, cách viết window, cách lấy danh sách Addressables entries, ngưỡng parity chính xác — miễn giữ đúng §4–§5.
