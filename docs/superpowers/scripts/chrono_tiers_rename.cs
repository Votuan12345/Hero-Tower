const string IP = "Assets/_Game/Prefabs/Character/Heroes/ChronoKnight/Weapon/";
var log = "";
foreach (var p in new[] { new[] { "Sword_ChronoKnight_Chrono_knight_vk2", "Sword2_ChronoKnight" }, new[] { "Sword_ChronoKnight_Chrono_knight_vk3", "Sword3_ChronoKnight" },
                          new[] { "Bow_ChronoKnight_ic_bow", "Crossbow_ChronoKnight" }, new[] { "Armor_ChronoKnight_Chrono_knight_wing2", "Armor2_ChronoKnight" },
                          new[] { "Armor_ChronoKnight_Chrono_knight_wing3", "Armor3_ChronoKnight" } })
{
    var err = UnityEditor.AssetDatabase.RenameAsset(IP + p[0] + ".prefab", p[1]);
    log += p[1] + (string.IsNullOrEmpty(err) ? " ok; " : " ERR " + err + "; ");
}
UnityEditor.AssetDatabase.SaveAssets();
System.IO.File.WriteAllText(@"C:\Users\VoTuan\AppData\Local\Temp\claude\s\405071078441\scratchpad\chrono_tiers_rename.txt", log);
return log;
