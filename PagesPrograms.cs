using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace Lellox
{
    public class ProgramsPage : PageBase
    {
        private TextBox _filter;
        private CheckBox _chkUwp, _chkUpdates, _chkSystem;
        private ListView _list;
        private TextBox _details;
        private Label _countLabel;
        private List<InstalledApp> _view = new List<InstalledApp>();
        private ComboBox _sortCombo;
        private readonly Dictionary<int, string> _sortModes = new Dictionary<int, string>
        {
            { 0, "name" }, { 1, "size" }, { 2, "date" }, { 3, "publisher" }
        };

        public ProgramsPage(MainForm host) : base(host)
        {
            Panel card = MakeCardPanel();

            Panel bar = new Panel();
            bar.Dock = DockStyle.Top;
            bar.Height = 44;
            bar.BackColor = Theme.Panel;
            bar.Padding = new Padding(10, 8, 10, 4);

            Label lbl = new Label();
            lbl.Text = "Cerca:";
            lbl.AutoSize = true;
            lbl.Location = new Point(10, 15);
            bar.Controls.Add(lbl);

            _filter = new TextBox();
            _filter.Width = 240;
            _filter.Location = new Point(58, 11);
            Theme.StyleTextBox(_filter);
            _filter.TextChanged += delegate { ApplyFilter(); };
            bar.Controls.Add(_filter);

            _chkUwp = new CheckBox();
            _chkUwp.Text = "App Store (AppX)";
            _chkUwp.AutoSize = true;
            _chkUwp.Location = new Point(312, 13);
            _chkUwp.Checked = AppState.GetBool("includeUwp", false);
            _chkUwp.CheckedChanged += delegate { Reload(); };
            bar.Controls.Add(_chkUwp);

            _chkUpdates = new CheckBox();
            _chkUpdates.Text = "Mostra aggiornamenti";
            _chkUpdates.AutoSize = true;
            _chkUpdates.Location = new Point(452, 13);
            _chkUpdates.Checked = AppState.GetBool("showUpdates", true);
            _chkUpdates.CheckedChanged += delegate { ApplyFilter(); };
            bar.Controls.Add(_chkUpdates);

            _chkSystem = new CheckBox();
            _chkSystem.Text = "Componenti di sistema";
            _chkSystem.AutoSize = true;
            _chkSystem.Location = new Point(628, 13);
            _chkSystem.Checked = AppState.GetBool("showSystemComponents", false);
            _chkSystem.CheckedChanged += delegate { ApplyFilter(); };
            bar.Controls.Add(_chkSystem);

            Label sortLbl = new Label();
            sortLbl.Text = "Ordina:";
            sortLbl.AutoSize = true;
            sortLbl.Location = new Point(782, 15);
            bar.Controls.Add(sortLbl);

            _sortCombo = new ComboBox();
            _sortCombo.DropDownStyle = ComboBoxStyle.DropDownList;
            _sortCombo.Items.AddRange(new object[] { "Nome", "Dimensione", "Data", "Publisher" });
            _sortCombo.SelectedIndex = 0;
            _sortCombo.Width = 130;
            _sortCombo.Location = new Point(832, 11);
            Theme.StyleCombo(_sortCombo);
            _sortCombo.SelectedIndexChanged += delegate { ApplyFilter(); };
            bar.Controls.Add(_sortCombo);

            _countLabel = new Label();
            _countLabel.AutoSize = true;
            _countLabel.ForeColor = Theme.Muted;
            _countLabel.Location = new Point(980, 15);
            bar.Controls.Add(_countLabel);

            FlowLayoutPanel actions = MakeButtonBar();
            actions.BackColor = Theme.Panel;
            AddButton(actions, "Aggiorna", delegate { Reload(); }, true, false);
            AddButton(actions, "Disinstalla", OnUninstall, false, true);
            AddButton(actions, "Analizza residui", OnLeftovers, false, false);
            AddButton(actions, "Backup chiave", OnBackup, false, false);
            AddButton(actions, "Apri cartella", OnOpenFolder, false, false);
            AddButton(actions, "Copia dettagli", OnCopyDetails, false, false);
            AddButton(actions, "Esporta CSV", OnCsv, false, false);
            AddButton(actions, "Esporta HTML", OnHtml, false, false);
            AddButton(actions, "Esporta JSON", OnJson, false, false);

            _list = new ListView();
            _list.Dock = DockStyle.Fill;
            Theme.StyleListView(_list);
            _list.Columns.Add("Nome", 260);
            _list.Columns.Add("Versione", 100);
            _list.Columns.Add("Publisher", 170);
            _list.Columns.Add("Arch.", 55);
            _list.Columns.Add("Tipo", 85);
            _list.Columns.Add("Data", 85);
            _list.Columns.Add("Dimensione", 85);
            _list.Columns.Add("Origine", 150);
            _list.SelectedIndexChanged += delegate { ShowDetails(); };
            _list.DoubleClick += delegate { OnLeftovers(null, null); };
            _list.KeyDown += ListKeyDown;

            ContextMenuStrip menu = new ContextMenuStrip();
            menu.Items.Add("Disinstalla", null, OnUninstall);
            menu.Items.Add("Analizza residui", null, OnLeftovers);
            menu.Items.Add("Backup chiave di Registro", null, OnBackup);
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add("Apri cartella di installazione", null, OnOpenFolder);
            menu.Items.Add("Apri posizione eseguibile", null, OnOpenExe);
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add("Copia dettagli", null, OnCopyDetails);
            menu.Items.Add("Copia comando di disinstallazione", null, OnCopyCommand);
            _list.ContextMenuStrip = menu;

            _details = new TextBox();
            _details.Dock = DockStyle.Bottom;
            _details.Height = 150;
            _details.Multiline = true;
            _details.ReadOnly = true;
            _details.ScrollBars = ScrollBars.Vertical;
            _details.BackColor = Color.FromArgb(250, 251, 252);
            _details.BorderStyle = BorderStyle.None;
            _details.Font = Theme.Mono;
            _details.ForeColor = Theme.Text;

            card.Controls.Add(_list);
            card.Controls.Add(_details);
            card.Controls.Add(actions);
            card.Controls.Add(bar);
            Controls.Add(card);
        }

        public override string Title { get { return "Programmi installati"; } }
        public override string Subtitle { get { return "Inventario da Registro (HKLM/HKCU, 32/64-bit) e app Microsoft Store, con disinstallazione, residui, backup ed export."; } }

        public override void OnShown()
        {
            if (AppState.LoadedAt == DateTime.MinValue) Reload();
            else ApplyFilter();
        }

        private void ListKeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.F5) { Reload(); e.Handled = true; }
            else if (e.KeyCode == Keys.Delete && e.Control) { OnUninstall(null, null); e.Handled = true; }
            else if (e.KeyCode == Keys.F && e.Control) { _filter.Focus(); e.Handled = true; }
        }

        private void Reload()
        {
            Host.SetBusy(true);
            Host.SetStatus("Lettura dei programmi installati...");
            try
            {
                AppState.Load(_chkUwp.Checked);
                ApplyFilter();
                Host.SetStatus("Caricati " + AppState.Apps.Count + " programmi.");
            }
            catch (Exception ex)
            {
                Err("Errore durante la lettura: " + ex.Message);
            }
            finally
            {
                Host.SetBusy(false);
            }
        }

        private void ApplyFilter()
        {
            List<InstalledApp> apps = AppState.Filter(_filter.Text);
            if (!_chkUpdates.Checked) apps = apps.Where(a => !a.IsUpdate).ToList();
            if (!_chkSystem.Checked) apps = apps.Where(a => !a.SystemComponent).ToList();

            string mode = _sortModes.ContainsKey(_sortCombo.SelectedIndex) ? _sortModes[_sortCombo.SelectedIndex] : "name";
            switch (mode)
            {
                case "size": apps = apps.OrderByDescending(a => a.EstimatedSizeKB).ThenBy(a => a.Name, StringComparer.OrdinalIgnoreCase).ToList(); break;
                case "date": apps = apps.OrderByDescending(a => a.InstallDate).ThenBy(a => a.Name, StringComparer.OrdinalIgnoreCase).ToList(); break;
                case "publisher": apps = apps.OrderBy(a => a.Publisher, StringComparer.OrdinalIgnoreCase).ThenBy(a => a.Name, StringComparer.OrdinalIgnoreCase).ToList(); break;
                default: apps = apps.OrderBy(a => a.Name, StringComparer.OrdinalIgnoreCase).ToList(); break;
            }

            _view = apps;
            _list.BeginUpdate();
            _list.Items.Clear();
            foreach (InstalledApp a in apps)
            {
                ListViewItem it = new ListViewItem(a.Name ?? "");
                it.SubItems.Add(a.Version ?? "");
                it.SubItems.Add(a.Publisher ?? "");
                it.SubItems.Add(a.Architecture ?? "");
                it.SubItems.Add(a.IsUpdate ? "Aggiornamento" : (a.AppType ?? ""));
                it.SubItems.Add(a.InstallDate ?? "");
                it.SubItems.Add(a.SizeDisplay ?? "");
                it.SubItems.Add(a.SourceDisplay ?? "");
                it.Tag = a;
                _list.Items.Add(it);
            }
            _list.EndUpdate();
            _details.Clear();
            _countLabel.Text = apps.Count + " di " + AppState.Apps.Count;
            if (_list.Items.Count > 0) _list.Items[0].Selected = true;
        }

        private InstalledApp Selected()
        {
            if (_list.SelectedItems.Count == 0) return null;
            return _list.SelectedItems[0].Tag as InstalledApp;
        }

        private void ShowDetails()
        {
            InstalledApp a = Selected();
            if (a == null) { _details.Clear(); return; }
            System.Text.StringBuilder sb = new System.Text.StringBuilder();
            sb.AppendLine("Nome:               " + a.Name);
            sb.AppendLine("Versione:           " + a.Version);
            sb.AppendLine("Publisher:          " + a.Publisher);
            sb.AppendLine("Architettura:       " + a.Architecture + "   Tipo: " + (a.IsUpdate ? "Aggiornamento" : a.AppType));
            sb.AppendLine("Data installazione: " + a.InstallDate);
            sb.AppendLine("Dimensione stimata: " + (a.SizeDisplay.Length > 0 ? a.SizeDisplay : "n/d"));
            sb.AppendLine("InstallLocation:    " + a.InstallLocation);
            sb.AppendLine("UninstallString:    " + a.UninstallDisplay);
            sb.AppendLine("QuietUninstall:     " + a.QuietUninstallString);
            sb.AppendLine("Origine:            " + a.SourceDisplay);
            sb.AppendLine("Chiave:             " + a.RegistryPath);
            if (a.SystemComponent) sb.AppendLine("Componente di sistema: si");
            _details.Text = sb.ToString();
        }

        private void OnUninstall(object sender, EventArgs e)
        {
            InstalledApp a = Selected();
            if (a == null) { Info("Selezionare un programma."); return; }
            string cmd = a.AppType == "App Store"
                ? "Remove-AppxPackage -Package \"" + a.PackageFullName + "\""
                : RegistryTools.GetUninstallCommand(a);
            if (cmd.Length == 0) { Warn("Nessun comando di disinstallazione disponibile per questo programma."); return; }
            if (!Ask("Avviare la disinstallazione di:\r\n\r\n" + a.Name + " " + a.Version + "\r\n\r\nComando:\r\n" + cmd + "\r\n\r\nContinuare?")) return;
            string result;
            bool ok = RegistryTools.LaunchUninstall(a, out result);
            if (ok) Info(result); else Err(result);
        }

        private void OnLeftovers(object sender, EventArgs e)
        {
            InstalledApp a = Selected();
            if (a == null) { Info("Selezionare un programma."); return; }
            if (a.AppType == "App Store") { Info("La scansione dei residui non e disponibile per i pacchetti AppX."); return; }
            if (RegistryTools.IsStillInstalled(a))
            {
                Info("Il programma \"" + a.Name + "\" risulta ancora installato.\r\n\r\n" +
                     "I residui possono essere analizzati dopo la disinstallazione: finche il programma e installato, " +
                     "la sua cartella, i suoi dati e la sua voce nel Registro non sono residui.\r\n\r\n" +
                     "Per procedere: premere Disinstalla, completare la rimozione e poi scegliere di nuovo Analizza residui.");
                return;
            }
            Host.SetBusy(true);
            Host.SetStatus("Analisi dei residui di " + a.Name + "...");
            List<LeftoverItem> items;
            try
            {
                items = FileTools.Merge(RegistryTools.FindLeftovers(a), FileTools.FindFileLeftovers(a));
            }
            catch (Exception ex)
            {
                Host.SetBusy(false);
                Err("Errore durante l'analisi: " + ex.Message);
                return;
            }
            Host.SetBusy(false);
            Host.SetStatus("Analisi completata: " + items.Count + " elementi.");
            using (LeftoverForm f = new LeftoverForm(a, items))
            {
                f.ShowDialog(this);
            }
        }

        private void OnBackup(object sender, EventArgs e)
        {
            InstalledApp a = Selected();
            if (a == null) { Info("Selezionare un programma."); return; }
            if (string.IsNullOrEmpty(a.HiveName) || string.IsNullOrEmpty(a.RegistrySubKey))
            {
                Info("Voce di Registro non disponibile per questo elemento.");
                return;
            }
            using (SaveFileDialog dlg = new SaveFileDialog())
            {
                dlg.Filter = "File Registro (*.reg)|*.reg";
                dlg.FileName = Util.SanitizeFileName(a.Name) + ".reg";
                dlg.InitialDirectory = Path.Combine(Util.GetDataDir(), "backups");
                if (dlg.ShowDialog(this) != DialogResult.OK) return;
                string msg;
                bool ok = RegistryTools.BackupRegistryKey(a.HiveName, a.RegistrySubKey, a.RegistryViewBits, dlg.FileName, out msg);
                if (ok) Info(msg); else Err(msg);
            }
        }

        private void OnOpenFolder(object sender, EventArgs e)
        {
            InstalledApp a = Selected();
            if (a == null) return;
            string dir = (a.InstallLocation ?? "").Trim().Trim('"');
            if (dir.Length == 0 || !Directory.Exists(dir)) { Warn("Cartella di installazione non disponibile."); return; }
            string msg;
            ProcessTools.OpenFolder(dir, out msg);
        }

        private void OnOpenExe(object sender, EventArgs e)
        {
            InstalledApp a = Selected();
            if (a == null) return;
            string exe = RegistryTools.ExtractExePath(a.UninstallString);
            string msg;
            if (!ProcessTools.OpenFileLocation(exe, out msg)) Warn(msg);
        }

        private void OnCopyDetails(object sender, EventArgs e)
        {
            if (_details.TextLength == 0) return;
            Clipboard.SetText(_details.Text);
            Host.SetStatus("Dettagli copiati negli appunti.");
        }

        private void OnCopyCommand(object sender, EventArgs e)
        {
            InstalledApp a = Selected();
            if (a == null) return;
            Clipboard.SetText(a.UninstallDisplay ?? "");
            Host.SetStatus("Comando copiato negli appunti.");
        }

        private void OnCsv(object sender, EventArgs e) { Export("csv"); }
        private void OnHtml(object sender, EventArgs e) { Export("html"); }
        private void OnJson(object sender, EventArgs e) { Export("json"); }

        private void Export(string kind)
        {
            if (_view.Count == 0) { Info("Nessun elemento da esportare."); return; }
            using (SaveFileDialog dlg = new SaveFileDialog())
            {
                if (kind == "csv") { dlg.Filter = "CSV (*.csv)|*.csv"; dlg.FileName = "programmi_installati.csv"; }
                else if (kind == "html") { dlg.Filter = "Report HTML (*.html)|*.html"; dlg.FileName = "programmi_installati.html"; }
                else { dlg.Filter = "JSON (*.json)|*.json"; dlg.FileName = "programmi_installati.json"; }
                if (dlg.ShowDialog(this) != DialogResult.OK) return;
                try
                {
                    if (kind == "csv") RegistryTools.ExportCsv(_view, dlg.FileName);
                    else if (kind == "html") RegistryTools.ExportHtml(_view, dlg.FileName);
                    else RegistryTools.ExportJson(_view, dlg.FileName);
                    Info("Esportate " + _view.Count + " voci in:\r\n" + dlg.FileName);
                }
                catch (Exception ex) { Err("Errore di esportazione: " + ex.Message); }
            }
        }
    }
}
