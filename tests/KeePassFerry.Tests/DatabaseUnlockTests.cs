using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using KeePass.App.Configuration;
using KeePassLib.Keys;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace KeePassFerry.Tests
{
    /// <summary>Liste der gemeinsam entsperrten Datenbanken und Ablage der Schlüssel (ohne Windows-Hello-Abfrage)</summary>
    [TestClass]
    [DoNotParallelize]
    public class DatabaseUnlockTests
    {
        private static byte[] Key(byte value)
        {
            return Enumerable.Repeat(value, 32).ToArray();
        }

        [TestMethod]
        public void List_KeepsOrderAndSettings()
        {
            var changed = new DateTime(2027, 1, 1, 12, 30, 15, DateTimeKind.Utc);
            List<UnlockDatabase> read = UnlockList.Parse(UnlockList.Format(new[]
            {
                new UnlockDatabase(@"C:\b\Zwei.kdbx") { AutoUnlock = true },
                new UnlockDatabase(@"C:\a\Öffentlich.kdbx") { Hello = true, KeyChanged = changed }
            }));
            Assert.AreEqual(2, read.Count);
            Assert.AreEqual(@"C:\b\Zwei.kdbx", read[0].Path);
            Assert.IsTrue(read[0].AutoUnlock);
            Assert.IsFalse(read[0].Hello);
            Assert.AreEqual(DateTime.MinValue, read[0].KeyChanged);
            Assert.AreEqual("Öffentlich.kdbx", read[1].Name);
            Assert.IsFalse(read[1].AutoUnlock);
            Assert.IsTrue(read[1].Hello);
            Assert.AreEqual(changed, read[1].KeyChanged.ToUniversalTime());
        }

        [TestMethod]
        public void List_IgnoresDamagedAndDuplicateEntries()
        {
            Assert.AreEqual(0, UnlockList.Parse("").Count);
            Assert.AreEqual(0, UnlockList.Parse("no json").Count);
            Assert.AreEqual(1, UnlockList.Parse("[{\"path\":\"C:\\\\a.kdbx\"},{\"path\":\"c:\\\\A.KDBX\"},{}]").Count);
        }

        [TestMethod]
        public void List_EmptyLeavesNothingInTheConfiguration()
        {
            var config = new AceCustomConfig();
            UnlockList.Load(config);
            UnlockList.Save(new[] { new UnlockDatabase(@"C:\a.kdbx") });
            Assert.IsNotNull(config.GetString(UnlockList.ConfigKey));
            UnlockList.Save(new UnlockDatabase[0]);
            Assert.IsNull(config.GetString(UnlockList.ConfigKey));
        }

        [TestMethod]
        public void SamePath_SameId_RegardlessOfCase()
        {
            Assert.AreEqual(new UnlockDatabase(@"C:\Daten\a.kdbx").Id, new UnlockDatabase(@"c:\daten\x\..\A.kdbx").Id);
            Assert.AreNotEqual(new UnlockDatabase(@"C:\Daten\a.kdbx").Id, new UnlockDatabase(@"C:\Daten\b.kdbx").Id);
        }

        [TestMethod]
        public void KeeLiveSyncDatabases_AreRecognised()
        {
            string data = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
            Assert.IsTrue(UnlockList.BelongsToKeeLiveSync(Path.Combine(data, "KeeLiveSync", "cache", "1", "a.kdbx")));
            Assert.IsFalse(UnlockList.BelongsToKeeLiveSync(Path.Combine(data, "KeeLiveSync2", "a.kdbx")));
            Assert.IsFalse(UnlockList.BelongsToKeeLiveSync(@"C:\a.kdbx"));
        }

        [TestMethod]
        public void Status_ReportsOwnUnlocking_AndSignalsOnce()
        {
            UnlockList.Load(new AceCustomConfig());
            int signals = 0;
            var status = new KeeLiveSyncStatus(() => signals++);
            Assert.AreEqual("unknown", status.Current);
            UnlockList.Save(new[] { new UnlockDatabase(@"C:\a.kdbx") });
            Assert.AreEqual("done", status.Current);
            status.SetOwn(true);
            status.SetOwn(true);
            Assert.AreEqual("opening", status.Current);
            Assert.AreEqual(0, signals);
            status.SetOwn(false);
            status.SetOwn(false);
            Assert.AreEqual("done", status.Current);
            Assert.AreEqual(1, signals);
            UnlockList.Save(new UnlockDatabase[0]);
        }

        [TestMethod]
        public void SealedKey_OpensOnlyUnchangedForTheSameDatabase()
        {
            byte[] plain = Encoding.UTF8.GetBytes("master key");
            byte[] data = HelloVault.Seal(Key(1), "db1", plain);
            CollectionAssert.AreEqual(plain, HelloVault.Open(Key(1), "db1", data));
            CollectionAssert.AreNotEqual(data, HelloVault.Seal(Key(1), "db1", plain));
            Assert.ThrowsException<CryptographicException>(() => HelloVault.Open(Key(1), "db2", data));
            Assert.ThrowsException<CryptographicException>(() => HelloVault.Open(Key(2), "db1", data));
            for (int i = 0; i < data.Length; i++)
            {
                var damaged = (byte[])data.Clone();
                damaged[i] ^= 1;
                Assert.ThrowsException<CryptographicException>(() => HelloVault.Open(Key(1), "db1", damaged));
            }
            Assert.ThrowsException<CryptographicException>(() => HelloVault.Open(Key(1), "db1", new byte[] { 1, 2 }));
        }

        [TestMethod]
        public void StoredKey_GivesTheSameMasterKey_WithoutThePassword()
        {
            string file = Path.GetTempFileName();
            try
            {
                File.WriteAllBytes(file, Key(7));
                var key = new CompositeKey();
                key.AddUserKey(new KcpPassword("Geheim-äöü"));
                key.AddUserKey(new KcpKeyFile(file));
                key.AddUserKey(new KcpCustomKey("Provider", Key(9), false));
                byte[] data = HelloVault.Serialize(key);
                Assert.IsFalse(Encoding.UTF8.GetString(data).Contains("Geheim"));
                CompositeKey read = HelloVault.Deserialize(data);
                Assert.IsTrue(read.UserKeys.First() is KcpPassword);
                Assert.IsTrue(read.EqualsValue(key));
                File.Delete(file);
                Assert.ThrowsException<FileNotFoundException>(() => HelloVault.Deserialize(data), "The key file stays necessary");
            }
            finally
            {
                File.Delete(file);
            }
        }

        [TestMethod]
        public void CredentialStore_WritesReadsAndDeletes()
        {
            string prefix = "KeePassFerry/Test/" + Guid.NewGuid().ToString("N") + "/";
            try
            {
                Assert.IsNull(CredentialStore.Read(prefix + "a"));
                CredentialStore.Write(prefix + "a", Key(3));
                CredentialStore.Write(prefix + "b", Key(4));
                Assert.IsTrue(CredentialStore.Exists(prefix + "a"));
                CollectionAssert.AreEqual(Key(3), CredentialStore.Read(prefix + "a"));
                CredentialStore.Delete(prefix + "a");
                Assert.IsFalse(CredentialStore.Exists(prefix + "a"));
                Assert.IsTrue(CredentialStore.Exists(prefix + "b"));
            }
            finally
            {
                CredentialStore.DeleteAll(prefix);
            }
            Assert.IsFalse(CredentialStore.Exists(prefix + "b"));
        }
    }
}
