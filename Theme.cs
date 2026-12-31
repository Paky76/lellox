using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Security.Principal;
using System.Text;
using System.Windows.Forms;
using System.Windows.Forms.VisualStyles;

namespace Lellox
{
    public static class Theme
    {
        public static Color Bg = Color.FromArgb(244, 246, 250);
        public static Color Panel = Color.White;
        public static Color Header = Color.FromArgb(24, 32, 48);
        public static Color HeaderText = Color.White;
        public static Color Accent = Color.FromArgb(37, 99, 235);
        public static Color AccentDark = Color.FromArgb(29, 78, 216);
        public static Color Danger = Color.FromArgb(220, 38, 38);
        public static Color Warning = Color.FromArgb(217, 119, 6);
        public static Color Ok = Color.FromArgb(22, 163, 74);
        public static Color Text = Color.FromArgb(17, 24, 39);
        public static Color Muted = Color.FromArgb(107, 114, 128);
        public static Color Line = Color.FromArgb(229, 231, 235);
        public static Color RowAlt = Color.FromArgb(249, 250, 252);
        public static Color Selection = Color.FromArgb(219, 234, 254);

        public static Font Ui = new Font("Segoe UI", 9F, FontStyle.Regular);
        public static Font UiBold = new Font("Segoe UI", 9F, FontStyle.Bold);
        public static Font Title = new Font("Segoe UI", 14F, FontStyle.Bold);
        public static Font SubTitle = new Font("Segoe UI", 10F, FontStyle.Bold);
        public static Font Mono = new Font("Consolas", 9F, FontStyle.Regular);
        public static Font Small = new Font("Segoe UI", 8F, FontStyle.Regular);

        public static void StyleForm(Form f)
        {
            f.BackColor = Bg;
            f.Font = Ui;
            f.ForeColor = Text;
            SetDoubleBuffered(f);
        }

