using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Runtime.Serialization;
using System.Security.Cryptography;
using System.Security.Principal;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using KeePassLib.Keys;
using KeePassLib.Security;
using Microsoft.Win32.SafeHandles;

namespace KeePassFerry
{
    /// <summary>Windows Hello steht nicht zur Verfügung oder wurde abgebrochen</summary>
    internal sealed class HelloException : Exception
    {
        internal bool Cancelled { get; private set; }

        /// <summary>Fehlercode von Windows (HRESULT) oder 0</summary>
        internal int Code { get; private set; }

        internal HelloException(string message, bool cancelled, int code)
            : base(message)
        {
            Cancelled = cancelled;
            Code = code;
        }
    }

    /// <summary>
    /// Tresor für die Hauptschlüssel der Datenbanken mit Windows Hello. Der Windows-Hello-Schlüssel des Windows-Kontos
    /// (gerätegebunden; Entschlüsseln verlangt Gesicht, Fingerabdruck oder PIN) verschlüsselt einen zufälligen Tresorschlüssel,
    /// der Tresorschlüssel die Hauptschlüssel (AES-256-GCM). Eine Bestätigung gibt damit alle Datenbanken frei, die gemeinsam
    /// entsperrt werden. Jedes Ablegen erzeugt einen neuen Tresorschlüssel. Ablage: Windows-Anmeldeinformationsverwaltung („KeePassFerry/Hello/…“), nur auf diesem Gerät. Aus KeeLiveSync, dort nach dem
    /// Vorbild von KeePassWinHello (siehe NOTICE.md).
    /// </summary>
    internal static class HelloVault
    {
        private const string Prefix = "KeePassFerry/Hello/";
        private const string VaultTarget = Prefix + "Vault";
        private const int VaultKeySize = 32;

        /// <summary>Tresorschlüssel nach einer Bestätigung, bis das Entsperren oder Ablegen fertig ist</summary>
        private static ProtectedBinary _vaultKey;

        #region Windows Hello (CNG, Microsoft Passport Key Storage Provider)

        private const string NgcProvider = "Microsoft Passport Key Storage Provider";
        private const int PadPkcs1 = 0x2;
        private const int NteUserCancelled = unchecked((int)0x80090036);
        private const int NteNoKey = unchecked((int)0x8009000D);
        private const int NteBadData = unchecked((int)0x80090005);
        private const int NteBadKeyset = unchecked((int)0x80090016);
        private const int WinbioInvalidTicket = unchecked((int)0x80098044);
        private const int WinbioDataProtectionFailure = unchecked((int)0x80098046);
        private const int ErrorCancelled = unchecked((int)0x800704C7);

        [DllImport("cryptngc.dll", CharSet = CharSet.Unicode)]
        private static extern int NgcGetDefaultDecryptionKeyName(string sid, int reserved1, int reserved2, out string keyName);

        [DllImport("ncrypt.dll", CharSet = CharSet.Unicode)]
        private static extern int NCryptOpenStorageProvider(out SafeNCryptProviderHandle provider, string providerName, int flags);

        [DllImport("ncrypt.dll", CharSet = CharSet.Unicode)]
        private static extern int NCryptOpenKey(SafeNCryptProviderHandle provider, out SafeNCryptKeyHandle key, string keyName, int legacyKeySpec, CngKeyOpenOptions flags);

        [DllImport("ncrypt.dll", CharSet = CharSet.Unicode)]
        private static extern int NCryptSetProperty(SafeNCryptHandle handle, string property, byte[] input, int inputSize, CngPropertyOptions flags);

        [DllImport("ncrypt.dll")]
        private static extern int NCryptEncrypt(SafeNCryptKeyHandle key, byte[] input, int inputSize, IntPtr padding, byte[] output, int outputSize, out int resultSize, int flags);

        [DllImport("ncrypt.dll")]
        private static extern int NCryptDecrypt(SafeNCryptKeyHandle key, byte[] input, int inputSize, IntPtr padding, byte[] output, int outputSize, out int resultSize, int flags);

        private static string UnavailableText
        {
            get { return FerryText.T("Windows Hello is not available on this device."); }
        }

