using System;
using System.IO;
using System.Linq;
using KeePass.Util;

namespace KeePassFerry
{
    /// <summary>
    /// Meldung, wenn der Kanal zum Browser schon belegt ist: KeePass lädt das Plugin aus jeder Kopie im Plugins-Ordner einmal,
    /// oder unter diesem Windows-Benutzer läuft ein zweites KeePass
    /// </summary>
    internal static class PluginCopies
    {
        private const string PluginsFolder = "Plugins";

        /// <summary>Ort, an den das Setup das Plugin kopiert</summary>
        internal static string ExpectedPath(string keepassDir)
        {
            return Path.Combine(keepassDir, PluginsFolder, "KeePassFerry", "KeePassFerry.dll");
        }

        /// <summary>Alle Kopien des Plugins, die KeePass lädt: direkt im KeePass-Ordner und in Plugins mit Unterordnern</summary>
        internal static string[] Find(string keepassDir)
        {
            return Files(keepassDir, SearchOption.TopDirectoryOnly)
                .Concat(Files(Path.Combine(keepassDir, PluginsFolder), SearchOption.AllDirectories))
                .OrderBy(f => f, StringComparer.OrdinalIgnoreCase).ToArray();
        }

        private static string[] Files(string folder, SearchOption option)
        {
            try
            {
                return Directory.GetFiles(folder, "KeePassFerry*.dll", option)
                    .Where(f => f.EndsWith(".dll", StringComparison.OrdinalIgnoreCase)).ToArray();
            }
            catch (Exception)
            {
                return new string[0];
            }
        }

        internal static string Message(string[] copies, string expected)
        {
            if (copies.Length < 2)
                return FerryText.T("KeePassFerry is already active in another KeePass that is running for this Windows user. The browser can only connect to that one.\n\nTo use KeePassFerry here, exit the other KeePass and restart this one.");
            return FerryText.T("The KeePassFerry plugin is in the KeePass folder more than once:\n\n{0}\n\nExit KeePass and delete all copies except this one:\n\n{1}",
                string.Join("\n", copies), copies.FirstOrDefault(c => string.Equals(c, expected, StringComparison.OrdinalIgnoreCase)) ?? copies.OrderByDescending(File.GetLastWriteTimeUtc).First());
        }

        internal static string Message()
        {
            string dir = Path.GetDirectoryName(WinUtil.GetExecutable());
            return Message(Find(dir), ExpectedPath(dir));
        }
    }
}
