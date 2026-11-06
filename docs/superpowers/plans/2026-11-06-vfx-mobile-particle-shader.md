# VFX Mobile Particle Shader Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Hai shader HLSL URP Unlit (`HeroTower/VFX/Particle Blend`, `HeroTower/VFX/Sword Slash`) thay HS_Blend_CG + HS_SwordSlash với hình ảnh giống hệt, kèm tool chuyển material và parity check.

**Architecture:** Shader viết tay, mỗi tính năng là `shader_feature_local`, panning UV ở vertex, CBUFFER UnityPerMaterial. Logic chọn keyword là C# thuần (`VfxShaderMigration`) test bằng EditMode; parity renderer render material bằng shader cũ và mới vào RenderTexture để so pixel; EditorWindow chỉ điều phối.

**Tech Stack:** Unity 6000.0.73f1, URP 17.0.4 (ShaderLibrary `Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl`), Unity Test Framework 1.6.0 (EditMode, Assembly-CSharp-Editor).

**Spec:** `docs/superpowers/specs/2026-11-06-vfx-mobile-particle-shader-design.md`

## Global Constraints

- Hình ảnh giống hệt bản cũ trong điều kiện hiện tại (Depth Texture tắt, Fresnel không dùng). Không thêm tính năng làm đẹp.
- Giữ đúng tên property material đang lưu (spec §4.2); `_Color` của Blend_CG **không dùng**.
- Render state từ property: `Blend [_SrcBlend] [_DstBlend], [_SrcBlendAlpha] [_DstBlendAlpha]`, `ZWrite [_ZWrite]`, `ZTest [_ZTest]`, `Cull [_Cull]`; default `_SrcBlend 5, _DstBlend 10, _SrcBlendAlpha 1, _DstBlendAlpha 10, _ZWrite 0, _ZTest 4, _Cull 0`.
- Một pass `Tags{"LightMode"="UniversalForward"}`, Queue Transparent, không fog/instancing/shadow/depth pass.
- Texture default `"white"` cho mọi texture property.
- Tiling KHÔNG nhân vào UV; chỉ tốc độ pan chia cho tiling (`_X_ST.xy`).
- UV `float`, màu `half`; không `frac` offset thời gian.
- Không xoá/sửa shader Hovl gốc. Không code runtime.
- Comment tối thiểu. **Không `git add`/`git commit`** — bước cuối mỗi task là liệt kê file cho user.
- Verify bằng Unity CLI: `unity recompile --project-path "G:/Project Unity/Hero Tower"`, `unity command run_tests --mode EditMode --project-path "G:/Project Unity/Hero Tower"`. File mới cần `AssetDatabase.Refresh()` (qua `unity command eval_file`) trước khi test thấy. Editor ở nền dễ timeout → nhờ user focus Unity.

## Review Focus

1. **Material Additive (SrcAlpha One)** phải giữ additive sau khi đổi shader — parity test có case additive (Task 4).
2. **Material thiếu field render state** (17 material không có `_SrcBlendAlpha`) → nhận default đúng như graph — test default property (Task 1, Task 2).
3. **Texture null khi keyword tắt** (Noise/Mask null) phải cho kết quả bằng texture white của graph — parity case Noise null (Task 4).
4. **Custom data particle** (UV0.z center glow, UV0.w noise offset, UV1.x emMul > 1, UV1.z hue, UV1.w dissolve) — parity mesh có custom data khác 0 (Task 4).
5. **Tiling ≠ 1 kèm tốc độ pan** — chỉ chia tốc độ, không scale UV — parity case `_MainTex` tiling (2,2) + speed (Task 4).

---

### Task 1: Include chung + shader Particle Blend

**Files:**
- Create: `Assets/_Game/Shaders/VFX/VfxParticleCommon.hlsl`
- Create: `Assets/_Game/Shaders/VFX/VfxParticleBlend.shader`
- Test: `Assets/_Game/Scripts/ToolEditor/Editor/Tests/Vfx/VfxShaderAssetTests.cs`

