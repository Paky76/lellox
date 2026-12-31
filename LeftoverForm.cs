using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace Lellox
{
    public class LeftoverForm : Form
    {
        private InstalledApp _app;
        private List<LeftoverItem> _items;
        private ListView _list;
        private Label _summary;

        public LeftoverForm(InstalledApp app, List<LeftoverItem> items)
        {
            _app = app;
            _items = items ?? new List<LeftoverItem>();
            Text = "Residui - " + (app != null ? app.Name : "");
            Width = 1040;
            Height = 640;
            MinimumSize = new Size(820, 460);
            StartPosition = FormStartPosition.CenterParent;
            Theme.StyleForm(this);
            try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }

            Panel top = new Panel();
            top.Dock = DockStyle.Top;
            top.Height = 48;
            top.BackColor = Theme.Panel;
            top.Padding = new Padding(14, 8, 14, 8);

            _summary = new Label();
            _summary.AutoSize = true;
            _summary.Location = new Point(14, 14);
            _summary.ForeColor = Theme.Text;
            long total = _items.Sum(i => i.SizeBytes);
            _summary.Text = "Elementi rilevati: " + _items.Count + "   |   Spazio occupato: " + Util.FormatBytes(total);
            top.Controls.Add(_summary);

            Panel card = new Panel();
            card.Dock = DockStyle.Fill;
            card.BackColor = Theme.Panel;
            card.Padding = new Padding(14, 0, 14, 0);

            _list = new ListView();
            _list.Dock = DockStyle.Fill;
            Theme.StyleListView(_list);
            _list.CheckBoxes = true;
            _list.Columns.Add("Tipo", 120);
            _list.Columns.Add("Percorso", 520);
            _list.Columns.Add("Dettagli", 290);
            _list.Columns.Add("Dimensione", 90);
            foreach (LeftoverItem i in _items)
            {
                ListViewItem it = new ListViewItem(i.Kind ?? "");
                it.SubItems.Add(i.Path ?? "");
                it.SubItems.Add(i.Details ?? "");
                it.SubItems.Add(i.SizeDisplay ?? "");
                it.Tag = i;
                _list.Items.Add(it);
            }

            card.Controls.Add(_list);

            Panel bottom = new Panel();
            bottom.Dock = DockStyle.Bottom;
            bottom.Height = 54;
            bottom.BackColor = Theme.Bg;
            bottom.Padding = new Padding(14, 10, 14, 10);

            FlowLayoutPanel bar = new FlowLayoutPanel();
            bar.Dock = DockStyle.Fill;
            bar.WrapContents = false;
            bar.BackColor = Theme.Bg;

            AddButton(bar, "Seleziona tutto", delegate { SetAll(true); }, false, false);
            AddButton(bar, "Deseleziona", delegate { SetAll(false); }, false, false);
            AddButton(bar, "Solo Registro", delegate { SetOnly(true); }, false, false);
            AddButton(bar, "Solo file/cartelle", delegate { SetOnly(false); }, false, false);
            AddButton(bar, "Backup chiavi selezionate", OnBackupSelected, false, false);
            AddButton(bar, "Apri percorso", OnOpenSelected, false, false);
            AddButton(bar, "Elimina selezionati", OnDeleteSelected, false, true);
            AddButton(bar, "Chiudi", delegate { Close(); }, false, false);

            bottom.Controls.Add(bar);

            Controls.Add(card);
            Controls.Add(bottom);
            Controls.Add(top);
        }

        private void AddButton(Control parent, string text, EventHandler click, bool primary, bool danger)
        {
            Button b = new Button();
            b.Text = text;
            b.AutoSize = true;
            b.Margin = new Padding(0, 0, 8, 0);
            Theme.StyleButton(b, primary, danger);
            b.Click += click;
            parent.Controls.Add(b);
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

        private void OnOpenSelected(object sender, EventArgs e)
        {
            LeftoverItem first = GetChecked().FirstOrDefault();
            if (first == null) { MessageBox.Show(this, "Nessun elemento selezionato.", Text, MessageBoxButtons.OK, MessageBoxIcon.Information); return; }
            string msg;
            if (first.IsDirectory) ProcessTools.OpenFolder(first.Path, out msg);
            else if (first.IsFile) ProcessTools.OpenFileLocation(first.Path, out msg);
            else MessageBox.Show(this, "Le chiavi di Registro non hanno un percorso esplorabile.\r\n" + first.Path, Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void OnBackupSelected(object sender, EventArgs e)
        {
            List<LeftoverItem> sel = GetChecked().Where(i => i.IsRegistry).ToList();
            if (sel.Count == 0)
            {
                MessageBox.Show(this, "Nessuna chiave di Registro selezionata.", Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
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
                MessageBox.Show(this, sb.ToString(), Text, MessageBoxButtons.OK, errors.Count == 0 ? MessageBoxIcon.Information : MessageBoxIcon.Warning);
            }
        }

        private void OnDeleteSelected(object sender, EventArgs e)
        {
            List<LeftoverItem> sel = GetChecked();
            if (sel.Count == 0)
            {
                MessageBox.Show(this, "Nessun elemento selezionato.", Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            int reg = sel.Count(i => i.IsRegistry);
            int files = sel.Count - reg;
            string msg = "Verranno eliminati " + sel.Count + " elementi:\r\n\r\n" +
                "- " + reg + " chiavi di Registro (eliminazione definitiva)\r\n" +
                "- " + files + " file/cartelle (spostati nel Cestino)\r\n\r\n" +
                "L'operazione non e reversibile per le chiavi di Registro.\r\nContinuare?";
            if (MessageBox.Show(this, msg, Text, MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) != DialogResult.Yes) return;
            if (MessageBox.Show(this, "Conferma definitiva: eliminare gli elementi selezionati?", Text, MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) != DialogResult.Yes) return;

            string report; int deleted, failed;
            FileTools.DeleteLeftovers(sel, out report, out deleted, out failed);
            Util.Log(Util.LogFile(), "Residui eliminati per " + (_app != null ? _app.Name : "?") + ": " + deleted + " ok, " + failed + " errori");
            MessageBox.Show(this, report, Text, MessageBoxButtons.OK, failed == 0 ? MessageBoxIcon.Information : MessageBoxIcon.Warning);
            DialogResult = DialogResult.OK;
            Close();
        }
    }
}