        internal static void SetDoubleBuffered(Control c)
        {
            try
            {
                typeof(Control).GetProperty("DoubleBuffered",
                    System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
                    .SetValue(c, true, null);
            }
            catch { }
        }

        public static void StyleButton(Button b, bool primary, bool danger)
        {
            b.FlatStyle = FlatStyle.Flat;
            b.FlatAppearance.BorderSize = 1;
            b.Height = 30;
            b.Font = UiBold;
            b.Cursor = Cursors.Hand;
            b.UseVisualStyleBackColor = false;
            if (danger)
            {
                b.BackColor = Danger;
                b.ForeColor = Color.White;
                b.FlatAppearance.BorderColor = Danger;
                b.FlatAppearance.MouseOverBackColor = Color.FromArgb(185, 28, 28);
                b.FlatAppearance.MouseDownBackColor = Color.FromArgb(153, 27, 27);
            }
            else if (primary)
            {
                b.BackColor = Accent;
                b.ForeColor = Color.White;
                b.FlatAppearance.BorderColor = Accent;
                b.FlatAppearance.MouseOverBackColor = AccentDark;
                b.FlatAppearance.MouseDownBackColor = Color.FromArgb(30, 64, 175);
            }
            else
            {
                b.BackColor = Panel;
                b.ForeColor = Text;
                b.FlatAppearance.BorderColor = Line;
                b.FlatAppearance.MouseOverBackColor = Color.FromArgb(243, 244, 246);
                b.FlatAppearance.MouseDownBackColor = Color.FromArgb(229, 231, 235);
            }
        }

        public static void StyleListView(ListView lv)
        {
            lv.View = View.Details;
            lv.FullRowSelect = true;
            lv.HideSelection = false;
            lv.GridLines = false;
            lv.BorderStyle = BorderStyle.None;
            lv.BackColor = Panel;
            lv.ForeColor = Text;
            lv.Font = Ui;
            lv.OwnerDraw = true;
            lv.DrawColumnHeader += LvDrawColumnHeader;
            lv.DrawItem += LvDrawItem;
            lv.DrawSubItem += LvDrawSubItem;
        }

        private static void LvDrawColumnHeader(object sender, DrawListViewColumnHeaderEventArgs e)
        {
            using (SolidBrush bg = new SolidBrush(Color.FromArgb(243, 244, 246)))
            using (Pen line = new Pen(Line))
            using (SolidBrush fg = new SolidBrush(Color.FromArgb(55, 65, 81)))
            {
                e.Graphics.FillRectangle(bg, e.Bounds);
                e.Graphics.DrawLine(line, e.Bounds.Left, e.Bounds.Bottom - 1, e.Bounds.Right, e.Bounds.Bottom - 1);
                StringFormat sf = new StringFormat();
                sf.LineAlignment = StringAlignment.Center;
                sf.Alignment = StringAlignment.Near;
                sf.FormatFlags = StringFormatFlags.NoWrap;
                sf.Trimming = StringTrimming.EllipsisCharacter;
                Rectangle r = new Rectangle(e.Bounds.X + 8, e.Bounds.Y, e.Bounds.Width - 12, e.Bounds.Height);
                e.Graphics.DrawString(e.Header.Text, UiBold, fg, r, sf);
            }
        }

        private static void LvDrawItem(object sender, DrawListViewItemEventArgs e)
        {
            e.DrawDefault = false;
        }

        private static void LvDrawSubItem(object sender, DrawListViewSubItemEventArgs e)
        {
            ListView lv = (ListView)sender;
            bool selected = e.Item.Selected;
            Color back = selected ? Selection : (e.ItemIndex % 2 == 0 ? Panel : RowAlt);
            using (SolidBrush bg = new SolidBrush(back))
            {
                e.Graphics.FillRectangle(bg, e.Bounds);
            }
            if (selected && e.ColumnIndex == 0)
            {
                using (SolidBrush accent = new SolidBrush(Accent))
                {
                    e.Graphics.FillRectangle(accent, new Rectangle(e.Bounds.Left, e.Bounds.Top, 3, e.Bounds.Height));
                }
            }
            string text = e.SubItem.Text ?? "";
            Color fore = Text;
            if (text == "Attivo" || text == "Running" || text == "Pronto" || text == "OK") fore = Ok;
            else if (text == "Disattivato" || text == "Stopped") fore = Muted;
            else if (text.StartsWith("Errore") || text == "Non riuscito") fore = Danger;
            int left = e.Bounds.X + 8;
            if (e.ColumnIndex == 0 && lv.CheckBoxes)
            {
                Rectangle box = new Rectangle(e.Bounds.X + 6, e.Bounds.Y + (e.Bounds.Height - 14) / 2, 14, 14);
                CheckBoxRenderer.DrawCheckBox(e.Graphics, box.Location, e.Item.Checked ? CheckBoxState.CheckedNormal : CheckBoxState.UncheckedNormal);
                left = box.Right + 6;
            }
            StringFormat sf = new StringFormat();
            sf.LineAlignment = StringAlignment.Center;
            sf.FormatFlags = StringFormatFlags.NoWrap;
            sf.Trimming = StringTrimming.EllipsisCharacter;
            sf.Alignment = StringAlignment.Near;
            Rectangle r = new Rectangle(left, e.Bounds.Y, e.Bounds.Right - left - 4, e.Bounds.Height);
            using (SolidBrush fg = new SolidBrush(fore))
            {
                Font f = e.ColumnIndex == 0 ? UiBold : Ui;
                e.Graphics.DrawString(text, f, fg, r, sf);
            }
        }

        public static void StyleTextBox(TextBox t)
        {
            t.BorderStyle = BorderStyle.FixedSingle;
            t.BackColor = Panel;
            t.ForeColor = Text;
            t.Font = Ui;
        }

        public static void StyleCombo(ComboBox c)
        {
            c.FlatStyle = FlatStyle.Flat;
            c.Font = Ui;
            c.BackColor = Panel;
            c.ForeColor = Text;
        }

        public static Panel MakeCard(string title, string subtitle)
        {
            Panel p = new Panel();
            p.BackColor = Panel;
            p.Padding = new Padding(12);
            p.BorderStyle = BorderStyle.None;
            Label l1 = new Label();
            l1.Text = title;
            l1.Font = SubTitle;
            l1.ForeColor = Text;
            l1.AutoSize = true;
            l1.Location = new Point(12, 10);
            p.Controls.Add(l1);
            if (!string.IsNullOrEmpty(subtitle))
            {
                Label l2 = new Label();
                l2.Text = subtitle;
                l2.Font = Small;
                l2.ForeColor = Muted;
                l2.AutoSize = true;
                l2.Location = new Point(12, 30);
                p.Controls.Add(l2);
            }
            return p;
        }

        public static Label MakeBadge(string text, Color color)
        {
            Label l = new Label();
            l.Text = text;
            l.AutoSize = false;
            l.Height = 22;
            l.Width = 90;
            l.TextAlign = System.Drawing.ContentAlignment.MiddleCenter;
            l.Font = Small;
            l.ForeColor = Color.White;
            l.BackColor = color;
            return l;
        }
    }