        /// <summary>
        /// Name des Windows-Hello-Schlüssels des Windows-Kontos. Ein eigener, dauerhaft angelegter Schlüssel scheitert auf
        /// manchen Geräten mit 0x80098044 (KeePassWinHello-Issues #113, #118, #120), der Kontoschlüssel nicht.
        /// </summary>
        private static string KeyName()
        {
            string name;
            Check(NgcGetDefaultDecryptionKeyName(WindowsIdentity.GetCurrent().User.ToString(), 0, 0, out name), "NgcGetDefaultDecryptionKeyName");
            if (string.IsNullOrEmpty(name)) throw new HelloException(UnavailableText, false, 0);
            return name;
        }

        private static void Check(int status, string what)
        {
            if (status >= 0) return;
            bool cancelled = status == NteUserCancelled || status == ErrorCancelled;
            throw new HelloException(what + " 0x" + status.ToString("X8"), cancelled, status);
        }

        /// <summary>Windows Hello ist eingerichtet und nutzbar (nicht in einer Remotedesktop-Sitzung)</summary>
        internal static bool Available
        {
            get
            {
                if (SystemInformation.TerminalServerSession) return false;
                try
                {
                    return KeyName().Length > 0;
                }
                catch (Exception)
                {
                    return false;
                }
            }
        }

        private static SafeNCryptKeyHandle OpenKey(bool silent)
        {
            SafeNCryptProviderHandle provider;
            Check(NCryptOpenStorageProvider(out provider, NgcProvider, 0), "NCryptOpenStorageProvider");
            using (provider)
            {
                SafeNCryptKeyHandle key;
                Check(NCryptOpenKey(provider, out key, KeyName(), 0, silent ? CngKeyOpenOptions.Silent : CngKeyOpenOptions.None), "NCryptOpenKey");
                return key;
            }
        }

        private static void SetContext(SafeNCryptKeyHandle key, IWin32Window owner, string message)
        {
            if (owner != null && owner.Handle != IntPtr.Zero)
            {
                byte[] hwnd = IntPtr.Size == 8 ? BitConverter.GetBytes(owner.Handle.ToInt64()) : BitConverter.GetBytes(owner.Handle.ToInt32());
                int status = NCryptSetProperty(key, "HWND Handle", hwnd, hwnd.Length, CngPropertyOptions.None);
                if (status != NteBadData) Check(status, "HWND Handle");
            }
            byte[] text = Encoding.Unicode.GetBytes(message + "\0");
            Check(NCryptSetProperty(key, "Use Context", text, text.Length, CngPropertyOptions.None), "Use Context");
            byte[] gesture = BitConverter.GetBytes(1);
            Check(NCryptSetProperty(key, "PinCacheIsGestureRequired", gesture, gesture.Length, CngPropertyOptions.None), "PinCacheIsGestureRequired");
        }

        /// <summary>Holt die Windows-Hello-Abfrage nach vorne, sobald sie erscheint; der UI-Thread wartet solange auf die Bestätigung</summary>
        private static int WithPromptInFront(Func<int> action)
        {
            using (var cts = new CancellationTokenSource())
            {
                CancellationToken token = cts.Token;
                Task.Run(delegate
                {
                    // bis zu 10 Sekunden: die Abfrage erscheint je nach Gerät verzögert
                    for (int i = 0; i < 100 && !token.IsCancellationRequested; i++)
                    {
                        if (FerryForeground.BringHelloPrompt()) return;
                        Thread.Sleep(100);
                    }
                }, token);
                try
                {
                    return action();
                }
                finally
                {
                    cts.Cancel();
                }
            }
        }

        #endregion

        #region Tresorschlüssel

        /// <summary>Tresorschlüssel aus dem Speicher entfernen: das nächste Entsperren braucht wieder eine Bestätigung</summary>
        internal static void Forget()
        {
            _vaultKey = null;
        }

