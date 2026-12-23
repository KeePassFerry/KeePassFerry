using System;
using System.Drawing;
using System.Windows.Forms;

namespace KeePassFerry.Forms
{
    /// <summary>
    /// Skaliert im Code aufgebaute Dialoge passend zur DPI-Einstellung von Windows: Fenster, Abstände, Felder und
    /// Spaltenbreiten wachsen um denselben Faktor. Die Schrift ist in Punkt angegeben und wächst von selbst mit.
    /// Die Dialoge verwenden AutoScaleMode.None, damit nichts doppelt skaliert wird.
    /// </summary>
    internal static class FormScaling
    {
        internal static float Factor
        {
            get
            {
                using (Graphics g = Graphics.FromHwnd(IntPtr.Zero))
                    return g.DpiX / 96F;
            }
        }

        /// <summary>Höhe eines umbrechenden Texts bei 96 dpi</summary>
        internal static int TextHeight(string text, Font font, int width)
        {
            float factor = Factor;
            Size size = TextRenderer.MeasureText(text, font, new Size((int)(width * factor), 0), TextFormatFlags.WordBreak);
            return (int)Math.Ceiling(size.Height / factor);
        }

        /// <summary>Breite eines einzeiligen Texts bei 96 dpi</summary>
        internal static int TextWidth(string text, Font font)
        {
            return (int)Math.Ceiling(TextRenderer.MeasureText(text, font).Width / Factor);
        }

        internal static void Apply(Form form, params ListView[] lists)
        {
            float factor = Factor;
            if (factor == 1F) return;
            form.Scale(new SizeF(factor, factor));
            foreach (ListView list in lists)
                foreach (ColumnHeader column in list.Columns)
                    column.Width = (int)Math.Round(column.Width * factor);
        }
    }
}
