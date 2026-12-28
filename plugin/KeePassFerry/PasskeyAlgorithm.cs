using System;
using KeePassLib.Utility;

namespace KeePassFerry
{
    /// <summary>
    /// Verfahren eines gespeicherten Passkeys, abgelesen an der Kennung im privaten Schlüssel (PKCS#8)
    /// </summary>
    internal static class PasskeyAlgorithm
    {
        internal const string Supported = "ES256";

        // DER-Kodierung der OIDs samt Typ und Länge; die Kurve steht hinter der allgemeinen Kennung für EC-Schlüssel
        private static readonly string[] Known =
        {
            "ES256", "06082A8648CE3D030107",
            "ES384", "06052B81040022",
            "ES512", "06052B81040023",
            "RS256", "06092A864886F70D010101",
            "EdDSA", "06032B6570",
            "ML-DSA-44", "0609608648016503040311",
            "ML-DSA-65", "0609608648016503040312",
            "ML-DSA-87", "0609608648016503040313"
        };

        /// <summary>Name wie in der WebAuthn-Liste (ES256, RS256 …); null, wenn nicht erkannt</summary>
        internal static string Name(string pem)
        {
            byte[] der = Decode(pem);
            if (der == null) return null;
            try
            {
                // Die Kennung steht am Anfang, vor dem eigentlichen Schlüssel
                string start = MemUtil.ByteArrayToHexString(MemUtil.Mid(der, 0, Math.Min(der.Length, 40)));
                for (int i = 0; i < Known.Length; i += 2)
                    if (start.IndexOf(Known[i + 1], StringComparison.OrdinalIgnoreCase) >= 0) return Known[i];
                return null;
            }
            finally
            {
                Array.Clear(der, 0, der.Length);
            }
        }

        private static byte[] Decode(string pem)
        {
            string body = "";
            foreach (string line in (pem ?? "").Split('\n'))
                if (!line.StartsWith("-----", StringComparison.Ordinal)) body += line.Trim();
            if (body.Length == 0) return null;
            try { return Convert.FromBase64String(body); }
            catch (FormatException) { return null; }
        }
    }
}
