using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Windows.Forms;
using KeePass.Forms;
using KeePass.Util;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace KeePassFerry.Tests
{
    [TestClass]
    public class UpdateWindowTests
    {
        [TestMethod]
        public void UpToDate_OnlyWhenAnExtensionReportedAVersionThatIsInstalled()
        {
            Assert.IsTrue(UpdateWindow.UpToDate("1.0.65", "1.0.65"));
            Assert.IsTrue(UpdateWindow.UpToDate("1.0.64", "1.0.65"));
            Assert.IsFalse(UpdateWindow.UpToDate("1.0.66", "1.0.65"));
            Assert.IsFalse(UpdateWindow.UpToDate(null, "1.0.65"));
        }

        [TestMethod]
        public void Available_IsTheVersionTheExtensionInstalls_NeverOlderThanInstalled()
        {
            Assert.AreEqual("1.0.66", UpdateWindow.Available("1.0.66", "1.0.65"));
            Assert.AreEqual("1.0.65", UpdateWindow.Available("1.0.64", "1.0.65"));
            Assert.AreEqual("–", UpdateWindow.Available(null, "1.0.65"));
        }

        [TestMethod]
        public void Report_KeepsTheHighestVersionAndRejectsAnythingElse()
        {
            foreach (string bad in new[] { null, "", "1.0", "v1.0.1", "1.0.1\n", "<b>1.0.1" })
                Assert.IsFalse(UpdateWindow.Report(bad), bad);
            Assert.IsTrue(UpdateWindow.Report("1.0.9"));
            Assert.IsTrue(UpdateWindow.Report("1.0.10"));
            Assert.IsTrue(UpdateWindow.Report("1.0.8"));
            Assert.AreEqual("1.0.10", UpdateWindow.Needed);
        }

        /// <summary>Das echte Fenster von KeePass: nur die eigene Zeile ändert sich, das Symbol ist das von KeePass</summary>
        [TestMethod]
        public void KeePassWindow_OnlyTheOwnRowChanges()
        {
            Exception error = null;
            var thread = new Thread(delegate()
            {
                try { CheckWindow(); }
                catch (Exception ex) { error = ex; }
            });
            thread.SetApartmentState(ApartmentState.STA);
            thread.Start();
            thread.Join();
            if (error != null) throw new AssertFailedException(error.ToString());
        }

        private static UpdateComponentInfo Component(string name, UpdateComponentStatus status)
        {
            var c = new UpdateComponentInfo(name, 0x0001000000410000UL, string.Empty, "Plugins");
            c.Status = status;
            if (status != UpdateComponentStatus.Unknown) c.VerAvailable = 0x0001000000410000UL;
            return c;
        }

        private static void CheckWindow()
        {
            using (var form = new UpdateCheckForm())
            {
                form.InitEx(new List<UpdateComponentInfo>
                {
                    Component("Another", UpdateComponentStatus.Unknown),
                    Component("Current", UpdateComponentStatus.UpToDate),
                    Component("KeePassFerry", UpdateComponentStatus.Unknown)
                }, false);
                form.StartPosition = FormStartPosition.Manual;
                form.Location = new Point(-5000, -5000);
                form.ShowInTaskbar = false;
                form.Show();
                try
                {
                    var list = (ListView)form.Controls.Find("m_lvInfo", true).Single();
                    Func<string, ListViewItem> row = name => list.Items.Cast<ListViewItem>().Single(i => i.Text == name);
                    Func<string, string> text = name => string.Join("|", row(name).SubItems.Cast<ListViewItem.ListViewSubItem>().Select(s => s.Text));
                    string another = text("Another"), current = text("Current");
                    int unknownIcon = row("Another").ImageIndex;

                    UpdateWindow.Fill(form, null, "1.0.65");
                    Save(form, "update-unbekannt");
                    Assert.AreEqual("KeePassFerry|" + FerryText.T("See browser extension.") + "|1.0.65|–", text("KeePassFerry"));
                    Assert.AreEqual(unknownIcon, row("KeePassFerry").ImageIndex);

                    UpdateWindow.Fill(form, "1.0.66", "1.0.65");
                    Save(form, "update-noetig");
                    Assert.AreEqual("KeePassFerry|" + FerryText.T("See browser extension.") + "|1.0.65|1.0.66", text("KeePassFerry"));
                    Assert.AreEqual(unknownIcon, row("KeePassFerry").ImageIndex);

                    UpdateWindow.Fill(form, "1.0.65", "1.0.65");
                    Save(form, "update-aktuell");
                    Assert.AreEqual(current.Replace("Current", "KeePassFerry"), text("KeePassFerry"));
                    Assert.AreEqual(row("Current").ImageIndex, row("KeePassFerry").ImageIndex);

                    Assert.AreEqual(another, text("Another"));
                    Assert.AreEqual(current, text("Current"));
                }
                finally
                {
                    form.Close();
                }
            }
        }

        private static void Save(Form form, string name)
        {
            string dir = Environment.GetEnvironmentVariable("FERRY_LAYOUT_DIR");
            if (string.IsNullOrEmpty(dir)) return;
            Application.DoEvents();
            using (var image = new Bitmap(form.Width, form.Height))
            {
                form.DrawToBitmap(image, new Rectangle(Point.Empty, form.Size));
                image.Save(Path.Combine(dir, name + ".png"));
            }
        }
    }
}
