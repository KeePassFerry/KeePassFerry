using System;
using System.Windows.Forms;
using KeePass.App;
using KeePass.Plugins;
using KeePass.UI;
using KeePass.Util;
using KeePassFerry.Forms;
using KeePassFerry.Properties;
using KeePassLib;

namespace KeePassFerry
{
    /// <summary>
    /// Untermenü "KeePassFerry" am Eintrag: Passkey und Einmalcode-Schlüssel kopieren, ausschneiden, einfügen und
    /// entfernen (wie bei KeePassPasskey), dazu Passkey-Details, Code kopieren und QR-Code. Kopiert wird nur ein Verweis
    /// auf den Eintrag, nichts davon kommt in die Zwischenablage. Es geht mit allen im selben KeePass geöffneten Datenbanken.
    /// </summary>
    internal sealed class EntryMenu
    {
        /// <summary>Gemerkter Quelleintrag; nach dem Sperren oder Schließen seiner Datenbank nicht mehr auffindbar</summary>
        private sealed class Source
        {
            public PwDatabase Db;
            public PwUuid Uuid;
            public bool Cut;
        }

        private readonly IPluginHost _host;
        private readonly OtpClipboard _otpClipboard;
        private readonly Source[] _sources = new Source[2]; // je EntrySecret

        internal EntryMenu(IPluginHost host, OtpClipboard otpClipboard)
        {
            _host = host;
            _otpClipboard = otpClipboard;
        }

        // KeePass fragt für das Kontextmenü und das Menü "Eintrag" getrennt: jedes Mal ein neues Untermenü
        internal ToolStripMenuItem Create()
        {
            var root = new ToolStripMenuItem("KeePassFerry") { Image = Resources.FerryIcon64 };

            var passkey = new ToolStripMenuItem(FerryText.T("Passkey"));
            Action updatePasskey = AddTransferItems(passkey, EntrySecret.Passkey, FerryText.T("Copy"), FerryText.T("Cut"),
                FerryText.T("Paste"), FerryText.T("Remove"));
            passkey.DropDownItems.Add(new ToolStripSeparator());
            ToolStripItem details = passkey.DropDownItems.Add(FerryText.T("Details..."), null, delegate { ShowPasskeyDetails(); });

            var otp = new ToolStripMenuItem(FerryText.T("One-time code"));
            ToolStripItem code = otp.DropDownItems.Add(FerryText.T("Copy code"), null, delegate { CopyCode(); });
            ToolStripItem qr = otp.DropDownItems.Add(FerryText.T("Show QR code..."), null, delegate { ShowQrCode(); });
            otp.DropDownItems.Add(new ToolStripSeparator());
            Action updateOtp = AddTransferItems(otp, EntrySecret.Otp, FerryText.T("Copy key"), FerryText.T("Cut key"),
                FerryText.T("Paste key"), FerryText.T("Remove key"));

            root.DropDownItems.Add(passkey);
            root.DropDownItems.Add(otp);
            root.DropDownOpening += delegate
            {
                PwDatabase db;
                PwEntry entry = Selected(out db);
                updatePasskey();
                updateOtp();
                details.Enabled = EntryTransfer.Has(entry, EntrySecret.Passkey);
                code.Enabled = entry != null && Totp.Compute(entry, db, DateTime.UtcNow) != null;
                qr.Enabled = EntryTransfer.Has(entry, EntrySecret.Otp);
            };
            return root;
        }

        private Action AddTransferItems(ToolStripMenuItem menu, EntrySecret kind, string copyText, string cutText, string pasteText, string removeText)
        {
            ToolStripItem copy = menu.DropDownItems.Add(copyText, null, delegate { Remember(kind, false); });
            ToolStripItem cut = menu.DropDownItems.Add(cutText, null, delegate { Remember(kind, true); });
            ToolStripItem paste = menu.DropDownItems.Add(pasteText, null, delegate { Paste(kind); });
            ToolStripItem remove = menu.DropDownItems.Add(removeText, null, delegate { Remove(kind); });
            return delegate
            {
                PwDatabase db;
                PwEntry entry = Selected(out db);
                bool has = EntryTransfer.Has(entry, kind);
                bool writable = db != null && !FerryService.IsDatabaseReadOnly(db);
                PwEntry source = SourceEntry(kind);
                copy.Enabled = has;
                cut.Enabled = has && writable;
                remove.Enabled = has && writable;
                paste.Enabled = source != null && entry != null && source != entry && writable;
                // & steht in Menüs für die unterstrichene Taste
                paste.Text = source == null ? pasteText
                    : FerryText.T("{0} (from \"{1}\")", pasteText, Title(source).Replace("&", "&&"));
            };
        }

        // ---------- Auswahl ----------

        // Genau ein markierter Eintrag. Suchergebnisse können aus einer anderen als der aktiven Datenbank stammen
        private PwEntry Selected(out PwDatabase db)
        {
            db = null;
            PwEntry[] entries = _host.MainWindow.GetSelectedEntries();
            if (entries == null || entries.Length != 1) return null;
            db = _host.MainWindow.DocumentManager.FindContainerOf(entries[0]);
            return db != null && db.IsOpen ? entries[0] : null;
        }

