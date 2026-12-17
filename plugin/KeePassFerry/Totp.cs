using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using KeePass.Util.Spr;
using KeePassLib;
using KeePassLib.Collections;
using KeePassLib.Security;

namespace KeePassFerry
{
    /// <summary>
    /// Aktueller TOTP-Code eines Eintrags
    /// </summary>
    public class TotpResult
    {
        public string code;
        public int remainingSeconds;
        public int period;
    }

    /// <summary>
    /// Berechnet TOTP-Codes (RFC 6238) aus dem Feld "otp" (otpauth-URI, KeePassXC-Format)
    /// oder aus den KeePass-eigenen Feldern TimeOtp-*
    /// </summary>
    public static class Totp
    {
        public const string OtpField = "otp";
        // KeeTrayTOTP: Seed (Base32) und Einstellungen "Dauer;Länge(;Zeitkorrektur-URL)", Länge "S" = Steam
        public const string TraySeedField = "TOTP Seed";
        public const string TraySettingsField = "TOTP Settings";

        public static bool HasTotp(PwEntry entry)
        {
            return !string.IsNullOrEmpty(entry.Strings.ReadSafe(OtpField)) || HasNativeTimeOtp(entry) || HasKeeTrayTotp(entry);
        }

        private static bool HasKeeTrayTotp(PwEntry entry)
        {
            return !string.IsNullOrEmpty(ReadField(entry.Strings, TraySeedField));
        }

        private static bool HasNativeTimeOtp(PwEntry entry)
        {
            foreach (string suffix in new[] { "", "-Hex", "-Base32", "-Base64" })
                if (!string.IsNullOrEmpty(entry.Strings.ReadSafe("TimeOtp-Secret" + suffix)))
                    return true;
            return false;
        }

        /// <summary>
        /// Aktueller Code oder null, wenn der Eintrag kein (gültiges) TOTP hat
        /// </summary>
        public static TotpResult Compute(PwEntry entry, PwDatabase db, DateTime utcNow)
        {
            string uri = entry.Strings.ReadSafe(OtpField).Trim();
            if (uri.StartsWith("otpauth://", StringComparison.OrdinalIgnoreCase))
                return ComputeFromUri(uri, utcNow);

            if (HasNativeTimeOtp(entry))
                return ComputeNative(entry, db);

            // KeeOtp(2): "otp" enthält key=...&step=...&size=... statt einer otpauth-URI
            TotpResult legacy = ComputeLegacyOtp(uri, utcNow);
            if (legacy != null)
                return legacy;

            // KeeTrayTOTP: eigene Stringfelder TOTP Seed / TOTP Settings
            return ComputeKeeTray(entry, utcNow);
        }

        // Feldnamen der anderen Plugins unabhängig von der Groß-/Kleinschreibung lesen
        private static string ReadField(ProtectedStringDictionary strings, string name)
        {
            string value = strings.ReadSafe(name);
            if (!string.IsNullOrEmpty(value)) return value;
            foreach (KeyValuePair<string, ProtectedString> kv in strings)
                if (string.Equals(kv.Key, name, StringComparison.OrdinalIgnoreCase))
                    return kv.Value.ReadString();
            return "";
        }