**Interfaces:**
- Produces: shader name `"HeroTower/VFX/Particle Blend"`; keywords `_NOISE_ON`, `_FLOW_ON`, `_CENTERGLOW_ON`; include gồm `struct VfxAttributes { float4 positionOS:POSITION; half4 color:COLOR; float4 uv0:TEXCOORD0; float4 uv1:TEXCOORD1; }` và `float2 VfxPan(float2 speed, float4 st)` trả `speed / st.xy * _Time.y`.

- [ ] **Step 1: Viết test fail** — namespace `HeroTower.ToolEditor.Vfx.Tests`, class `VfxShaderAssetTests`:

```csharp
[Test] public void ParticleBlend_Compiles()
{
    var s = Shader.Find("HeroTower/VFX/Particle Blend");
    Assert.IsNotNull(s);
    Assert.IsFalse(ShaderUtil.ShaderHasError(s));
}

[TestCase("_MainTex")][TestCase("_Noise")][TestCase("_Flow")][TestCase("_Mask")]
[TestCase("_SpeedMainTexUVNoiseZW")][TestCase("_DistortionSpeedXYPowerZ")]
[TestCase("_Emission")][TestCase("_Opacity")][TestCase("_Usecenterglow")]
public void ParticleBlend_HasProperty(string name)
    => Assert.GreaterOrEqual(Shader.Find("HeroTower/VFX/Particle Blend").FindPropertyIndex(name), 0);

[TestCase("_SrcBlend", 5f)][TestCase("_DstBlend", 10f)][TestCase("_SrcBlendAlpha", 1f)]
[TestCase("_DstBlendAlpha", 10f)][TestCase("_ZWrite", 0f)][TestCase("_ZTest", 4f)][TestCase("_Cull", 0f)]
[TestCase("_Emission", 1f)][TestCase("_Opacity", 1f)]
public void ParticleBlend_DefaultFloat(string name, float expected)
{
    var s = Shader.Find("HeroTower/VFX/Particle Blend");
    Assert.AreEqual(expected, s.GetPropertyDefaultFloatValue(s.FindPropertyIndex(name)));
}
```

- [ ] **Step 2: Chạy test, xác nhận FAIL** (`Shader.Find` trả null). Lệnh: Refresh + `unity command run_tests --mode EditMode`. Expected: các test `ParticleBlend_*` fail.

- [ ] **Step 3: Viết `VfxParticleCommon.hlsl` và `VfxParticleBlend.shader`** theo công thức spec §4.3. Varyings: `uvMain.xy` (uv0 + pan main), `uvNoise.xy` (uv0 + pan noise + `fmod(uv0.w,1)`), `uvFlow.xy` (uv0 + pan flow), `uv0raw` (xy cho Mask, z cho center glow), `emMul` (vertex: `clamp(uv0.x == uv1.x ? 0 : uv1.x, 1, 1e6)`), `color`. Flow/Noise/Mask sample chỉ nằm trong `#if` keyword tương ứng. Mask sample chung khi cả `_FLOW_ON` và `_CENTERGLOW_ON`. Property `_Usecenterglow` vẫn khai báo (tool đọc) nhưng shader dùng keyword. Khai báo luôn các property render state ở Global Constraints. Toàn bộ property trong `CBUFFER_START(UnityPerMaterial)`.

- [ ] **Step 4: Recompile + chạy test, xác nhận PASS.** Expected: mọi `ParticleBlend_*` pass, console không có shader warning.

- [ ] **Step 5: Báo file** (3 file trên + `.meta`).

---

### Task 2: Shader Sword Slash

**Files:**
- Create: `Assets/_Game/Shaders/VFX/VfxSwordSlash.shader`
- Modify test: `Assets/_Game/Scripts/ToolEditor/Editor/Tests/Vfx/VfxShaderAssetTests.cs`

**Interfaces:**
- Consumes: `VfxParticleCommon.hlsl` (Task 1).
- Produces: shader name `"HeroTower/VFX/Sword Slash"`; keyword `_FLOW_ON`.

