using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace KeePassFerry.Forms
{
    /// <summary>
    /// Gemeinsames Aussehen der Fenster aus dem Eintragsmenü: Kopf mit Logo, Überschrift und Benutzername, Streifen in den
    /// Farben von KeePassFerry, helle Fläche und abgesetzte Leiste mit dem Schließen-Knopf. Maße bei 96 dpi.
    /// </summary>
    internal static class FerryDialogStyle
    {
        internal const int Side = 20;
        private const int LogoSize = 40;

        /// <summary>Legt den Kopf an und gibt den Beginn des Inhalts darunter zurück</summary>
        internal static int AddHeader(Form form, Font titleFont, string title, string subtitle, int formWidth)
        {
            const int left = Side + LogoSize + 14;
            int width = formWidth - left - Side;
            form.Controls.Add(new PictureBox
            {
                Image = Properties.Resources.FerryIcon64,
                SizeMode = PictureBoxSizeMode.Zoom,
                Location = new Point(Side, 18),
                Size = new Size(LogoSize, LogoSize)
            });
            TextBox heading = AddValue(form, title, titleFont, new Point(left - 2, 16), width + 2);
            if (!SystemInformation.HighContrast) heading.ForeColor = Color.FromArgb(21, 73, 127);
            int bottom = heading.Bottom;
            if (subtitle.Length > 0)
            {
                TextBox second = AddValue(form, subtitle, form.Font, new Point(left, bottom + 1), width);
                second.ForeColor = SystemColors.GrayText;
                bottom = second.Bottom;
            }
            var stripe = new Panel { Location = new Point(0, Math.Max(bottom, 18 + LogoSize) + 14), Size = new Size(formWidth, 3) };
            stripe.Paint += delegate(object sender, PaintEventArgs e)
            {
                using (var brush = new LinearGradientBrush(stripe.ClientRectangle, Color.FromArgb(21, 73, 127), Color.FromArgb(34, 197, 94), 0F))
                    e.Graphics.FillRectangle(brush, stripe.ClientRectangle);
            };
            form.Controls.Add(stripe);
            return stripe.Bottom;
        }

        /// <summary>Wert zum Markieren und Kopieren, so hoch wie nötig</summary>
        internal static TextBox AddValue(Form form, string value, Font font, Point location, int width)
        {
            string text = value.Length > 0 ? value : "–";
            // Kennungen haben keine Leerzeichen und brechen im Textfeld an beliebiger Stelle um
            int lines = 1 + (FormScaling.TextWidth(text, font) - 1) / (width - 12);
            var box = new TextBox
            {
                Text = text,
                Font = font,
                ReadOnly = true,
                BorderStyle = BorderStyle.None,
                BackColor = SystemColors.Window,
                Multiline = true,
                TabStop = false,
                Location = location,
                Size = new Size(width, FormScaling.TextHeight("Ag", font, width) * lines + 1)
            };
            form.Controls.Add(box);
            return box;
        }

        /// <summary>Leiste mit dem Schließen-Knopf (Enter und Esc), links auf Wunsch ein Hinweis; legt die Fenstergröße fest</summary>
        internal static void AddFooter(Form form, int y, int formWidth, Label note)
        {
            string closeText = FerryText.T("Close");
            int closeWidth = Math.Max(100, FormScaling.TextWidth(closeText, form.Font) + 24);
            int height = 56;
            var footer = new Panel { BackColor = SystemColors.Control, Location = new Point(0, y) };
            if (note != null)
            {
                int width = formWidth - 2 * Side - closeWidth - 12;
                int noteHeight = FormScaling.TextHeight(note.Text, form.Font, width);
                height = Math.Max(height, noteHeight + 20);
                note.Location = new Point(Side - 3, (height - noteHeight) / 2);
                note.Size = new Size(width, noteHeight);
                footer.Controls.Add(note);
            }
            footer.Size = new Size(formWidth, height);
            var close = new Button
            {
                Text = closeText,
                DialogResult = DialogResult.Cancel,
                UseVisualStyleBackColor = true,
                Size = new Size(closeWidth, 32),
                Location = new Point(formWidth - Side - closeWidth, (height - 32) / 2)
            };
            footer.Controls.Add(close);
            form.Controls.Add(footer);
            form.ClientSize = new Size(formWidth, footer.Bottom);
            form.AcceptButton = form.CancelButton = close;
            form.ActiveControl = close;
        }
    }
}
