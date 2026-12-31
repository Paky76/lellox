using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace Lellox
{
    public abstract class PageBase : Panel
    {
        protected MainForm Host;

        protected PageBase(MainForm host)
        {
            Host = host;
            Dock = DockStyle.Fill;
            BackColor = Theme.Bg;
            Padding = new Padding(16);
            Theme.SetDoubleBuffered(this);
        }

        public virtual string Title { get { return "Pagina"; } }
        public virtual string Subtitle { get { return ""; } }
        public virtual void OnShown() { }
        public virtual void OnHidden() { }

        protected Label MakeHeader(string text)
        {
            Label l = new Label();
            l.Text = text;
            l.Font = Theme.SubTitle;
            l.AutoSize = true;
            l.ForeColor = Theme.Text;
            return l;
        }

        protected Panel MakeToolbar(int height)
        {
            Panel p = new Panel();
            p.Dock = DockStyle.Top;
            p.Height = height;
            p.BackColor = Theme.Bg;
            p.Padding = new Padding(0, 0, 0, 8);
            return p;
        }

        protected Panel MakeCardPanel()
        {
            Panel p = new Panel();
            p.Dock = DockStyle.Fill;
            p.BackColor = Theme.Panel;
            p.Padding = new Padding(1);
            return p;
        }

        protected Button AddButton(Control parent, string text, EventHandler click, bool primary, bool danger)
        {
            Button b = new Button();
            b.Text = text;
            b.AutoSize = true;
            b.Padding = new Padding(10, 4, 10, 4);
            b.Margin = new Padding(0, 0, 8, 4);
            Theme.StyleButton(b, primary, danger);
            b.Click += click;
            FlowLayoutPanel fl = parent as FlowLayoutPanel;
            if (fl != null) fl.Controls.Add(b);
            else
            {
                b.Location = new Point(parent.Controls.Count * 110, 4);
                parent.Controls.Add(b);
            }
            return b;
        }

        protected FlowLayoutPanel MakeButtonBar()
        {
            FlowLayoutPanel fl = new FlowLayoutPanel();
            fl.Dock = DockStyle.Top;
            fl.AutoSize = true;
            fl.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            fl.WrapContents = true;
            fl.BackColor = Theme.Bg;
            fl.Padding = new Padding(0, 0, 0, 6);
            return fl;
        }

        protected void Info(string message)
        {
            MessageBox.Show(this, message, Host.Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        protected void Warn(string message)
        {
            MessageBox.Show(this, message, Host.Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }

        protected void Err(string message)
        {
            MessageBox.Show(this, message, Host.Text, MessageBoxButtons.OK, MessageBoxIcon.Error);
        }

        protected bool Ask(string message)
        {
            return Util.Confirm(this, Host.Text, message) == DialogResult.Yes;
        }
    }

    public class MainForm : Form
    {
        private Panel _sidebar;
        private Panel _contentHost;
        private Panel _header;
        private Label _lblTitle;
        private Label _lblSubtitle;
        private Label _lblAdmin;
        private ToolStripStatusLabel _status;
        private ToolStripProgressBar _progress;
        private List<Button> _navButtons = new List<Button>();
        private Dictionary<string, PageBase> _pages = new Dictionary<string, PageBase>();
        private Dictionary<string, Button> _navMap = new Dictionary<string, Button>();
        private string _currentKey;

        public MainForm()
        {
            Text = "Uninstaller Lellox V1.0";
            Width = 1280;
            Height = 800;
            MinimumSize = new Size(1080, 700);
            StartPosition = FormStartPosition.CenterScreen;
            Theme.StyleForm(this);
            try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }

            _sidebar = BuildSidebar();
            _header = BuildHeader();

            _contentHost = new Panel();
            _contentHost.Dock = DockStyle.Fill;
            _contentHost.BackColor = Theme.Bg;

            StatusStrip statusStrip = new StatusStrip();
            _status = new ToolStripStatusLabel();
            _status.Text = "Pronto.";
            _status.Spring = true;
            _status.TextAlign = ContentAlignment.MiddleLeft;
            _progress = new ToolStripProgressBar();
            _progress.Visible = false;
            _progress.Style = ProgressBarStyle.Marquee;
            _progress.Width = 160;
            ToolStripStatusLabel version = new ToolStripStatusLabel();
            version.Text = "v1.0";
            version.ForeColor = Theme.Muted;
            statusStrip.Items.Add(_status);
            statusStrip.Items.Add(_progress);
            statusStrip.Items.Add(version);

            Panel right = new Panel();
            right.Dock = DockStyle.Fill;
            right.BackColor = Theme.Bg;
            right.Controls.Add(_contentHost);
            right.Controls.Add(_header);

            Controls.Add(right);
            Controls.Add(_sidebar);
            Controls.Add(statusStrip);

            RegisterPage("programmi", new ProgramsPage(this));
            RegisterPage("residui", new LeftoversPage(this));
            RegisterPage("startup", new StartupPage(this));
            RegisterPage("servizi", new ServicesPage(this));
            RegisterPage("attivita", new TasksPage(this));
            RegisterPage("processi", new ProcessesPage(this));
            RegisterPage("pulizia", new CleanerPage(this));
            RegisterPage("strumenti", new ToolsPage(this));
            RegisterPage("snapshot", new SnapshotPage(this));
            RegisterPage("backup", new BackupsPage(this));
            RegisterPage("impostazioni", new SettingsPage(this));
            RegisterPage("documentazione", new DocumentationPage(this));

            ShowPage("programmi");

            FormClosing += MainForm_FormClosing;
        }

        private void MainForm_FormClosing(object sender, FormClosingEventArgs e)
        {
            if (_pages.ContainsKey(_currentKey)) _pages[_currentKey].OnHidden();
        }

        private Panel BuildSidebar()
        {
            Panel side = new Panel();
            side.Dock = DockStyle.Left;
            side.Width = 230;
            side.BackColor = Theme.Header;

            Panel brand = new Panel();
            brand.Dock = DockStyle.Top;
            brand.Height = 76;
            brand.BackColor = Theme.Header;

            Label logo = new Label();
            logo.Text = "LELLOX";
            logo.Font = new Font("Segoe UI", 16F, FontStyle.Bold);
            logo.ForeColor = Color.White;
            logo.AutoSize = true;
            logo.Location = new Point(20, 16);
            brand.Controls.Add(logo);

            Label tag = new Label();
            tag.Text = "Uninstaller V1.0";
            tag.Font = Theme.Small;
            tag.ForeColor = Color.FromArgb(148, 163, 184);
            tag.AutoSize = true;
            tag.Location = new Point(21, 46);
            brand.Controls.Add(tag);

            side.Controls.Add(brand);

            Panel nav = new Panel();
            nav.Dock = DockStyle.Fill;
            nav.BackColor = Theme.Header;
            nav.Padding = new Padding(0, 6, 0, 6);
            nav.AutoScroll = false;
            Theme.SetDoubleBuffered(nav);

            int y = 6;
            y = AddNavSection(nav, "GESTIONE", y);
            y = AddNavButton(nav, "programmi", "Programmi installati", y);
            y = AddNavButton(nav, "residui", "Residui di sistema", y);
            y = AddNavButton(nav, "startup", "Avvio automatico", y);
            y = AddNavButton(nav, "servizi", "Servizi", y);
            y = AddNavButton(nav, "attivita", "Attivita pianificate", y);
            y = AddNavButton(nav, "processi", "Processi", y);
            y = AddNavSection(nav, "OTTIMIZZAZIONE", y);
            y = AddNavButton(nav, "pulizia", "Pulizia spazio", y);
            y = AddNavButton(nav, "strumenti", "Strumenti file", y);
            y = AddNavSection(nav, "SICUREZZA", y);
            y = AddNavButton(nav, "snapshot", "Snapshot e confronto", y);
            y = AddNavButton(nav, "backup", "Backup e ripristino", y);
            y = AddNavSection(nav, "SISTEMA", y);
            y = AddNavButton(nav, "impostazioni", "Impostazioni", y);

            side.Controls.Add(nav);
            // il pannello Fill deve essere ancorato dopo intestazione e footer,
            // altrimenti finisce sotto il brand e perde le prime voci
            side.Controls.SetChildIndex(nav, 0);

            Panel footer = new Panel();
            footer.Dock = DockStyle.Bottom;
            footer.Height = 78;
            footer.BackColor = Theme.Header;
            footer.Padding = new Padding(0, 4, 0, 0);

            Button docButton = new Button();
            docButton.Text = "Documentazione";
            docButton.TextAlign = ContentAlignment.MiddleLeft;
            docButton.FlatStyle = FlatStyle.Flat;
            docButton.FlatAppearance.BorderSize = 0;
            docButton.ForeColor = Color.FromArgb(203, 213, 225);
            docButton.BackColor = Theme.Header;
            docButton.Font = Theme.Ui;
            docButton.Dock = DockStyle.Top;
            docButton.Height = 30;
            docButton.Cursor = Cursors.Hand;
            docButton.Padding = new Padding(14, 0, 0, 0);
            docButton.Click += delegate { ShowPage("documentazione"); };
            _navMap["documentazione"] = docButton;

            Panel footerLine = new Panel();
            footerLine.Dock = DockStyle.Top;
            footerLine.Height = 9;
            footerLine.BackColor = Theme.Header;

            _lblAdmin = new Label();
            _lblAdmin.Dock = DockStyle.Fill;
            _lblAdmin.ForeColor = Util.IsAdmin() ? Color.FromArgb(134, 239, 172) : Color.FromArgb(252, 211, 77);
            _lblAdmin.TextAlign = ContentAlignment.MiddleLeft;
            _lblAdmin.Padding = new Padding(20, 0, 0, 0);
            _lblAdmin.Font = Theme.Small;
            _lblAdmin.Text = Util.IsAdmin() ? "Privilegi: amministratore" : "Privilegi: utente standard";
            footer.Controls.Add(_lblAdmin);
            footer.Controls.Add(footerLine);
            footer.Controls.Add(docButton);
            side.Controls.Add(footer);

            return side;
        }

        private int AddNavSection(Panel nav, string title, int y)
        {
            Label l = new Label();
            l.Text = title;
            l.Font = new Font("Segoe UI", 7.5F, FontStyle.Bold);
            l.ForeColor = Color.FromArgb(100, 116, 139);
            l.AutoSize = true;
            l.Location = new Point(22, y + 8);
            nav.Controls.Add(l);
            return y + 26;
        }

        private int AddNavButton(Panel nav, string key, string text, int y)
        {
            Button b = new Button();
            b.Text = text;
            b.TextAlign = ContentAlignment.MiddleLeft;
            b.FlatStyle = FlatStyle.Flat;
            b.FlatAppearance.BorderSize = 0;
            b.ForeColor = Color.FromArgb(203, 213, 225);
            b.BackColor = Theme.Header;
            b.Font = Theme.Ui;
            b.Width = nav.Width - 16;
            b.Height = 30;
            b.Location = new Point(8, y);
            b.Cursor = Cursors.Hand;
            b.Padding = new Padding(14, 0, 0, 0);
            b.Click += delegate { ShowPage(key); };
            nav.Controls.Add(b);
            _navButtons.Add(b);
            _navMap[key] = b;
            return y + 32;
        }

        private Panel BuildHeader()
        {
            Panel h = new Panel();
            h.Dock = DockStyle.Top;
            h.Height = 62;
            h.BackColor = Theme.Panel;
            h.Padding = new Padding(20, 10, 20, 10);

            _lblTitle = new Label();
            _lblTitle.Font = Theme.Title;
            _lblTitle.ForeColor = Theme.Text;
            _lblTitle.AutoSize = true;
            _lblTitle.Location = new Point(20, 8);
            h.Controls.Add(_lblTitle);

            _lblSubtitle = new Label();
            _lblSubtitle.Font = Theme.Small;
            _lblSubtitle.ForeColor = Theme.Muted;
            _lblSubtitle.AutoSize = true;
            _lblSubtitle.Location = new Point(21, 36);
            h.Controls.Add(_lblSubtitle);

            Panel line = new Panel();
            line.Dock = DockStyle.Bottom;
            line.Height = 1;
            line.BackColor = Theme.Line;
            h.Controls.Add(line);

            return h;
        }

        private void RegisterPage(string key, PageBase page)
        {
            page.Visible = false;
            _pages[key] = page;
            _contentHost.Controls.Add(page);
        }

        public void ShowPage(string key)
        {
            if (_currentKey == key) return;
            if (_currentKey != null && _pages.ContainsKey(_currentKey))
            {
                _pages[_currentKey].OnHidden();
                _pages[_currentKey].Visible = false;
            }
            _currentKey = key;
            PageBase p = _pages[key];
            _lblTitle.Text = p.Title;
            _lblSubtitle.Text = p.Subtitle;
            p.Visible = true;
            p.BringToFront();
            p.OnShown();
            foreach (KeyValuePair<string, Button> kv in _navMap)
            {
                bool sel = kv.Key == key;
                kv.Value.BackColor = sel ? Color.FromArgb(30, 41, 59) : Theme.Header;
                kv.Value.ForeColor = sel ? Color.White : Color.FromArgb(203, 213, 225);
                kv.Value.Font = sel ? Theme.UiBold : Theme.Ui;
            }
        }

        public void SetStatus(string text)
        {
            _status.Text = text ?? "";
            Application.DoEvents();
        }

        public void SetBusy(bool busy)
        {
            _progress.Visible = busy;
            Cursor = busy ? Cursors.WaitCursor : Cursors.Default;
            Application.DoEvents();
        }

        public void RefreshCurrent()
        {
            if (_currentKey != null && _pages.ContainsKey(_currentKey)) _pages[_currentKey].OnShown();
        }

        [STAThread]
        public static int Main(string[] args)
        {
            if (args != null && args.Length > 0 && (args[0] == "--cli" || args[0] == "-cli"))
            {
                return CliProgram.Run(args);
            }
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.ThreadException += delegate (object s, System.Threading.ThreadExceptionEventArgs e)
            {
                try
                {
                    Util.Log(Util.LogFile(), "Errore UI: " + e.Exception);
                    MessageBox.Show("Si e verificato un errore:\r\n\r\n" + e.Exception.Message,
                        "Uninstaller Lellox", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
                catch { }
            };
            Application.Run(new MainForm());
            return 0;
        }
    }
}