        // KeeOtp(1)/KeeOtp2 im "KeeOtp1Mode": key=<secret>&type=totp|steam&step=<Sekunden>&size=<Stellen>
        // (&encoding=Base32|Base64|Hex|UTF8, &otpHashMode=Sha1|Sha256|Sha512, &encoder=steam)
        private static TotpResult ComputeLegacyOtp(string raw, DateTime utcNow)
        {
            if (string.IsNullOrEmpty(raw) || raw.IndexOf('=') < 0) return null;
            Dictionary<string, string> query = ParseQueryString(raw);
            string keyText;
            if (!query.TryGetValue("key", out keyText) || string.IsNullOrWhiteSpace(keyText)) return null;

            string value;
            string type = query.TryGetValue("type", out value) ? value.Trim() : "totp";
            if (type.Equals("hotp", StringComparison.OrdinalIgnoreCase)) return null; // zeitbasiert nicht möglich
            bool steam = type.Equals("steam", StringComparison.OrdinalIgnoreCase);
            if (query.TryGetValue("encoder", out value) && value.Equals("steam", StringComparison.OrdinalIgnoreCase))
                steam = true;

            string encoding = query.TryGetValue("encoding", out value) ? value : null;
            byte[] key = DecodeSecret(keyText, encoding);
            if (key == null || key.Length == 0) return null;

            int period = 30, digits = steam ? 5 : 6;
            if (query.TryGetValue("step", out value))
            {
                int step;
                if (int.TryParse(value, out step) && step > 0) period = step;
            }
            if (!steam && query.TryGetValue("size", out value))
            {
                int size;
                if (int.TryParse(value, out size) && size >= 6 && size <= 10) digits = size;
            }

            string algorithm = "SHA1";
            if (query.TryGetValue("otpHashMode", out value)) algorithm = NormalizeAlgorithm(value);
            return ComputeCode(key, period, digits, algorithm, steam, utcNow);
        }

        // KeeTrayTOTP: TOTP Seed (Base32) + TOTP Settings "30;6" (Länge "S" = Steam, dritter Teil ignoriert)
        private static TotpResult ComputeKeeTray(PwEntry entry, DateTime utcNow)
        {
            string seed = ReadField(entry.Strings, TraySeedField);
            if (string.IsNullOrWhiteSpace(seed)) return null;
            byte[] key = Base32Decode(seed);
            if (key == null || key.Length == 0) return null;

            int period = 30, digits = 6;
            bool steam = false;
            string settings = ReadField(entry.Strings, TraySettingsField);
            if (!string.IsNullOrEmpty(settings))
            {
                string[] parts = settings.Split(new[] { ';', ',' }, StringSplitOptions.None);
                int n;
                if (parts.Length > 0 && int.TryParse(parts[0].Trim(), out n) && n > 0) period = n;
                if (parts.Length > 1)
                {
                    string length = parts[1].Trim();
                    if (length.Equals("S", StringComparison.OrdinalIgnoreCase))
                    {
                        steam = true;
                        digits = 5;
                    }
                    else if (int.TryParse(length, out n) && n >= 6 && n <= 10)
                        digits = n;
                }
            }
            return ComputeCode(key, period, digits, "SHA1", steam, utcNow);
        }

        private static TotpResult ComputeCode(byte[] key, int period, int digits, string algorithm, bool steam, DateTime utcNow)
        {
            long counter = (long)Math.Floor((utcNow - new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc)).TotalSeconds / period);
            string code = steam ? GenerateSteam(key, counter, algorithm) : GenerateHotp(key, counter, digits, algorithm);
            Array.Clear(key, 0, key.Length);
            if (code == null) return null;
            return new TotpResult { code = code, period = period, remainingSeconds = Remaining(utcNow, period) };
        }

        private static byte[] DecodeSecret(string text, string encoding)
        {
            string enc = (encoding ?? "").Trim();
            if (enc.Equals("base64", StringComparison.OrdinalIgnoreCase))
            {
                try { return Convert.FromBase64String(text.Trim()); }
                catch (FormatException) { return null; }
            }
            if (enc.Equals("hex", StringComparison.OrdinalIgnoreCase))
            {
                string hexText = text.Replace(" ", "").Replace("-", "");
                if (hexText.Length % 2 != 0) return null;
                var hex = new byte[hexText.Length / 2];
                for (int i = 0; i < hex.Length; i++)
                    if (!byte.TryParse(hexText.Substring(i * 2, 2), System.Globalization.NumberStyles.HexNumber, null, out hex[i])) return null;
                return hex;
            }
            if (enc.Equals("utf8", StringComparison.OrdinalIgnoreCase) || enc.Equals("utf-8", StringComparison.OrdinalIgnoreCase)
                || enc.Equals("plain", StringComparison.OrdinalIgnoreCase) || enc.Equals("ascii", StringComparison.OrdinalIgnoreCase))
                return Encoding.UTF8.GetBytes(text);
            return Base32Decode(text);
        }