        /// <summary>
        /// Tresorschlüssel bereitstellen: aus dem Speicher, sonst nach einer Bestätigung. Gibt es noch keinen Tresor, entsteht
        /// ein neuer ohne Abfrage (Verschlüsseln braucht nur den öffentlichen Schlüssel).
        /// </summary>
        internal static void Unlock(IWin32Window owner, string message)
        {
            if (_vaultKey != null) return;
            if (!Available) throw new HelloException(UnavailableText, false, 0);
            byte[] stored = CredentialStore.Read(VaultTarget);
            if (stored == null)
            {
                Create();
                return;
            }
            for (int attempt = 1; ; attempt++)
            {
                try
                {
                    Decrypt(stored, owner, message);
                    return;
                }
                catch (HelloException ex)
                {
                    // vorübergehender Fehler der Bestätigung: einmal erneut fragen
                    if ((ex.Code == WinbioInvalidTicket || ex.Code == WinbioDataProtectionFailure) && attempt == 1) continue;
                    // Windows Hello wurde neu eingerichtet: gespeicherte Schlüssel sind nicht mehr lesbar, neuer Tresor
                    if (ex.Code != NteBadData && ex.Code != NteBadKeyset && ex.Code != NteNoKey) throw;
                }
                Create();
                return;
            }
        }

        private static void Create()
        {
            CredentialStore.DeleteAll(Prefix);
            byte[] fresh = NewVaultKey();
            try
            {
                CredentialStore.Write(VaultTarget, Encrypt(fresh));
                _vaultKey = new ProtectedBinary(true, fresh);
            }
            finally
            {
                Array.Clear(fresh, 0, fresh.Length);
            }
        }

        private static byte[] NewVaultKey()
        {
            var fresh = new byte[VaultKeySize];
            using (var rng = RandomNumberGenerator.Create()) rng.GetBytes(fresh);
            return fresh;
        }

        /// <summary>Tresorschlüssel mit dem Windows-Hello-Schlüssel verschlüsseln (ohne Abfrage)</summary>
        private static byte[] Encrypt(byte[] vaultKey)
        {
            using (SafeNCryptKeyHandle key = OpenKey(true))
            {
                int size;
                Check(NCryptEncrypt(key, vaultKey, vaultKey.Length, IntPtr.Zero, null, 0, out size, PadPkcs1), "NCryptEncrypt");
                var encrypted = new byte[size];
                Check(NCryptEncrypt(key, vaultKey, vaultKey.Length, IntPtr.Zero, encrypted, encrypted.Length, out size, PadPkcs1), "NCryptEncrypt");
                return encrypted;
            }
        }

        private static void Decrypt(byte[] stored, IWin32Window owner, string message)
        {
            using (SafeNCryptKeyHandle key = OpenKey(false))
            {
                SetContext(key, owner, message);
                var plain = new byte[stored.Length * 2];
                var vaultKey = new byte[VaultKeySize];
                int size = 0;
                try
                {
                    Check(WithPromptInFront(delegate
                    {
                        return NCryptDecrypt(key, stored, stored.Length, IntPtr.Zero, plain, plain.Length, out size, PadPkcs1);
                    }), "NCryptDecrypt");
                    if (size != VaultKeySize) throw new HelloException("Vault key size " + size, false, NteBadData);
                    Array.Copy(plain, vaultKey, VaultKeySize);
                    _vaultKey = new ProtectedBinary(true, vaultKey);
                }
                finally
                {
                    Array.Clear(plain, 0, plain.Length);
                    Array.Clear(vaultKey, 0, vaultKey.Length);
                }
            }
        }

        #endregion

        #region Hauptschlüssel je Datenbank

        internal static bool Has(UnlockDatabase database)
        {
            return CredentialStore.Exists(Prefix + database.Id);
        }

