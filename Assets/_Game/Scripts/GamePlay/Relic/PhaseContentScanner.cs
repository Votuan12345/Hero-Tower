using HeroTower.Entities;
using HeroTower.Level;

namespace HeroTower.Relic
{
    // Map của phase kế chưa load → đọc thẳng spawnConfigs của config (spec Relic §7.2).
    public static class PhaseContentScanner
    {
        public static RelicMechanic Scan(LevelConfigSO config)
        {
            var result = RelicMechanic.None;
            if (config?.spawnConfigs == null)
                return result;

            foreach (var spawn in config.spawnConfigs)
            {
                if (spawn?.entities == null) continue;

                foreach (var entry in spawn.entities)
                {
                    if (entry?.data == null) continue;

                    var itemType = entry.GetEffectiveItemType()
                                   ?? (entry.data is ItemDataSO item ? item.itemType : default);
                    result |= RelicMechanicClassifier.Classify(entry.data, itemType, entry.requireRewardedAd);
                }
            }

            return result;
        }
    }
}
