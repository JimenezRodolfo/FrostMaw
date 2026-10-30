using System;
using System.IO;
using System.Text;
using UnityEngine;
namespace Abyss.Systems
{
    /// <summary>Bounded versioned JSON I/O with atomic replacement and a last-good backup.</summary>
    public static class ExpeditionSaveSerializer
    {
        /// <summary>Latest supported schema version.</summary>
        public const int CurrentVersion = 1;
        private static readonly UTF8Encoding Encoding = new UTF8Encoding(false, true);
        /// <summary>Migrates the compatible version-zero payload; future versions are never silently downgraded.</summary>
        public static bool TryMigrate(ExpeditionSaveData data)
        {
            if (data == null || data.saveVersion < 0 || data.saveVersion > CurrentVersion) return false;
            if (data.combatDataVersion < 0 || data.combatDataVersion > 1) return false;
            if (data.combatDataVersion == 0) { data.selectedWeapon = -1; data.combatDataVersion = 1; }
            if (data.saveVersion == 0) data.saveVersion = CurrentVersion;
            if (data.scrapCredits == null) data.scrapCredits = Array.Empty<SkillMaterialCredit>();
            if (data.unlockedSkillIds == null) data.unlockedSkillIds = Array.Empty<string>();
            if (data.soldRelicIds == null) data.soldRelicIds = Array.Empty<string>();
            if (data.extractedRelicIds == null) data.extractedRelicIds = Array.Empty<string>();
            return true;
        }
        /// <summary>Parses a bounded payload; semantic catalog validation belongs to the expedition transaction.</summary>
        public static bool TryParse(string json, int maximumBytes, out ExpeditionSaveData data)
        {
            data = null;
            try
            {
                if (string.IsNullOrWhiteSpace(json) || Encoding.GetByteCount(json) > maximumBytes) return false;
                data = JsonUtility.FromJson<ExpeditionSaveData>(json);
                return TryMigrate(data);
            }
            catch (ArgumentException) { data = null; return false; }
        }
        /// <summary>Reads a single explicit path without overwriting corrupt or future-version files.</summary>
        public static bool TryRead(string path, int maximumBytes, out ExpeditionSaveData data)
        {
            data = null;
            try
            {
                FileInfo info = new FileInfo(path);
                if (!info.Exists || info.Length > maximumBytes) return false;
                return TryParse(File.ReadAllText(path, Encoding), maximumBytes, out data);
            }
            catch (IOException) { return false; }
            catch (UnauthorizedAccessException) { return false; }
            catch (ArgumentException) { return false; }
        }
        /// <summary>Flushes a temporary file before replacing the destination while retaining its previous version.</summary>
        public static bool TryWrite(string path, ExpeditionSaveData data, int maximumBytes)
        {
            string temporary = path + ".tmp";
            try
            {
                if (data == null || data.saveVersion != CurrentVersion) return false;
                string json = JsonUtility.ToJson(data, true);
                byte[] bytes = Encoding.GetBytes(json); if (bytes.Length > maximumBytes) return false;
                string directory = Path.GetDirectoryName(Path.GetFullPath(path)); Directory.CreateDirectory(directory);
                using (FileStream stream = new FileStream(temporary, FileMode.Create, FileAccess.Write, FileShare.None))
                { stream.Write(bytes, 0, bytes.Length); stream.Flush(true); }
                if (File.Exists(path)) File.Replace(temporary, path, path + ".bak", true);
                else File.Move(temporary, path);
                return true;
            }
            catch (IOException) { return false; }
            catch (UnauthorizedAccessException) { return false; }
            catch (ArgumentException) { return false; }
            finally
            {
                try { if (File.Exists(temporary)) File.Delete(temporary); }
                catch (IOException) { }
                catch (UnauthorizedAccessException) { }
            }
        }
    }
}