        /// <summary>
        /// Hauptschlüssel unter einem neuen Tresorschlüssel ablegen, nie unter einem aus der Ablage gelesenen; der Tresor muss
        /// offen sein (Unlock). Die Schlüssel der übrigen Datenbanken werden übernommen, nicht lesbare gelöscht.
        /// </summary>
        internal static void Store(UnlockDatabase database, CompositeKey key)
        {
            byte[] old = ReadVaultKey();
            byte[] fresh = NewVaultKey();
            byte[] plain = Serialize(key);
            try
            {
                List<string> names = CredentialStore.Names(Prefix).Where(n => n != VaultTarget).ToList();
                Dictionary<string, byte[]> entries = names.Where(n => n != Prefix + database.Id)
                    .ToDictionary(n => n.Substring(Prefix.Length), CredentialStore.Read);
                entries = Reseal(old, fresh, entries);
                entries[database.Id] = Seal(fresh, database.Id, plain);
                byte[] vault = Encrypt(fresh);
                foreach (string name in names.Where(n => !entries.ContainsKey(n.Substring(Prefix.Length)))) CredentialStore.Delete(name);
                CredentialStore.Write(VaultTarget, vault);
                _vaultKey = new ProtectedBinary(true, fresh);
                foreach (KeyValuePair<string, byte[]> entry in entries) CredentialStore.Write(Prefix + entry.Key, entry.Value);
            }
            finally
            {
                Array.Clear(plain, 0, plain.Length);
                Array.Clear(old, 0, old.Length);
                Array.Clear(fresh, 0, fresh.Length);
            }
        }

        /// <summary>Verschlüsselte Hauptschlüssel (Kennung → Daten) auf einen neuen Tresorschlüssel umstellen; ohne die nicht lesbaren</summary>
        internal static Dictionary<string, byte[]> Reseal(byte[] oldKey, byte[] newKey, Dictionary<string, byte[]> entries)
        {
            var result = new Dictionary<string, byte[]>();
            foreach (KeyValuePair<string, byte[]> entry in entries)
            {
                if (entry.Value == null) continue;
                byte[] plain;
                try
                {
                    plain = Open(oldKey, entry.Key, entry.Value);
                }
                catch (CryptographicException)
                {
                    continue;
                }
                result[entry.Key] = Seal(newKey, entry.Key, plain);
                Array.Clear(plain, 0, plain.Length);
            }
            return result;
        }

        /// <summary>Hauptschlüssel lesen; null, wenn keiner abgelegt, er nicht lesbar ist oder die Schlüsseldatei fehlt</summary>
        internal static CompositeKey Load(UnlockDatabase database)
        {
            byte[] sealedKey = CredentialStore.Read(Prefix + database.Id);
            if (sealedKey == null) return null;
            byte[] vaultKey = ReadVaultKey();
            byte[] plain = null;
            try
            {
                plain = Open(vaultKey, database.Id, sealedKey);
                return Deserialize(plain);
            }
            catch (CryptographicException)
            {
                Remove(database);
                return null;
            }
            catch (Exception)
            {
                return null;
            }
            finally
            {
                if (plain != null) Array.Clear(plain, 0, plain.Length);
                Array.Clear(vaultKey, 0, vaultKey.Length);
            }
        }

        internal static void Remove(UnlockDatabase database)
        {
            CredentialStore.Delete(Prefix + database.Id);
        }

        /// <summary>Alle Schlüssel und den Tresor löschen (der Windows-Hello-Schlüssel des Kontos bleibt)</summary>
        internal static void RemoveAll()
        {
            CredentialStore.DeleteAll(Prefix);
            _vaultKey = null;
        }

        private static byte[] ReadVaultKey()
        {
            if (_vaultKey == null) throw new InvalidOperationException("Vault locked");
            return _vaultKey.ReadData();
        }

        /// <summary>Aufbau: Version (1) · Nonce (12) · Chiffrat · GCM-Tag (16); die Kennung der Datenbank ist mit geschützt</summary>
        internal static byte[] Seal(byte[] vaultKey, string id, byte[] plain)
        {
            var nonce = new byte[FerryCrypto.GcmNonceBytes];
            using (var rng = RandomNumberGenerator.Create()) rng.GetBytes(nonce);
            byte[] cipher = FerryCrypto.GcmEncrypt(vaultKey, nonce, plain, Associated(id));
            return new byte[] { 1 }.Concat(nonce).Concat(cipher).ToArray();
        }

