using System;
using System.IO;
using Dravio.Persistence.Storage;

namespace Dravio.Platform
{
    /// <summary>
    /// The desktop save folder follows Player Settings (…/&lt;company&gt;/&lt;product&gt;/saves). When the company name changes
    /// (DefaultCompany → Dravio Studio), the first launch copies the saves from the old folder so nobody loses progress.
    /// Copy only, never move: the old folder stays as it was. Does nothing when the new folder already has saves.
    /// </summary>
    public static class SaveFolderMigration
    {
        public const string LegacyCompany = "DefaultCompany";

        /// <summary>The same saves folder under the old company name, or null when the path has no company level.</summary>
        public static string LegacyFolder(string persistentDataPath, string saveFolderName)
        {
            if (string.IsNullOrEmpty(persistentDataPath)) return null;
            string trimmed = persistentDataPath.TrimEnd('/', '\\');
            string product = Path.GetFileName(trimmed);
            string companyDir = Path.GetDirectoryName(trimmed);
            string root = companyDir != null ? Path.GetDirectoryName(companyDir) : null;
            if (string.IsNullOrEmpty(product) || root == null || Path.GetFileName(companyDir) == LegacyCompany) return null;
            return Path.Combine(root, LegacyCompany, product, saveFolderName);
        }

        static bool HasFiles(string dir)
        {
            if (!Directory.Exists(dir)) return false;
            foreach (string f in Directory.GetFiles(dir))
                if (!string.Equals(Path.GetFileName(f), FileWriterLock.LockFileName, StringComparison.OrdinalIgnoreCase)) return true;
            return false;
        }

        /// <summary>Copies the legacy saves into <paramref name="saveDir"/> when it has none. Returns the number of files copied.</summary>
        public static int AdoptLegacy(string saveDir, string legacyDir)
        {
            if (string.IsNullOrEmpty(saveDir) || string.IsNullOrEmpty(legacyDir) || HasFiles(saveDir) || !HasFiles(legacyDir)) return 0;
            Directory.CreateDirectory(saveDir);
            int n = 0;
            foreach (string f in Directory.GetFiles(legacyDir))
            {
                string name = Path.GetFileName(f);
                if (string.Equals(name, FileWriterLock.LockFileName, StringComparison.OrdinalIgnoreCase)) continue;
                File.Copy(f, Path.Combine(saveDir, name), overwrite: false);
                n++;
            }
            return n;
        }
    }
}
