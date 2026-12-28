using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace KeePassFerry.Tests
{
    /// <summary>
    /// Erzeugte QR-Codes mit jsQR (dem Leser der Erweiterung) zurücklesen. Braucht Node und extension/node_modules.
    /// </summary>
    [TestClass]
    public class QrCodeTests
    {
        private const string Reader = @"
const jsQR = require(process.argv[1]); const f = jsQR.default || jsQR;
let input = ''; process.stdin.on('data', d => input += d).on('end', () => {
  for (const line of input.trim().split(/\r?\n/)) {
    const n = Math.sqrt(line.length), s = 4, q = 4, w = (n + 2 * q) * s, p = new Uint8ClampedArray(w * w * 4).fill(255);
    for (let y = 0; y < n * s; y++) for (let x = 0; x < n * s; x++)
      if (line[Math.floor(y / s) * n + Math.floor(x / s)] === '1') { const o = ((y + q * s) * w + x + q * s) * 4; p[o] = p[o + 1] = p[o + 2] = 0; }
    const r = f(p, w, w); console.log(r ? r.version + ' ' + Buffer.from(r.data, 'utf8').toString('base64') : 'nicht lesbar');
  }
});";

        [TestMethod]
        public void EveryVersion_IsReadBack()
        {
            var dir = new DirectoryInfo(AppDomain.CurrentDomain.BaseDirectory);
            while (dir != null && !File.Exists(Path.Combine(dir.FullName, "extension", "package.json"))) dir = dir.Parent;
            string module = dir == null ? null : Path.Combine(dir.FullName, "extension", "node_modules", "jsqr");
            if (module == null || !Directory.Exists(module))
            {
                if (Environment.GetEnvironmentVariable("KPF_REQUIRE_INTEROP") == "1") Assert.Fail("jsqr missing");
                Assert.Inconclusive("extension/node_modules missing (npm ci)");
            }

            // Größte Länge je Version (Fehlerkorrektur M, Bytes) laut Norm
            int[] longest = { 14, 26, 42, 62, 84, 106, 122, 152, 180, 213, 251, 287, 331, 362, 412, 450, 504, 560, 624, 666, 711, 779, 857, 911, 997 };
            var random = new Random(88);
            var texts = new List<string> { "otpauth://totp/B%C3%BCro:m%C3%BCller?secret=JBSWY3DPEHPK3PXP&issuer=Büro 中文" };
            foreach (int length in longest)
                texts.Add(new string(Enumerable.Range(0, length).Select(i => (char)random.Next(33, 127)).ToArray()));

            var lines = new StringBuilder();
            for (int i = 0; i < texts.Count; i++)
            {
                QrCode qr = QrCode.Encode(texts[i]);
                if (i > 0) Assert.AreEqual(17 + 4 * i, qr.Size, "Version " + i);
                for (int y = 0; y < qr.Size; y++)
                    for (int x = 0; x < qr.Size; x++) lines.Append(qr.IsDark(y, x) ? '1' : '0');
                lines.Append('\n');
            }
            string script = Path.Combine(Path.GetTempPath(), "kpf-qr-" + Guid.NewGuid().ToString("N") + ".js");
            File.WriteAllText(script, Reader.Replace("process.argv[1]", "process.argv[2]"));
            try
            {
                var psi = new ProcessStartInfo("node", "\"" + script + "\" \"" + module + "\"")
                {
                    UseShellExecute = false, RedirectStandardInput = true, RedirectStandardOutput = true, CreateNoWindow = true
                };
                using (Process p = Process.Start(psi))
                {
                    p.StandardInput.Write(lines.ToString());
                    p.StandardInput.Close();
                    string[] read = p.StandardOutput.ReadToEnd().Trim().Split('\n').Select(l => l.Trim()).ToArray();
                    p.WaitForExit();
                    Assert.AreEqual(texts.Count, read.Length);
                    for (int i = 0; i < texts.Count; i++)
                    {
                        string[] parts = read[i].Split(' ');
                        Assert.AreEqual(2, parts.Length, "Text " + i + ": " + read[i]);
                        Assert.AreEqual(texts[i], Encoding.UTF8.GetString(Convert.FromBase64String(parts[1])));
                    }
                }
            }
            finally
            {
                File.Delete(script);
            }
        }

        [TestMethod]
        public void TooLong_IsRejected()
        {
            Assert.IsNull(QrCode.Encode(new string('a', 998)));
        }
    }
}