    public static class Util
    {
        public static bool IsAdmin()
        {
            try
            {
                WindowsIdentity id = WindowsIdentity.GetCurrent();
                WindowsPrincipal p = new WindowsPrincipal(id);
                return p.IsInRole(WindowsBuiltInRole.Administrator);
            }
            catch { return false; }
        }

        public static string FormatBytes(long bytes)
        {
            if (bytes <= 0) return "0 B";
            string[] u = { "B", "KB", "MB", "GB", "TB" };
            double v = bytes;
            int i = 0;
            while (v >= 1024 && i < u.Length - 1) { v /= 1024; i++; }
            return v.ToString(i == 0 ? "0" : "0.##") + " " + u[i];
        }

        public static string SanitizeFileName(string text)
        {
            if (string.IsNullOrWhiteSpace(text)) return "elemento";
            char[] invalid = Path.GetInvalidFileNameChars();
            StringBuilder sb = new StringBuilder();
            foreach (char c in text.Trim())
            {
                sb.Append(Array.IndexOf(invalid, c) >= 0 ? '_' : c);
                if (sb.Length >= 80) break;
            }
            string res = sb.ToString().Trim().TrimEnd('.');
            return res.Length == 0 ? "elemento" : res;
        }

        public static string Quote(string s)
        {
            if (string.IsNullOrEmpty(s)) return "\"\"";
            return "\"" + s.Replace("\"", "\\\"") + "\"";
        }

        public static string Timestamp()
        {
            return DateTime.Now.ToString("yyyyMMdd-HHmmss");
        }

        public static void Log(string file, string message)
        {
            try
            {
                string dir = Path.GetDirectoryName(file);
                if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir)) Directory.CreateDirectory(dir);
                File.AppendAllText(file, "[" + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "] " + message + Environment.NewLine, new UTF8Encoding(true));
            }
            catch { }
        }

        public static string EscapeCsv(string value)
        {
            if (value == null) return "";
            if (value.IndexOfAny(new char[] { '"', ',', '\n', '\r', ';' }) >= 0)
                return "\"" + value.Replace("\"", "\"\"") + "\"";
            return value;
        }

        public static string HtmlEscape(string value)
        {
            if (value == null) return "";
            return value.Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;").Replace("\"", "&quot;");
        }

        public static string GetDataDir()
        {
            string baseDir = AppDomain.CurrentDomain.BaseDirectory;
            string dir = Path.Combine(baseDir, "data");
            try { if (!Directory.Exists(dir)) Directory.CreateDirectory(dir); } catch { }
            return dir;
        }

        public static string LogFile()
        {
            return Path.Combine(GetDataDir(), "lellox.log");
        }

        public static DialogResult Confirm(IWin32Window owner, string title, string message)
        {
            return MessageBox.Show(owner, message, title, MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2);
        }
    }
}