- [ ] **Step 1: Thêm test fail** — `SwordSlash_Compiles`, `SwordSlash_HasProperty` với `_MainTexture, _EmissionTex, _Dissolve, _Flow, _SpeedMainTexUVNoiseZW, _SpeedFlow, _Flowpower, _Emission, _Opacity, _AddColor, _Remap, _Desaturation, _Usesmoothdissolve`, `SwordSlash_DefaultFloat` với render state như Task 1 cộng `_Opacity 1, _Emission 1, _Desaturation 0, _Flowpower 0`, và `SwordSlash_DefaultRemap` assert `GetPropertyDefaultVectorValue("_Remap") == new Vector4(-2,1,0,0)`.

- [ ] **Step 2: Chạy test, xác nhận FAIL.**

- [ ] **Step 3: Viết `VfxSwordSlash.shader`** theo spec §4.4 (dissolve UV = uv0 + pan + (0, uv1.w); mask = `thr >= d`; output BaseColor là `outRGB`, không có nhánh emission ×1e5). Hue (Normalized) và Saturation là bản chép đúng node Shader Graph:

```hlsl
half3 VfxHueNormalized(half3 c, half offset)
{
    float4 K = float4(0.0, -1.0 / 3.0, 2.0 / 3.0, -1.0);
    float4 P = lerp(float4(c.bg, K.wz), float4(c.gb, K.xy), step(c.b, c.g));
    float4 Q = lerp(float4(P.xyw, c.r), float4(c.r, P.yzx), step(P.x, c.r));
    float D = Q.x - min(Q.w, Q.y);
    float E = 1e-10;
    float3 hsv = float3(abs(Q.z + (Q.w - Q.y) / (6.0 * D + E)), D / (Q.x + E), Q.x);
    float hue = hsv.x + offset;
    hsv.x = (hue < 0) ? hue + 1 : (hue > 1) ? hue - 1 : hue;
    float4 K2 = float4(1.0, 2.0 / 3.0, 1.0 / 3.0, 3.0);
    float3 P2 = abs(frac(hsv.xxx + K2.xyz) * 6.0 - K2.www);
    return hsv.z * lerp(K2.xxx, saturate(P2 - K2.xxx), hsv.y);
}

half3 VfxSaturation(half3 c, half s)
{
    half luma = dot(c, half3(0.2126729, 0.7151522, 0.0721750));
    return luma.xxx + s.xxx * (c - luma.xxx);
}
```

Hai hàm này đặt trong `VfxParticleCommon.hlsl`. Hue/Saturation luôn tính (không keyword). Flow sample chỉ trong `_FLOW_ON`.

- [ ] **Step 4: Recompile + chạy test, xác nhận PASS.**

- [ ] **Step 5: Báo file.**

---

### Task 3: Logic chọn keyword (C# thuần)

**Files:**
- Create: `Assets/_Game/Scripts/ToolEditor/Editor/Vfx/VfxShaderMigration.cs`
- Test: `Assets/_Game/Scripts/ToolEditor/Editor/Tests/Vfx/VfxShaderMigrationTests.cs`

**Interfaces:**
- Produces (namespace `HeroTower.ToolEditor.Vfx`):
  - `enum VfxSourceShader { BlendCG, SwordSlash }`
  - `sealed class VfxMaterialSnapshot` — ctor `(IReadOnlyDictionary<string,float> floats, IReadOnlyDictionary<string,Vector4> vectors, IReadOnlyCollection<string> assignedTextures)`; `float GetFloat(string name, float fallback)`, `Vector4 GetVector(string name, Vector4 fallback)`, `bool HasTexture(string name)`.
  - `sealed class VfxMigrationResult` — `string TargetShaderName { get; }`, `IReadOnlyList<string> Keywords { get; }`, `IReadOnlyList<string> Warnings { get; }`.
  - `static class VfxShaderMigration` — `const string BlendShaderName = "HeroTower/VFX/Particle Blend"`, `const string SwordSlashShaderName = "HeroTower/VFX/Sword Slash"`, `const string SourceBlendCGGuid = "00191177e5fd5c4468ad546ce87ef329"`, `const string SourceSwordSlashGuid = "1c658274f9a314546be62e32eea23521"`, `static VfxMigrationResult Plan(VfxSourceShader source, VfxMaterialSnapshot snapshot)`.

