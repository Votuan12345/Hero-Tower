// eff_sword_attacks_1: bật Alpha From Brightness + blend premultiplied (One, OneMinusSrcAlpha) để giữ màu xanh texture thay vì cộng (Additive). Idempotent.
UnityEditor.AssetDatabase.ImportAsset("Assets/_Game/Shaders/VFX/VfxParticleBlend.shader", UnityEditor.ImportAssetOptions.ForceUpdate);
var path = "Assets/_Game/Model_Spine/Character/Chrono Knight/Particle System/Sword/AttackFlipbooks/eff_sword_attacks_1.mat";
var mat = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>(path);
if (mat == null) return "missing material";
if (!mat.HasProperty("_UseLumaAlpha")) return "shader chưa có _UseLumaAlpha (chưa import?)";
var before = "src=" + mat.GetFloat("_SrcBlend") + " dst=" + mat.GetFloat("_DstBlend");
mat.SetFloat("_UseLumaAlpha", 1f);
mat.EnableKeyword("_LUMAALPHA_ON");
mat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.One);
mat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
UnityEditor.EditorUtility.SetDirty(mat);
UnityEditor.AssetDatabase.SaveAssetIfDirty(mat);
return "before " + before + " -> src=" + mat.GetFloat("_SrcBlend") + " dst=" + mat.GetFloat("_DstBlend") + " keywords=" + string.Join(",", mat.shaderKeywords);
