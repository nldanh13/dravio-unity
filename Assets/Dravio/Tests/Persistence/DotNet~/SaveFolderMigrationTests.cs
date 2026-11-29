using System.IO;
using Dravio.Persistence.Storage;
using Dravio.Platform;
using NUnit.Framework;

namespace Dravio.Persistence.Tests
{
    /// <summary>Renaming the company (DefaultCompany → Dravio Studio) must not lose desktop saves.</summary>
    public sealed class SaveFolderMigrationTests
    {
        [Test]
        public void Saves_are_copied_once_from_the_DefaultCompany_folder()
        {
            string root = Path.Combine(Path.GetTempPath(), "dravio-mig-" + System.Guid.NewGuid().ToString("N"));
            try
            {
                string pdp = Path.Combine(root, "Dravio Studio", "Dravio");
                string legacy = SaveFolderMigration.LegacyFolder(pdp, "saves");
                Assert.That(legacy, Is.EqualTo(Path.Combine(root, "DefaultCompany", "Dravio", "saves")));
                Assert.That(SaveFolderMigration.LegacyFolder(Path.Combine(root, "DefaultCompany", "Dravio"), "saves"), Is.Null, "no copy onto itself");

                Directory.CreateDirectory(legacy);
                File.WriteAllText(Path.Combine(legacy, "save-1.json"), "old progress");
                File.WriteAllText(Path.Combine(legacy, FileWriterLock.LockFileName), "lock");
                string saves = Path.Combine(pdp, "saves");

                Assert.That(SaveFolderMigration.AdoptLegacy(saves, legacy), Is.EqualTo(1));
                Assert.That(File.ReadAllText(Path.Combine(saves, "save-1.json")), Is.EqualTo("old progress"));
                Assert.That(File.Exists(Path.Combine(saves, FileWriterLock.LockFileName)), Is.False, "the lock is not copied");
                Assert.That(File.Exists(Path.Combine(legacy, "save-1.json")), Is.True, "copy, not move");

                File.WriteAllText(Path.Combine(legacy, "save-2.json"), "older");
                Assert.That(SaveFolderMigration.AdoptLegacy(saves, legacy), Is.EqualTo(0), "never over existing saves");
            }
            finally { if (Directory.Exists(root)) Directory.Delete(root, true); }
        }
    }
}