Quy tắc (spec §4.3–4.4):
- BlendCG: `_NOISE_ON` ⇔ `HasTexture("_Noise")`; `_FLOW_ON` ⇔ `_DistortionSpeedXYPowerZ.z != 0`; `_CENTERGLOW_ON` ⇔ `_Usecenterglow >= 0.5`. Warning `"_Use_fresnel"` nếu `_Use_fresnel >= 0.5`; `"_Useonlycolor"` nếu `_Useonlycolor >= 0.5`.
- SwordSlash: `_FLOW_ON` ⇔ `_Flowpower != 0`.
- Field thiếu → default graph (float 0, vector 0).

- [ ] **Step 1: Viết test fail:**

```csharp
static VfxMaterialSnapshot Snap(Dictionary<string,float> f = null, Dictionary<string,Vector4> v = null, params string[] tex)
    => new VfxMaterialSnapshot(f ?? new(), v ?? new(), tex);

[Test] public void BlendCG_MainTexOnly_NoKeywords()
{
    var r = VfxShaderMigration.Plan(VfxSourceShader.BlendCG, Snap(tex: "_MainTex"));
    Assert.AreEqual("HeroTower/VFX/Particle Blend", r.TargetShaderName);
    CollectionAssert.IsEmpty(r.Keywords);
    CollectionAssert.IsEmpty(r.Warnings);
}

[Test] public void BlendCG_AllFeatures_AllKeywords()
{
    var r = VfxShaderMigration.Plan(VfxSourceShader.BlendCG, Snap(
        new() { ["_Usecenterglow"] = 1 },
        new() { ["_DistortionSpeedXYPowerZ"] = new Vector4(0.1f, 0, 0.3f, 0) },
        "_MainTex", "_Noise"));
    CollectionAssert.AreEquivalent(new[] { "_NOISE_ON", "_FLOW_ON", "_CENTERGLOW_ON" }, r.Keywords);
}

[Test] public void BlendCG_FlowTextureWithoutPower_FlowOff()
{
    var r = VfxShaderMigration.Plan(VfxSourceShader.BlendCG, Snap(
        v: new() { ["_DistortionSpeedXYPowerZ"] = new Vector4(1, 1, 0, 0) }, tex: new[] { "_MainTex", "_Flow" }));
    CollectionAssert.DoesNotContain(r.Keywords, "_FLOW_ON");
}

[Test] public void BlendCG_FlowPowerWithoutTexture_FlowOn()
{
    var r = VfxShaderMigration.Plan(VfxSourceShader.BlendCG, Snap(
        v: new() { ["_DistortionSpeedXYPowerZ"] = new Vector4(0, 0, 0.5f, 0) }, tex: "_MainTex"));
    CollectionAssert.Contains(r.Keywords, "_FLOW_ON");
}

[Test] public void BlendCG_FresnelAndOnlyColor_Warn()
{
    var r = VfxShaderMigration.Plan(VfxSourceShader.BlendCG, Snap(
        new() { ["_Use_fresnel"] = 1, ["_Useonlycolor"] = 1 }, tex: "_MainTex"));
    CollectionAssert.AreEquivalent(new[] { "_Use_fresnel", "_Useonlycolor" }, r.Warnings);
}

[Test] public void SwordSlash_FlowPowerZero_NoKeywords()
{
    var r = VfxShaderMigration.Plan(VfxSourceShader.SwordSlash, Snap(new() { ["_Flowpower"] = 0, ["_Desaturation"] = 0.8f }));
    Assert.AreEqual("HeroTower/VFX/Sword Slash", r.TargetShaderName);
    CollectionAssert.IsEmpty(r.Keywords);
}

[Test] public void SwordSlash_FlowPower_FlowOn()
    => CollectionAssert.Contains(VfxShaderMigration.Plan(VfxSourceShader.SwordSlash, Snap(new() { ["_Flowpower"] = 0.2f })).Keywords, "_FLOW_ON");
```

