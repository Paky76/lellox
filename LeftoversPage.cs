using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace Lellox
{
    // Pagina "Residui di sistema": analisi generica dei residui senza selezionare un programma.
    public class LeftoversPage : PageBase
    {
        private ListView _list;
        private Label _info;
        private BackgroundWorker _worker;
        private bool _started;

        public LeftoversPage(MainForm host) : base(host)
        {
            Panel card = MakeCardPanel();

            FlowLayoutPanel actions = MakeButtonBar();
            actions.BackColor = Theme.Panel;
            AddButton(actions, "Analizza residui", OnScan, true, false);
            AddButton(actions, "Interrompi", OnCancel, false, false);
            AddButton(actions, "Seleziona tutto", delegate { SetAll(true); }, false, false);
            AddButton(actions, "Deseleziona", delegate { SetAll(false); }, false, false);
            AddButton(actions, "Solo Registro", delegate { SetOnly(true); }, false, false);
            AddButton(actions, "Solo file/cartelle", delegate { SetOnly(false); }, false, false);
            AddButton(actions, "Backup chiavi selezionate", OnBackup, false, false);
            AddButton(actions, "Apri percorso", OnOpen, false, false);
            AddButton(actions, "Elimina selezionati", OnDelete, false, true);

            Panel info = new Panel();
            info.Dock = DockStyle.Top;
            info.Height = 46;
            info.BackColor = Theme.Panel;
            info.Padding = new Padding(12, 6, 12, 6);
            _info = new Label();
            _info.Dock = DockStyle.Fill;
            _info.ForeColor = Theme.Muted;
            _info.Text = "Premere Analizza residui per cercare residui di programmi non piu installati. Le voci trovate sono possibili residui: verificarle prima di eliminare.";
            _info.Font = Theme.Small;
            info.Controls.Add(_info);

            _list = new ListView();
            _list.Dock = DockStyle.Fill;
            Theme.StyleListView(_list);
            _list.CheckBoxes = true;
            _list.Columns.Add("Tipo", 130);
            _list.Columns.Add("Percorso", 420);
            _list.Columns.Add("Dettagli", 340);
            _list.Columns.Add("Dimensione", 85);
            _list.Resize += delegate { FitColumns(); };
            _list.DoubleClick += delegate { OnOpen(null, null); };

            card.Controls.Add(_list);
            card.Controls.Add(info);
            card.Controls.Add(actions);
            Controls.Add(card);

            _worker = new BackgroundWorker();
            _worker.WorkerSupportsCancellation = true;
            _worker.DoWork += delegate (object s, DoWorkEventArgs e) { e.Result = LeftoverScanner.ScanGeneric(_worker); };
            _worker.RunWorkerCompleted += OnScanCompleted;
        }

        private void FitColumns()
        {
            if (_list.Columns.Count < 4) return;
            int fixedW = _list.Columns[0].Width + _list.Columns[3].Width;
            int rest = _list.ClientSize.Width - fixedW - 4;
            if (rest < 300) rest = 300;
            _list.Columns[1].Width = (int)(rest * 0.58);
            _list.Columns[2].Width = rest - _list.Columns[1].Width;
        }

        public override string Title { get { return "Residui di sistema"; } }
        public override string Subtitle { get { return "Analisi generica dei residui di programmi non piu installati: voci di disinstallazione orfane, collegamenti interrotti, cartelle e chiavi rimaste senza programma."; } }

        public override void OnShown()
        {
            if (!_started && !_worker.IsBusy)
            {
                _started = true;
                Application.DoEvents();
                OnScan(null, null);
            }
        }

        public override void OnHidden() { if (_worker.IsBusy) _worker.CancelAsync(); }

        private void OnScan(object sender, EventArgs e)
        {
            if (_worker.IsBusy) return;
            _started = true;
            _list.Items.Clear();
            _info.Text = "Scansione residui in corso...";
            Host.SetBusy(true);
            Host.SetStatus("Scansione generica dei residui in corso...");
            _worker.RunWorkerAsync();
        }

        private void OnCancel(object sender, EventArgs e)
        {
            if (_worker.IsBusy) _worker.CancelAsync();
        }

        private void OnScanCompleted(object sender, RunWorkerCompletedEventArgs e)
        {
            Host.SetBusy(false);
            if (e.Cancelled)
            {
                _info.Text = "Scansione interrotta.";
                Host.SetStatus("Scansione residui interrotta.");
                return;
            }
            if (e.Error != null)
            {
                _info.Text = "Errore: " + e.Error.Message;
                Host.SetStatus("Errore durante la scansione.");
                return;
            }
            List<LeftoverItem> items = (List<LeftoverItem>)e.Result;
            _list.BeginUpdate();
            _list.Items.Clear();
            foreach (LeftoverItem i in items)
            {
                ListViewItem it = new ListViewItem(i.Kind ?? "");
                it.SubItems.Add(i.Path ?? "");
                it.SubItems.Add(i.Details ?? "");
                it.SubItems.Add(i.SizeDisplay ?? "");
                it.Tag = i;
                it.Checked = false;
                _list.Items.Add(it);
            }
            _list.EndUpdate();
            long total = items.Sum(i => i.SizeBytes);
            int reg = items.Count(i => i.IsRegistry);
            int other = items.Count - reg;
            _info.Text = "Trovati " + items.Count + " possibili residui: " + reg + " chiavi di Registro, " + other +
                         " file/cartelle. Spazio occupato: " + Util.FormatBytes(total) +
                         ".  Le voci sono possibili residui: verificarle prima di eliminare.";
            Host.SetStatus("Scansione residui completata: " + items.Count + " possibili residui.");
            if (items.Count == 0) _info.Text += "  Nessun residuo evidente trovato.";
        }

        private void SetAll(bool value)
        {
            foreach (ListViewItem it in _list.Items) it.Checked = value;
        }

        private void SetOnly(bool registry)
        {
            foreach (ListViewItem it in _list.Items)
            {
                LeftoverItem li = it.Tag as LeftoverItem;
                it.Checked = li != null && li.IsRegistry == registry;
            }
        }

        private List<LeftoverItem> GetChecked()
        {
            return _list.Items.Cast<ListViewItem>()
                .Where(i => i.Checked)
                .Select(i => i.Tag as LeftoverItem)
                .Where(i => i != null).ToList();
        }

        private void OnOpen(object sender, EventArgs e)
        {
            LeftoverItem first = _list.SelectedItems.Count > 0 ? _list.SelectedItems[0].Tag as LeftoverItem : null;
            if (first == null) first = GetChecked().FirstOrDefault();
            if (first == null) { Info("Selezionare un elemento."); return; }
            if (first.IsRegistry)
            {
                Info("Le chiavi di Registro non hanno un percorso esplorabile.\r\n\r\n" + first.Path + "\r\n\r\n" + first.Details);
                return;
            }
            string msg;
            if (first.IsDirectory) ProcessTools.OpenFolder(first.Path, out msg);
            else if (!ProcessTools.OpenFileLocation(first.Path, out msg)) Warn(msg);
        }

        private void OnBackup(object sender, EventArgs e)
        {
            List<LeftoverItem> sel = GetChecked().Where(i => i.IsRegistry).ToList();
            if (sel.Count == 0) { Info("Nessuna chiave di Registro selezionata."); return; }
            using (FolderBrowserDialog dlg = new FolderBrowserDialog())
            {
                dlg.Description = "Cartella di destinazione per i backup .reg";
                dlg.SelectedPath = Path.Combine(Util.GetDataDir(), "backups");
                if (dlg.ShowDialog(this) != DialogResult.OK) return;
                int okCount = 0;
                List<string> errors = new List<string>();
                foreach (LeftoverItem i in sel)
                {
                    string file = Path.Combine(dlg.SelectedPath,
                        Util.SanitizeFileName(i.HiveName + "_" + i.RegistrySubKey.Replace('\\', '_')) + "_" + i.RegistryViewBits + ".reg");
                    string msg;
                    if (RegistryTools.BackupRegistryKey(i.HiveName, i.RegistrySubKey, i.RegistryViewBits, file, out msg)) okCount++;
                    else errors.Add(msg);
                }
                System.Text.StringBuilder sb = new System.Text.StringBuilder();
                sb.AppendLine("Backup creati: " + okCount + " su " + sel.Count);
                foreach (string err in errors.Take(10)) sb.AppendLine(err);
                MessageBox.Show(this, sb.ToString(), Host.Text, MessageBoxButtons.OK, errors.Count == 0 ? MessageBoxIcon.Information : MessageBoxIcon.Warning);
            }
        }

        private void OnDelete(object sender, EventArgs e)
        {
            List<LeftoverItem> sel = GetChecked();
            if (sel.Count == 0) { Info("Nessun elemento selezionato."); return; }
            int reg = sel.Count(i => i.IsRegistry);
            int files = sel.Count - reg;
            string msg = "Verranno eliminati " + sel.Count + " elementi:\r\n\r\n" +
                "- " + reg + " chiavi di Registro (eliminazione definitiva)\r\n" +
                "- " + files + " file/cartelle (spostati nel Cestino)\r\n\r\n" +
                "L'operazione non e reversibile per le chiavi di Registro.\r\nContinuare?";
            if (MessageBox.Show(this, msg, Host.Text, MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) != DialogResult.Yes) return;
            if (MessageBox.Show(this, "Conferma definitiva: eliminare gli elementi selezionati?", Host.Text, MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) != DialogResult.Yes) return;

            string report; int deleted, failed;
            FileTools.DeleteLeftovers(sel, out report, out deleted, out failed);
            Util.Log(Util.LogFile(), "Residui di sistema eliminati: " + deleted + " ok, " + failed + " errori");
            MessageBox.Show(this, report, Host.Text, MessageBoxButtons.OK, failed == 0 ? MessageBoxIcon.Information : MessageBoxIcon.Warning);
            OnScan(null, null);
        }
    }
}