        private void Remember(EntrySecret kind, bool cut)
        {
            PwDatabase db;
            PwEntry entry = Selected(out db);
            if (!EntryTransfer.Has(entry, kind)) return;
            _sources[(int)kind] = new Source { Db = db, Uuid = entry.Uuid, Cut = cut };
        }

        private PwEntry SourceEntry(EntrySecret kind)
        {
            Source source = _sources[(int)kind];
            if (source == null) return null;
            PwEntry entry = source.Db.IsOpen ? source.Db.RootGroup.FindEntry(source.Uuid, true) : null;
            if (EntryTransfer.Has(entry, kind)) return entry;
            _sources[(int)kind] = null;
            return null;
        }

        private static string Title(PwEntry entry)
        {
            string title = entry.Strings.ReadSafe(PwDefs.TitleField).Trim();
            if (title.Length == 0) title = entry.Strings.ReadSafe(PwDefs.UserNameField).Trim();
            return title.Length > 40 ? title.Substring(0, 40) + "…" : title;
        }

        // ---------- Übertragen ----------

        private void Paste(EntrySecret kind)
        {
            PwDatabase db;
            PwEntry target = Selected(out db);
            PwEntry source = SourceEntry(kind);
            if (target == null || source == null || source == target) return;
            Source from = _sources[(int)kind];
            if (!Writable(db) || (from.Cut && !Writable(from.Db))) return;
            if (EntryTransfer.WouldReplace(target, kind) && !Ask(kind == EntrySecret.Passkey
                    ? FerryText.T("This entry already contains a passkey. Do you want to replace it?")
                    : FerryText.T("This entry already contains a one-time code key. Do you want to replace it?"))) return;
            // Während der Frage kann sich KeePass gesperrt haben
            if (!db.IsOpen || SourceEntry(kind) != source) return;

            EntryTransfer.Write(source, target, db, kind);
            if (!from.Cut)
            {
                Save(db);
                return;
            }
            // Ausschneiden: die Quelle erst leeren, wenn das Ziel gespeichert ist
            if (db != from.Db && !Save(db)) return;
            EntryTransfer.Remove(source, from.Db, kind);
            _sources[(int)kind] = null;
            Save(from.Db);
        }

        private void Remove(EntrySecret kind)
        {
            PwDatabase db;
            PwEntry entry = Selected(out db);
            if (!EntryTransfer.Has(entry, kind) || !Writable(db)) return;
            if (!Ask(kind == EntrySecret.Passkey
                    ? FerryText.T("Do you want to remove the passkey from \"{0}\"?", Title(entry))
                    : FerryText.T("Do you want to remove the one-time code key from \"{0}\"?", Title(entry)))) return;
            if (!db.IsOpen) return;
            EntryTransfer.Remove(entry, db, kind);
            Save(db);
        }

        private bool Ask(string question)
        {
            return MessageBox.Show(_host.MainWindow, question, "KeePassFerry", MessageBoxButtons.YesNo,
                MessageBoxIcon.Question, MessageBoxDefaultButton.Button2) == DialogResult.Yes;
        }

        private bool Writable(PwDatabase db)
        {
            if (!FerryService.IsDatabaseReadOnly(db, true)) return true;
            MessageBox.Show(_host.MainWindow, FerryText.T("This database is read-only."), "KeePassFerry",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return false;
        }

        // Fehler beim Speichern meldet KeePass selbst; die Datenbank gilt dann weiter als geändert
        private bool Save(PwDatabase db)
        {
            db.Modified = true;
            _host.MainWindow.SaveDatabase(db, null);
            _host.MainWindow.UpdateUI(false, null, false, null, true, null, false);
            return !db.Modified;
        }

        // ---------- Anzeigen ----------

        private void ShowPasskeyDetails()
        {
            PwDatabase db;
            PwEntry entry = Selected(out db);
            if (!EntryTransfer.Has(entry, EntrySecret.Passkey)) return;
            UIUtil.ShowDialogAndDestroy(new FerryPasskeyForm(entry));
        }

        private void CopyCode()
        {
            PwDatabase db;
            PwEntry entry = Selected(out db);
            if (entry != null) _otpClipboard.Copy(entry, db);
        }

        private void ShowQrCode()
        {
            PwDatabase db;
            PwEntry entry = Selected(out db);
            if (!EntryTransfer.Has(entry, EntrySecret.Otp) || !AppPolicy.Try(AppPolicyId.UnhidePasswords)) return;
            QrCode qr = QrCode.Encode(OtpSync.UriForOtherDevice(entry, db));
            if (qr == null)
            {
                MessageBox.Show(_host.MainWindow, FerryText.T("This key is too long for a QR code."), "KeePassFerry",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            UIUtil.ShowDialogAndDestroy(new FerryQrForm(entry, db, qr));
        }
    }
}