- [ ] **Step 2: Chạy test, xác nhận FAIL** (type chưa có → compile error trong test assembly).

- [ ] **Step 3: Implement** các type ở Interfaces trong `VfxShaderMigration.cs`.

- [ ] **Step 4: Chạy EditMode, xác nhận PASS.**

- [ ] **Step 5: Báo file.**

---

### Task 4: Parity renderer

**Files:**
- Create: `Assets/_Game/Scripts/ToolEditor/Editor/Vfx/VfxParityRenderer.cs`
- Test: `Assets/_Game/Scripts/ToolEditor/Editor/Tests/Vfx/VfxParityTests.cs`

**Interfaces:**
- Consumes: `VfxShaderMigration.Plan`, `VfxMaterialSnapshot` (Task 3).
- Produces: `static class VfxParityRenderer` — `static Mesh CreateTestQuad()` (4 đỉnh, vertex color `(1, 0.8, 0.6, 0.9)`, UV0 dùng `SetUVs(0, List<Vector4>)` với xy = góc quad, z = 0.7, w = 0.35; UV1 `List<Vector4>` = `(2.5, 0, 0.15, 0.4)`), `static Texture2D Render(Material material, Mesh quad, int size = 256)` (camera ortho tạm, background đen, RT `ARGB32` sRGB, `RenderPipeline.SubmitRenderRequest(camera, new RenderPipeline.StandardRequest { destination = rt })`; vẽ quad qua GameObject tạm hoặc `RenderPipeline` request — layer riêng, dọn sạch object tạm), `static float MaxChannelDiff(Texture2D a, Texture2D b)` (0..1), `static Material CreateMigratedCopy(Material source)` (copy material, đổi shader theo `Plan`, bật keyword — không ghi asset).

Hai lần render trong cùng một lời gọi test để `_Time` như nhau.

- [ ] **Step 1: Viết test fail** — mỗi case tạo material bằng shader Hovl gốc (`AssetDatabase.LoadAssetAtPath<Shader>` từ GUID trong Task 3), gán texture có thật trong project (load bằng GUID của `_MainTex` của `Arrow10bcg.mat`: `3ba3f82e989c1984cbcf1d77f8e3ed0b`; noise/mask/flow: chọn texture từ `Hovl Studio/HSFiles/Textures` — builder lấy GUID cụ thể khi viết test), render cũ vs `CreateMigratedCopy`, assert `MaxChannelDiff <= 2f/255f`:

| Test | Thiết lập |
|---|---|
| `Parity_BlendCG_MainTexOnly_Alpha` | MainTex, `_Emission 2`, `_Opacity 1`, blend 5/10 |
| `Parity_BlendCG_Additive` | như trên, `_SrcBlend 5`, `_DstBlend 1`, `_Blend 2` |
| `Parity_BlendCG_NoiseNull_Speed` | MainTex, Noise null, `_SpeedMainTexUVNoiseZW (0.3,0.1,0.2,0.4)` |
| `Parity_BlendCG_Noise_Flow_Mask_CenterGlow` | đủ 4 texture, `_DistortionSpeedXYPowerZ (0.2,0.1,0.4,0)`, `_Usecenterglow 1` |
| `Parity_BlendCG_TilingWithSpeed` | `_MainTex` tiling (2,2), speed (0.5,0,0,0) |
| `Parity_SwordSlash2` | copy giá trị từ `Hovl Studio/HSFiles/Materials/SwordSlash2.mat` (`new Material(asset)`) |
| `Parity_SwordSlash_SmoothDissolve_Flow` | như trên + `_Usesmoothdissolve 1`, `_Flowpower 0.2`, `_SpeedFlow (0.3,0.2,0,0)` |

Thêm `MaxChannelDiff_DetectsDifference`: hai texture 2×2 khác một pixel 0.5 → trả 0.5.

- [ ] **Step 2: Chạy test, xác nhận FAIL** (type chưa có).