        private static string NormalizeAlgorithm(string value)
        {
            string text = (value ?? "").ToUpperInvariant().Replace("-", "").Replace("_", "");
            if (text.Contains("SHA256")) return "SHA256";
            if (text.Contains("SHA512")) return "SHA512";
            return "SHA1";
        }

        private static Dictionary<string, string> ParseQueryString(string data)
        {
            var result = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            int queryStart = data.IndexOf('?');
            if (queryStart >= 0) data = data.Substring(queryStart + 1);
            foreach (string part in data.Split('&'))
            {
                int eq = part.IndexOf('=');
                if (eq <= 0) continue;
                string name = Uri.UnescapeDataString(part.Substring(0, eq));
                string value = Uri.UnescapeDataString(part.Substring(eq + 1).Replace('+', ' '));
                if (!result.ContainsKey(name)) result[name] = value;
            }
            return result;
        }

        // KeePass-eigene TimeOtp-Felder selbst auswerten (RFC 6238). Bewusst ohne SprEngine ("{TIMEOTP}"):
        // dort hängen sich andere Plugins ein, was außerhalb des UI-Threads hängen bleiben kann.
        private static TotpResult ComputeNative(PwEntry entry, PwDatabase db)
        {
            byte[] key = NativeSecret(entry);
            if (key == null || key.Length == 0)
                return null;
            int digits, period;
            if (!int.TryParse(entry.Strings.ReadSafe("TimeOtp-Length"), out digits) || digits < 6 || digits > 10)
                digits = 6;
            if (!int.TryParse(entry.Strings.ReadSafe("TimeOtp-Period"), out period) || period <= 0)
                period = 30;
            string algorithm;
            switch (entry.Strings.ReadSafe("TimeOtp-Algorithm").Trim().ToUpperInvariant())
            {
                case "HMAC-SHA-256": algorithm = "SHA256"; break;
                case "HMAC-SHA-512": algorithm = "SHA512"; break;
                default: algorithm = "SHA1"; break;
            }
            DateTime utcNow = DateTime.UtcNow;
            long counter = (long)Math.Floor((utcNow - new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc)).TotalSeconds / period);
            string code = GenerateHotp(key, counter, digits, algorithm);
            Array.Clear(key, 0, key.Length);
            if (code == null)
                return null;
            return new TotpResult { code = code, period = period, remainingSeconds = Remaining(utcNow, period) };
        }

        // Schlüssel aus TimeOtp-Secret (UTF-8), -Hex, -Base32 oder -Base64
        private static byte[] NativeSecret(PwEntry entry)
        {
            return NativeSecret(entry.Strings);
        }

        internal static byte[] NativeSecret(KeePassLib.Collections.ProtectedStringDictionary strings)
        {
            string s = strings.ReadSafe("TimeOtp-Secret");
            if (!string.IsNullOrEmpty(s)) return Encoding.UTF8.GetBytes(s);
            s = strings.ReadSafe("TimeOtp-Secret-Hex").Replace(" ", "");
            if (!string.IsNullOrEmpty(s))
            {
                if (s.Length % 2 != 0) return null;
                var hex = new byte[s.Length / 2];
                for (int i = 0; i < hex.Length; i++)
                    if (!byte.TryParse(s.Substring(i * 2, 2), System.Globalization.NumberStyles.HexNumber, null, out hex[i])) return null;
                return hex;
            }
            s = strings.ReadSafe("TimeOtp-Secret-Base32");
            if (!string.IsNullOrEmpty(s)) return Base32Decode(s);
            s = strings.ReadSafe("TimeOtp-Secret-Base64");
            if (!string.IsNullOrEmpty(s))
            {
                try { return Convert.FromBase64String(s.Trim()); }
                catch (FormatException) { return null; }
            }
            return null;
        }

        internal static TotpResult ComputeFromUri(string uri, DateTime utcNow)
        {
            var query = ParseQuery(uri);
            string secret;
            if (!query.TryGetValue("secret", out secret))
                return null;
            byte[] key = Base32Decode(secret);
            if (key == null || key.Length == 0)
                return null;

            int digits = 6, period = 30;
            string value;
            if (query.TryGetValue("digits", out value)) int.TryParse(value, out digits);
            if (query.TryGetValue("period", out value)) int.TryParse(value, out period);
            if (digits < 6 || digits > 10) digits = 6;
            if (period <= 0) period = 30;
            string algorithm = query.TryGetValue("algorithm", out value) ? NormalizeAlgorithm(value) : "SHA1";

            // Steam Guard nutzt eigenes Alphabet; im KeePassXC-Format als encoder=steam markiert
            bool steam = (query.TryGetValue("encoder", out value) && value.Equals("steam", StringComparison.OrdinalIgnoreCase))
                         || uri.StartsWith("otpauth://steam/", StringComparison.OrdinalIgnoreCase);

            long counter = (long)Math.Floor((utcNow - new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc)).TotalSeconds / period);
            string code = steam ? GenerateSteam(key, counter, algorithm) : GenerateHotp(key, counter, digits, algorithm);
            if (code == null)
                return null;
            return new TotpResult { code = code, period = period, remainingSeconds = Remaining(utcNow, period) };
        }

        private static int Remaining(DateTime utcNow, int period)
        {
            long seconds = (long)(utcNow - new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc)).TotalSeconds;
            return period - (int)(seconds % period);
        }

        private static byte[] Hmac(byte[] key, long counter, string algorithm)
        {
            byte[] msg = BitConverter.GetBytes(counter);
            if (BitConverter.IsLittleEndian) Array.Reverse(msg);
            HMAC hmac;
            switch (algorithm)
            {
                case "SHA1": hmac = new HMACSHA1(key); break;
                case "SHA256": hmac = new HMACSHA256(key); break;
                case "SHA512": hmac = new HMACSHA512(key); break;
                default: return null;
            }
            using (hmac)
                return hmac.ComputeHash(msg);
        }

        private static int Truncate(byte[] hash)
        {
            int offset = hash[hash.Length - 1] & 0x0F;
            return ((hash[offset] & 0x7F) << 24) | (hash[offset + 1] << 16) | (hash[offset + 2] << 8) | hash[offset + 3];
        }

        internal static string GenerateHotp(byte[] key, long counter, int digits, string algorithm)
        {
            byte[] hash = Hmac(key, counter, algorithm);
            if (hash == null) return null;
            long binary = Truncate(hash);
            long mod = 1;
            for (int i = 0; i < digits; i++) mod *= 10;
            return (binary % mod).ToString().PadLeft(digits, '0');
        }

        private static string GenerateSteam(byte[] key, long counter, string algorithm)
        {
            const string alphabet = "23456789BCDFGHJKMNPQRTVWXY";
            byte[] hash = Hmac(key, counter, algorithm);
            if (hash == null) return null;
            int binary = Truncate(hash);
            var sb = new StringBuilder();
            for (int i = 0; i < 5; i++)
            {
                sb.Append(alphabet[binary % alphabet.Length]);
                binary /= alphabet.Length;
            }
            return sb.ToString();
        }

        internal static Dictionary<string, string> ParseQuery(string uri)
        {
            var result = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            int q = uri.IndexOf('?');
            if (q < 0) return result;
            foreach (string part in uri.Substring(q + 1).Split('&'))
            {
                int eq = part.IndexOf('=');
                if (eq <= 0) continue;
                string name = Uri.UnescapeDataString(part.Substring(0, eq));
                string value = Uri.UnescapeDataString(part.Substring(eq + 1).Replace('+', ' '));
                if (!result.ContainsKey(name)) result[name] = value;
            }
            return result;
        }

        internal static byte[] Base32Decode(string input)
        {
            const string alphabet = "ABCDEFGHIJKLMNOPQRSTUVWXYZ234567";
            var output = new List<byte>();
            int buffer = 0, bits = 0;
            foreach (char raw in input.ToUpperInvariant())
            {
                if (raw == '=' || raw == ' ' || raw == '-') continue;
                int val = alphabet.IndexOf(raw);
                if (val < 0) return null;
                buffer = (buffer << 5) | val;
                bits += 5;
                if (bits >= 8)
                {
                    output.Add((byte)((buffer >> (bits - 8)) & 0xFF));
                    bits -= 8;
                }
            }
            return output.ToArray();
        }
    }
}
