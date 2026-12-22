using System;
using System.IO;
using System.Runtime.CompilerServices;
using EchoesOfTheFog.Combat;
using EchoesOfTheFog.Player;
using UnityEngine;

[assembly: InternalsVisibleTo("EchoesOfTheFog.PlayModeTests")]

namespace EchoesOfTheFog.Core
{
    public static class CampaignProgress
    {
        private const string Key = "Echoes.Campaign.Completed";
        private const string VillageEntryKey = "Echoes.Campaign.VillageEntry";
        private const int SaveVersion = 1;
        private static CampaignSave pendingSave;
        private static string pendingPath;
#if UNITY_EDITOR
        internal static string TestSavePath { get; set; }
#endif
        private static string SavePath =>
#if UNITY_EDITOR
            TestSavePath ??
#endif
            Path.Combine(Application.persistentDataPath, "campaign.json");

        public static int CompletedLevels => ReadSave().completedLevels;
        public static string ResumeScene => GameScenes.Village;

        [Serializable]
        private sealed class CampaignSave
        {
            public int version;
            public int completedLevels;
            public VillageEntry villageEntry;
        }

        [Serializable]
        private sealed class VillageEntry
        {
            public float health, healingRemaining;
            public int loaded, reserve, medkits;
            public bool hasWeapon, weaponDrawn, hasSporeSample;
        }

        public static bool Reset()
        {
            try
            {
                File.Delete(SavePath + ".tmp");
                DeleteLegacySave();
                File.Delete(SavePath);
                pendingSave = null;
                pendingPath = null;
                return true;
            }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException)
            {
                Debug.LogWarning("Could not reset campaign save: " + error.Message);
                return false;
            }
        }

        private static void DeleteLegacySave()
        {
            PlayerPrefs.DeleteKey(Key);
            PlayerPrefs.DeleteKey(VillageEntryKey);
            PlayerPrefs.Save();
        }

        public static bool CompleteForest(PlayerEquipment equipment, bool hasSporeSample)
        {
            var rifle = equipment.GetComponent<HitscanRifle>();
            var supplies = equipment.GetComponent<PlayerSupplies>();
            var entry = new VillageEntry
            {
                health = equipment.GetComponent<Health>().CurrentHealth,
                healingRemaining = supplies.HealingRemaining,
                hasWeapon = equipment.HasWeapon,
                weaponDrawn = equipment.WeaponDrawn,
                loaded = rifle.Loaded,
                reserve = rifle.Reserve,
                medkits = supplies.Medkits,
                hasSporeSample = hasSporeSample
            };
            return TryWriteSave(new CampaignSave { version = SaveVersion, completedLevels = 1, villageEntry = entry });
        }

        public static bool RestoreVillageEntry(PlayerEquipment equipment)
        {
            var save = ReadSave();
            var entry = save.villageEntry;
            if (save.completedLevels == 0 || entry == null || entry.health <= 0 ||
                float.IsNaN(entry.health) || float.IsInfinity(entry.health)) return false;
            var health = equipment.GetComponent<Health>();
            float damage = health.CurrentHealth - Mathf.Clamp(entry.health, 1, health.MaxHealth);
            if (damage > 0) health.TakeDamage(damage);
            equipment.RestoreCheckpoint(entry.hasWeapon, entry.weaponDrawn);
            equipment.GetComponent<HitscanRifle>().RestoreCheckpointAmmo(entry.loaded, entry.reserve);
            float healingRemaining = float.IsNaN(entry.healingRemaining) || float.IsInfinity(entry.healingRemaining)
                ? 0 : entry.healingRemaining;
            equipment.GetComponent<PlayerSupplies>().RestoreCheckpoint(entry.medkits, healingRemaining);
            return entry.hasSporeSample;
        }

        public static bool Complete(int level)
        {
            var save = ReadSave();
            if (level < 1 || level > 2) return false;
            if (level <= save.completedLevels)
                return pendingPath != SavePath || TryWriteSave(save);
            save.completedLevels = level;
            return TryWriteSave(save);
        }

        private static CampaignSave ReadSave()
        {
            if (pendingSave != null && pendingPath == SavePath) return pendingSave;
            try
            {
                if (File.Exists(SavePath))
                {
                    CampaignSave saved = null;
                    try { saved = JsonUtility.FromJson<CampaignSave>(File.ReadAllText(SavePath)); }
                    catch (ArgumentException) { }
                    if (saved != null && saved.version == SaveVersion && saved.completedLevels is >= 0 and <= 2)
                        return saved;
                    Debug.LogWarning("The campaign save version or progress is invalid.");
                    if (saved != null && saved.version > SaveVersion)
                        return new CampaignSave { version = SaveVersion };
                }

                var legacy = new CampaignSave
                {
                    version = SaveVersion,
                    completedLevels = Mathf.Clamp(PlayerPrefs.GetInt(Key, 0), 0, 2)
                };
                if (legacy.completedLevels == 0) return legacy;
                try
                {
                    legacy.villageEntry = JsonUtility.FromJson<VillageEntry>(PlayerPrefs.GetString(VillageEntryKey, ""));
                }
                catch (ArgumentException)
                {
                    // A malformed inventory in an older save still allows replaying the unlocked level.
                }
                TryWriteSave(legacy);
                return legacy;
            }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException or ArgumentException)
            {
                Debug.LogWarning("Could not read campaign save: " + error.Message);
                return new CampaignSave { version = SaveVersion };
            }
        }

        private static bool TryWriteSave(CampaignSave save)
        {
            string path = SavePath;
            string temporary = path + ".tmp";
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                File.WriteAllText(temporary, JsonUtility.ToJson(save, true));
                if (File.Exists(path)) File.Replace(temporary, path, null);
                else File.Move(temporary, path);
                DeleteLegacySave();
                pendingSave = null;
                pendingPath = null;
                return true;
            }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException)
            {
                pendingSave = save;
                pendingPath = path;
                Debug.LogWarning("Could not write campaign save: " + error.Message);
                return false;
            }
        }
    }
}
