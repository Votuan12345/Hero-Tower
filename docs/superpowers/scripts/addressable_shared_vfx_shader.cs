// Đưa VfxParticleBlend.shader + circle_AB.mat (đang bị copy vào nhiều bundle) vào group Shared_Assets. Idempotent.
var settings = UnityEditor.AddressableAssets.AddressableAssetSettingsDefaultObject.Settings;
var group = settings.FindGroup("Shared_Assets");
if (group == null) return "no Shared_Assets group";
var log = new System.Text.StringBuilder();
foreach (var (path, address) in new[]
{
    ("Assets/_Game/Shaders/VFX/VfxParticleBlend.shader", "HeroTower/VFX/Particle Blend"),
    ("Assets/Epic Toon FX/Materials/Basics/circle_AB.mat", "circle_AB"),
})
{
    var guid = UnityEditor.AssetDatabase.AssetPathToGUID(path);
    if (string.IsNullOrEmpty(guid)) { log.Append("missing " + path + "; "); continue; }
    var existing = settings.FindAssetEntry(guid);
    if (existing != null && existing.parentGroup == group) { log.Append(address + " already shared; "); continue; }
    var entry = settings.CreateOrMoveEntry(guid, group, false, false);
    entry.address = address;
    log.Append(address + (existing != null ? " moved from " + existing.parentGroup.Name : " added") + "; ");
}
settings.SetDirty(UnityEditor.AddressableAssets.Settings.AddressableAssetSettings.ModificationEvent.EntryMoved, null, true, true);
UnityEditor.AssetDatabase.SaveAssets();
return log.ToString();