        /// <summary>Wirft CryptographicException bei geänderten Daten, falschem Tresorschlüssel oder anderer Datenbank</summary>
        internal static byte[] Open(byte[] vaultKey, string id, byte[] data)
        {
            if (data.Length < 1 + FerryCrypto.GcmNonceBytes || data[0] != 1) throw new CryptographicException("Unknown format");
            byte[] nonce = data.Skip(1).Take(FerryCrypto.GcmNonceBytes).ToArray();
            return FerryCrypto.GcmDecrypt(vaultKey, nonce, data.Skip(1 + nonce.Length).ToArray(), Associated(id));
        }

        private static byte[] Associated(string id)
        {
            return Encoding.UTF8.GetBytes("KeePassFerry Hello v1 " + id);
        }

        private const byte KindData = 1, KindKeyFile = 2, KindUserAccount = 3;

        /// <summary>
        /// Bestandteile des Hauptschlüssels: Passwort und andere Schlüssel als ihr Schlüsselwert (KeePass bildet daraus
        /// denselben Hauptschlüssel), Schlüsseldatei nur als Pfad (die Datei bleibt nötig), Windows-Benutzerkonto als Merker
        /// </summary>
        internal static byte[] Serialize(CompositeKey key)
        {
            using (var stream = new MemoryStream())
            using (var writer = new BinaryWriter(stream, Encoding.UTF8))
            {
                List<IUserKey> parts = key.UserKeys.ToList();
                writer.Write((byte)1);
                writer.Write(parts.Count);
                foreach (IUserKey part in parts)
                {
                    var file = part as KcpKeyFile;
                    var custom = part as KcpCustomKey;
                    if (file != null)
                    {
                        writer.Write(KindKeyFile);
                        writer.Write(file.Path ?? "");
                    }
                    else if (part is KcpUserAccount)
                    {
                        writer.Write(KindUserAccount);
                    }
                    else
                    {
                        byte[] data = part.KeyData.ReadData();
                        writer.Write(KindData);
                        // Schlüsselanbieter unter seinem Namen (KeePass merkt ihn sich so je Datenbank), sonst der Typ
                        writer.Write(custom != null ? custom.Name : part.GetType().Name);
                        writer.Write(data.Length);
                        writer.Write(data);
                        Array.Clear(data, 0, data.Length);
                    }
                }
                writer.Flush();
                byte[] result = stream.ToArray();
                Array.Clear(stream.GetBuffer(), 0, (int)stream.Length);
                return result;
            }
        }

        internal static CompositeKey Deserialize(byte[] data)
        {
            using (var reader = new BinaryReader(new MemoryStream(data), Encoding.UTF8))
            {
                if (reader.ReadByte() != 1) return null;
                int count = reader.ReadInt32();
                var key = new CompositeKey();
                for (int i = 0; i < count; i++)
                {
                    byte kind = reader.ReadByte();
                    if (kind == KindKeyFile) key.AddUserKey(new KcpKeyFile(reader.ReadString()));
                    else if (kind == KindUserAccount) key.AddUserKey(new KcpUserAccount());
                    else if (kind == KindData)
                    {
                        string name = reader.ReadString();
                        byte[] value = reader.ReadBytes(reader.ReadInt32());
                        key.AddUserKey(name == typeof(KcpPassword).Name ? PasswordFromKeyData(value) : new KcpCustomKey(name, value, false));
                        Array.Clear(value, 0, value.Length);
                    }
                    else return null;
                }
                return key;
            }
        }

        private static readonly FieldInfo PasswordKeyData = typeof(KcpPassword).GetField("m_pbKeyData", BindingFlags.Instance | BindingFlags.NonPublic);

        /// <summary>
        /// Masterpasswort aus seinem Schlüsselwert (SHA-256 des Passworts) als KcpPassword: KeePass merkt sich dann je Datenbank
        /// „Masterpasswort“ statt eines Schlüsselanbieters. Das Passwort selbst wird nicht gespeichert und bleibt hier leer.
        /// </summary>
        private static IUserKey PasswordFromKeyData(byte[] keyData)
        {
            if (PasswordKeyData == null) return new KcpCustomKey(typeof(KcpPassword).Name, keyData, false);
            var password = (KcpPassword)FormatterServices.GetUninitializedObject(typeof(KcpPassword));
            PasswordKeyData.SetValue(password, new ProtectedBinary(true, keyData));
            return password;
        }