- [ ] **Step 3: Implement `VfxParityRenderer`.** Nếu một case parity fail: sửa shader (Task 1/2), không nới ngưỡng. Nếu chênh lệch chỉ do half-precision, ghi số đo thực tế vào báo cáo cho user trước khi đổi ngưỡng.

- [ ] **Step 4: Chạy EditMode, xác nhận PASS.**

- [ ] **Step 5: Báo file.**

---

### Task 5: Migration window

**Files:**
- Create: `Assets/_Game/Scripts/ToolEditor/Editor/Vfx/VfxShaderMigrationWindow.cs`

**Interfaces:**
- Consumes: Task 3 (`Plan`, GUID const), Task 4 (`CreateMigratedCopy`, `Render`, `MaxChannelDiff`, `CreateTestQuad`).
- Produces: menu `HeroTower/VFX/Mobile Shader Migration`.

- [ ] **Step 1: Implement window**, 4 nút:
  - **Scan**: gom root = mọi entry Addressables (`AddressableAssetSettingsDefaultObject.Settings.groups[*].entries[*].AssetPath`) + scene trong `EditorBuildSettings.scenes` (enabled) + prefab/scene dưới `Assets/_Game`; `AssetDatabase.GetDependencies(roots, true)`; lọc `.mat` có shader GUID = một trong hai GUID nguồn. Snapshot từ `Material.GetTexturePropertyNames/HasProperty/GetFloat/GetVector`.
  - **Report**: bảng tên material · shader đích · keyword · warning; tổng số. Không ghi gì.
  - **Parity check**: với từng material, render bản gốc vs `CreateMigratedCopy`, hiện diff lớn nhất, đánh dấu đỏ nếu > 2/255.
  - **Apply**: `Undo.RecordObjects`, đổi `material.shader`, `material.shaderKeywords = result.Keywords.ToArray()` (xoá keyword cũ của Shader Graph như `_SURFACE_TYPE_TRANSPARENT`), `EditorUtility.SetDirty`, `AssetDatabase.SaveAssets`. Confirm dialog nêu số material.

- [ ] **Step 2: Recompile, mở window, bấm Scan + Report** (qua `unity command eval_file` gọi các hàm tĩnh nội bộ, hoặc user bấm). Expected: **54** material Blend_CG + **1** SwordSlash (`SwordSlash2`), warning rỗng.

- [ ] **Step 3: Chạy toàn bộ EditMode.** Expected: tất cả pass (trước đó 518 + test mới).

- [ ] **Step 4: Báo file.**

---

### Task 6: Chuyển material trong project + kiểm tra

**Files:**
- Modify: 55 `.mat` (Hovl Studio) — chỉ `m_Shader` + keyword.

- [ ] **Step 1: Đối chiếu git** — `git status --porcelain -- "Assets/Hovl Studio"` giao với danh sách Scan; gửi user danh sách material đang có thay đổi chưa commit. **Chờ user đồng ý** trước khi Apply.

- [ ] **Step 2: Parity check toàn bộ 55 material** trong window. Expected: mọi dòng ≤ 2/255. Có dòng vượt → dừng, báo user.

- [ ] **Step 3: Apply.** Sau đó `git diff --stat -- "Assets/Hovl Studio"` chỉ chứa 55 file `.mat`.

- [ ] **Step 4: So số lệnh** — "Compile and show code" (GLES3) cho shader cũ và mới ở 3 cấu hình: Blend_CG MainTex-only, Blend_CG Noise+Flow+CenterGlow, SwordSlash2. Ghi bảng ALU/texture sample vào báo cáo.

- [ ] **Step 5: Chạy toàn bộ EditMode.** Expected: pass hết.

- [ ] **Step 6: Báo user** danh sách file mới/sửa + checklist Play: đòn chém (SwordSlash2), mũi tên thường/lửa/băng/ánh sáng, flash trúng đích, trail; 1–2 level; Frame Debugger thấy shader `HeroTower/VFX/*`; so ảnh chụp trước/sau trên máy thật.
