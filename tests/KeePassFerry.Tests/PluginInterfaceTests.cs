using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Jayrock.JsonRpc;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace KeePassFerry.Tests
{
    /// <summary>
    /// Vergleicht die Aufrufe, die die Erweiterung im Plugin nutzen kann, mit der Liste plugin-interface.txt.
    /// Je Aufruf eine Zeile mit Rückgabe, je Wert eine Zeile mit Position und Typ, dazu die Felder der übertragenen Typen.
    /// Vorhandene Zeilen bleiben unverändert; Neues wird in der Liste ergänzt.
    /// </summary>
    [TestClass]
    public class PluginInterfaceTests
    {
        private static readonly string[] Recorded = File.ReadAllLines(
            Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "plugin-interface.txt")).Where(l => l.Trim().Length > 0).ToArray();

        [TestMethod]
        public void RecordedCalls_AreUnchanged()
        {
            string[] gone = Recorded.Except(Current()).ToArray();
            Assert.AreEqual(0, gone.Length, "Geändert oder entfernt, ältere Erweiterungen brauchen es noch:\n" + string.Join("\n", gone));
        }

        [TestMethod]
        public void NewParametersOfRecordedCalls_AreOptional()
        {
            string[] required = Current().Except(Recorded)
                .Where(l => l.Contains("[") && !l.EndsWith(" optional") && Recorded.Any(r => r.StartsWith(l.Substring(0, l.IndexOf('[')) + " -> ")))
                .ToArray();
            Assert.AreEqual(0, required.Length, "Neuer Wert ohne Standardwert:\n" + string.Join("\n", required));
        }

        [TestMethod]
        public void NewCalls_AreRecorded()
        {
            string[] added = Current().Except(Recorded).ToArray();
            Assert.AreEqual(0, added.Length, "In plugin-interface.txt ergänzen:\n" + string.Join("\n", added));
        }

        private static List<string> Current()
        {
            var lines = new List<string>();
            var types = new SortedDictionary<string, Type>(StringComparer.Ordinal);
            foreach (MethodInfo m in typeof(FerryService).GetMethods()
                .Where(m => m.IsDefined(typeof(JsonRpcMethodAttribute), true)).OrderBy(m => m.Name, StringComparer.Ordinal))
            {
                lines.Add("call " + m.Name + " -> " + Name(m.ReturnType, types));
                lines.AddRange(m.GetParameters().Select(p =>
                    "call " + m.Name + "[" + p.Position + "] " + Name(p.ParameterType, types) + (p.IsOptional ? " optional" : "")));
            }

            var done = new HashSet<string>();
            while (types.Keys.Any(k => !done.Contains(k)))
            {
                string key = types.Keys.First(k => !done.Contains(k));
                done.Add(key);
                Type t = types[key];
                if (t.IsEnum)
                {
                    lines.AddRange(Enum.GetNames(t).Select(n => "type " + key + "." + n + " = " + Convert.ToInt64(Enum.Parse(t, n))));
                    continue;
                }
                const BindingFlags flags = BindingFlags.Public | BindingFlags.Instance;
                lines.AddRange(t.GetFields(flags).Select(f => "type " + key + "." + f.Name + " " + Name(f.FieldType, types))
                    .Concat(t.GetProperties(flags).Select(p => "type " + key + "." + p.Name + " " + Name(p.PropertyType, types)))
                    .OrderBy(l => l, StringComparer.Ordinal).ToArray());
            }
            return lines;
        }

        /// <summary>Lesbarer Typname; merkt sich Typen des Plugins, damit auch deren Felder in die Liste kommen</summary>
        private static string Name(Type t, IDictionary<string, Type> types)
        {
            if (t.IsByRef) return Name(t.GetElementType(), types) + "&";
            if (t.IsArray) return Name(t.GetElementType(), types) + "[]";
            if (t.IsGenericType)
                return t.Name.Split('`')[0] + "<" + string.Join(", ", t.GetGenericArguments().Select(a => Name(a, types))) + ">";
            if (t.Assembly == typeof(FerryService).Assembly) types[t.Name] = t;
            return t.Name;
        }
    }
}