        #endregion
    }

    /// <summary>Generische Einträge in der Windows-Anmeldeinformationsverwaltung (nur dieses Gerät)</summary>
    internal static class CredentialStore
    {
        private const int CredTypeGeneric = 1;
        private const int CredPersistLocalMachine = 2;

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct Credential
        {
            public int Flags;
            public int Type;
            public IntPtr TargetName;
            public IntPtr Comment;
            public long LastWritten;
            public int CredentialBlobSize;
            public IntPtr CredentialBlob;
            public int Persist;
            public int AttributeCount;
            public IntPtr Attributes;
            public IntPtr TargetAlias;
            public IntPtr UserName;
        }

        [DllImport("advapi32.dll", EntryPoint = "CredReadW", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern bool CredRead(string target, int type, int flags, out IntPtr credential);

        [DllImport("advapi32.dll", EntryPoint = "CredWriteW", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern bool CredWrite(ref Credential credential, int flags);

        [DllImport("advapi32.dll", EntryPoint = "CredDeleteW", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern bool CredDelete(string target, int type, int flags);

        [DllImport("advapi32.dll", EntryPoint = "CredEnumerateW", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern bool CredEnumerate(string filter, int flags, out int count, out IntPtr credentials);

        [DllImport("advapi32.dll")]
        private static extern void CredFree(IntPtr buffer);

        internal static byte[] Read(string target)
        {
            IntPtr p;
            if (!CredRead(target, CredTypeGeneric, 0, out p)) return null;
            try
            {
                var c = (Credential)Marshal.PtrToStructure(p, typeof(Credential));
                var data = new byte[c.CredentialBlobSize];
                if (data.Length > 0) Marshal.Copy(c.CredentialBlob, data, 0, data.Length);
                return data;
            }
            finally
            {
                CredFree(p);
            }
        }

        internal static bool Exists(string target)
        {
            IntPtr p;
            if (!CredRead(target, CredTypeGeneric, 0, out p)) return false;
            CredFree(p);
            return true;
        }

        internal static void Write(string target, byte[] data)
        {
            var c = new Credential
            {
                Type = CredTypeGeneric,
                Persist = CredPersistLocalMachine,
                TargetName = Marshal.StringToCoTaskMemUni(target),
                UserName = Marshal.StringToCoTaskMemUni("KeePassFerry"),
                CredentialBlobSize = data.Length,
                CredentialBlob = Marshal.AllocCoTaskMem(data.Length)
            };
            try
            {
                Marshal.Copy(data, 0, c.CredentialBlob, data.Length);
                if (!CredWrite(ref c, 0)) throw new Win32Exception(Marshal.GetLastWin32Error());
            }
            finally
            {
                Marshal.FreeCoTaskMem(c.CredentialBlob);
                Marshal.FreeCoTaskMem(c.TargetName);
                Marshal.FreeCoTaskMem(c.UserName);
            }
        }

        internal static void Delete(string target)
        {
            CredDelete(target, CredTypeGeneric, 0);
        }

        /// <summary>Alle Einträge löschen, deren Name mit prefix beginnt</summary>
        internal static void DeleteAll(string prefix)
        {
            foreach (string name in Names(prefix)) Delete(name);
        }

        /// <summary>Namen aller Einträge, die mit prefix beginnen</summary>
        internal static List<string> Names(string prefix)
        {
            var names = new List<string>();
            int count;
            IntPtr p;
            if (!CredEnumerate(prefix + "*", 0, out count, out p)) return names;
            try
            {
                for (int i = 0; i < count; i++)
                {
                    var c = (Credential)Marshal.PtrToStructure(Marshal.ReadIntPtr(p, i * IntPtr.Size), typeof(Credential));
                    string name = Marshal.PtrToStringUni(c.TargetName);
                    if (name != null && name.StartsWith(prefix, StringComparison.Ordinal)) names.Add(name);
                }
            }
            finally
            {
                CredFree(p);
            }
            return names;
        }
    }
}
