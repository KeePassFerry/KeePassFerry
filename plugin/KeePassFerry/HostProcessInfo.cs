using System;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;

namespace KeePassFerry
{
    /// <summary>
    /// Wer den Native-Messaging-Host gestartet hat, ermittelt vom Plugin selbst (nicht vom Host gemeldet):
    /// Erweiterung aus der Befehlszeile, die der Browser setzt (Chromium: "chrome-extension://ID/"; Firefox: Pfad des
    /// Manifests, dann die Add-on-ID), und Browser aus dem Elternprozess. Chromium startet den Host über cmd.exe,
    /// dann zählt dessen Elternprozess.
    /// </summary>
    internal sealed class HostProcessInfo
    {
        // Befehlszeile ohne Programmpfad
        public string[] Arguments = new string[0];
        public string BrowserExe;
        public string BrowserName;

        // Bekannte Browser (Dateiname); andere Elternprozesse zeigt das Kopplungsfenster mit Warnung
        private static readonly string[] KnownBrowsers =
        {
            "msedge.exe", "chrome.exe", "firefox.exe", "brave.exe", "vivaldi.exe", "opera.exe", "chromium.exe",
            "librewolf.exe", "waterfox.exe", "floorp.exe", "zen.exe", "thorium.exe"
        };

        public bool BrowserKnown
        {
            get
            {
                if (BrowserExe == null) return false;
                string file = Path.GetFileName(BrowserExe);
                return Array.Exists(KnownBrowsers, b => string.Equals(b, file, StringComparison.OrdinalIgnoreCase));
            }
        }

        /// <summary>Erweiterung, die den Host aufgerufen hat: Chromium-Herkunft oder Firefox-Add-on-ID; null, wenn keine</summary>
        public string ExtensionOrigin
        {
            get { return OriginFromArguments(Arguments); }
        }

        /// <summary>
        /// Laufender Host, dessen Datei das Setup durch eine neue Version ersetzt hat: Es benennt Dateien in Gebrauch in
        /// "KeePassFerryHost.exe.JJJJMMTThhmmss.old" um (MoveAsideFilesInUse), und Windows meldet den neuen Namen
        /// </summary>
        internal static bool IsReplacedHost(string actual, string host)
        {
            return actual != null && host != null && actual.StartsWith(host, StringComparison.OrdinalIgnoreCase) &&
                Regex.IsMatch(actual.Substring(host.Length), @"\A\.[0-9]{14}\.old\z", RegexOptions.IgnoreCase);
        }

        internal static bool Terminate(uint pid)
        {
            IntPtr process = OpenProcess(ProcessTerminate, false, pid);
            if (process == IntPtr.Zero) return false;
            try
            {
                return TerminateProcess(process, 0);
            }
            finally
            {
                CloseHandle(process);
            }
        }

        private const uint ProcessTerminate = 0x0001;

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool TerminateProcess(IntPtr process, uint exitCode);

        internal static string OriginFromArguments(string[] args)
        {
            if (args == null || args.Length == 0) return null;
            if (args[0].StartsWith("chrome-extension://", StringComparison.Ordinal)) return args[0];
            if (args.Length >= 2 && args[0].EndsWith(".json", StringComparison.OrdinalIgnoreCase)) return args[1];
            return null;
        }

        /// <summary>null, wenn die Befehlszeile des Hosts nicht zu lesen ist</summary>
        public static HostProcessInfo Inspect(uint hostPid)
        {
            IntPtr host = OpenProcess(ProcessQueryLimitedInformation, false, hostPid);
            if (host == IntPtr.Zero) return null;
            try
            {
                string commandLine = CommandLineOf(host);
                if (commandLine == null) return null;
                var info = new HostProcessInfo { Arguments = SplitArguments(commandLine) };
                FindBrowser(host, info);
                return info;
            }
            finally
            {
                CloseHandle(host);
            }
        }

        // Elternprozess (über cmd.exe hinweg); nur wenn er vor dem Kind gestartet wurde, sonst wäre die Nummer neu vergeben
        private static void FindBrowser(IntPtr child, HostProcessInfo info)
        {
            IntPtr current = child;
            bool ownsCurrent = false;
            try
            {
                for (int depth = 0; depth < 2; depth++)
                {
                    uint parentPid;
                    if (!ParentPidOf(current, out parentPid)) return;
                    IntPtr parent = OpenProcess(ProcessQueryLimitedInformation, false, parentPid);
                    if (parent == IntPtr.Zero) return;
                    if (!StartedBefore(parent, current))
                    {
                        CloseHandle(parent);
                        return;
                    }
                    if (ownsCurrent) CloseHandle(current);
                    current = parent;
                    ownsCurrent = true;

                    string exe = ImagePathOf(current);
                    if (exe == null) return;
                    if (depth == 0 && string.Equals(Path.GetFileName(exe), "cmd.exe", StringComparison.OrdinalIgnoreCase))
                        continue;
                    info.BrowserExe = exe;
                    info.BrowserName = DescriptionOf(exe);
                    return;
                }
            }
            finally
            {
                if (ownsCurrent) CloseHandle(current);
            }
        }

        private static string DescriptionOf(string exe)
        {
            try
            {
                string description = FileVersionInfo.GetVersionInfo(exe).FileDescription;
                if (!string.IsNullOrWhiteSpace(description)) return description.Trim();
            }
            catch (Exception)
            {
            }
            return Path.GetFileNameWithoutExtension(exe);
        }

        private static string[] SplitArguments(string commandLine)
        {
            int count;
            IntPtr argv = CommandLineToArgvW(commandLine, out count);
            if (argv == IntPtr.Zero) return new string[0];
            try
            {
                var args = new string[Math.Max(0, count - 1)];
                for (int i = 1; i < count; i++)
                    args[i - 1] = Marshal.PtrToStringUni(Marshal.ReadIntPtr(argv, i * IntPtr.Size));
                return args;
            }
            finally
            {
                LocalFree(argv);
            }
        }

        private static string CommandLineOf(IntPtr process)
        {
            int size = 4096;
            for (int attempt = 0; attempt < 3; attempt++)
            {
                IntPtr buffer = Marshal.AllocHGlobal(size);
                try
                {
                    int needed;
                    int status = NtQueryInformationProcess(process, ProcessCommandLineInformation, buffer, size, out needed);
                    if (status == StatusInfoLengthMismatch && needed > size)
                    {
                        size = needed;
                        continue;
                    }
                    if (status != 0) return null;
                    // UNICODE_STRING { USHORT Length; USHORT MaximumLength; PWSTR Buffer }
                    int length = (ushort)Marshal.ReadInt16(buffer);
                    IntPtr text = Marshal.ReadIntPtr(buffer, IntPtr.Size);
                    return length == 0 || text == IntPtr.Zero ? "" : Marshal.PtrToStringUni(text, length / 2);
                }
                finally
                {
                    Marshal.FreeHGlobal(buffer);
                }
            }
            return null;
        }

        private static bool ParentPidOf(IntPtr process, out uint parentPid)
        {
            parentPid = 0;
            var pbi = new ProcessBasicInformation();
            int needed;
            if (NtQueryInformationProcess(process, 0, ref pbi, Marshal.SizeOf(pbi), out needed) != 0) return false;
            parentPid = (uint)pbi.InheritedFromUniqueProcessId.ToUInt64();
            return parentPid != 0;
        }

        private static bool StartedBefore(IntPtr parent, IntPtr child)
        {
            long parentStart, childStart, unused1, unused2, unused3;
            if (!GetProcessTimes(parent, out parentStart, out unused1, out unused2, out unused3)) return false;
            if (!GetProcessTimes(child, out childStart, out unused1, out unused2, out unused3)) return false;
            return parentStart <= childStart;
        }

        internal static string ImagePathOf(IntPtr process)
        {
            var sb = new StringBuilder(1024);
            uint size = (uint)sb.Capacity;
            return QueryFullProcessImageName(process, 0, sb, ref size) ? sb.ToString() : null;
        }

        private const uint ProcessQueryLimitedInformation = 0x1000;
        private const int ProcessCommandLineInformation = 60;
        private const int StatusInfoLengthMismatch = unchecked((int)0xC0000004);

        [StructLayout(LayoutKind.Sequential)]
        private struct ProcessBasicInformation
        {
            public IntPtr ExitStatus;
            public IntPtr PebBaseAddress;
            public UIntPtr AffinityMask;
            public IntPtr BasePriority;
            public UIntPtr UniqueProcessId;
            public UIntPtr InheritedFromUniqueProcessId;
        }

        [DllImport("ntdll.dll")]
        private static extern int NtQueryInformationProcess(IntPtr process, int infoClass, IntPtr info, int size, out int returned);

        [DllImport("ntdll.dll")]
        private static extern int NtQueryInformationProcess(IntPtr process, int infoClass, ref ProcessBasicInformation info, int size, out int returned);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern IntPtr OpenProcess(uint access, bool inherit, uint pid);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool CloseHandle(IntPtr handle);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool GetProcessTimes(IntPtr process, out long creation, out long exit, out long kernel, out long user);

        [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        private static extern bool QueryFullProcessImageName(IntPtr process, uint flags, StringBuilder name, ref uint size);

        [DllImport("shell32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        private static extern IntPtr CommandLineToArgvW(string commandLine, out int count);

        [DllImport("kernel32.dll")]
        private static extern IntPtr LocalFree(IntPtr memory);
    }
}
