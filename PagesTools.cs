using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace Lellox
{
    // ------------------------------------------------------------------
    // Pulizia spazio
    // ------------------------------------------------------------------
    public class CleanerPage : PageBase
    {
        private ListView _list;
        private Label _total;
        private BackgroundWorker _worker;
        private BackgroundWorker _cleanWorker;
        private List<JunkItem> _items = new List<JunkItem>();

        public CleanerPage(MainForm host) : base(host)
        {
            Panel card = MakeCardPanel();

            FlowLayoutPanel actions = MakeButtonBar();
            actions.BackColor = Theme.Panel;
            AddButton(actions, "Analizza", OnScan, true, false);
            AddButton(actions, "Interrompi", OnCancel, false, false);
            AddButton(actions, "Seleziona tutto", delegate { SetAll(true); }, false, false);
            AddButton(actions, "Deseleziona", delegate { SetAll(false); }, false, false);
            AddButton(actions, "Pulisci selezionati", OnClean, false, true);
            AddButton(actions, "Apri percorso", OnOpen, false, false);

            Panel info = new Panel();
            info.Dock = DockStyle.Top;
            info.Height = 34;
            info.BackColor = Theme.Panel;
            info.Padding = new Padding(12, 6, 12, 6);
            _total = new Label();
            _total.AutoSize = true;
            _total.ForeColor = Theme.Muted;
            _total.Location = new Point(12, 8);
            _total.Text = "Nessuna analisi eseguita.";
            info.Controls.Add(_total);

            _list = new ListView();
            _list.Dock = DockStyle.Fill;
            Theme.StyleListView(_list);
            _list.CheckBoxes = true;
            _list.Columns.Add("Categoria", 230);
            _list.Columns.Add("Percorso", 400);
            _list.Columns.Add("File", 70);
            _list.Columns.Add("Dimensione", 110);
            _list.Resize += delegate { FitColumns(); };

            card.Controls.Add(_list);
            card.Controls.Add(info);
            card.Controls.Add(actions);
            Controls.Add(card);

            _worker = new BackgroundWorker();
            _worker.WorkerSupportsCancellation = true;
            _worker.DoWork += delegate (object s, DoWorkEventArgs e) { e.Result = FileTools.ScanJunk(_worker); };
            _worker.RunWorkerCompleted += OnScanCompleted;

            _cleanWorker = new BackgroundWorker();
            _cleanWorker.DoWork += delegate (object s, DoWorkEventArgs e)
            {
                string report;
                int freed = FileTools.CleanJunk((List<JunkItem>)e.Argument, out report);
                e.Result = new object[] { freed, report };
            };
            _cleanWorker.RunWorkerCompleted += OnCleanCompleted;
        }

        private void FitColumns()
        {
            if (_list.Columns.Count < 4) return;
            int other = _list.Columns[0].Width + _list.Columns[2].Width + _list.Columns[3].Width;
            int w = _list.ClientSize.Width - other - 4;
            if (w < 200) w = 200;
            _list.Columns[1].Width = w;
        }

        public override string Title { get { return "Pulizia spazio"; } }
        public override string Subtitle { get { return "Analisi di file temporanei, cache, log e Cestino. La pulizia elimina definitivamente i file selezionati."; } }

        private void OnScan(object sender, EventArgs e)
        {
            if (_worker.IsBusy) return;
            _list.Items.Clear();
            _total.Text = "Analisi in corso...";
            Host.SetBusy(true);
            Host.SetStatus("Analisi dei file inutili in corso...");
            _worker.RunWorkerAsync();
        }

        private void OnCancel(object sender, EventArgs e)
        {
            if (_worker.IsBusy) _worker.CancelAsync();
        }

        private void OnScanCompleted(object sender, RunWorkerCompletedEventArgs e)
        {
            Host.SetBusy(false);
            if (e.Cancelled) { _total.Text = "Analisi interrotta."; Host.SetStatus("Analisi interrotta."); return; }
            if (e.Error != null) { _total.Text = "Errore: " + e.Error.Message; Err("Errore durante l'analisi: " + e.Error.Message); return; }
            _items = (List<JunkItem>)e.Result;
            _list.BeginUpdate();
            _list.Items.Clear();
            foreach (JunkItem j in _items)
            {
                ListViewItem it = new ListViewItem(j.Category ?? "");
                it.SubItems.Add(j.Path ?? "");
                it.SubItems.Add(j.FileCount.ToString());
                it.SubItems.Add(j.SizeDisplay);
                it.Tag = j;
                it.Checked = true;
                _list.Items.Add(it);
            }
            _list.EndUpdate();
            long total = _items.Sum(i => i.SizeBytes);
            _total.Text = "Elementi: " + _items.Count + "   |   Spazio recuperabile: " + Util.FormatBytes(total);
            Host.SetStatus("Analisi completata: " + Util.FormatBytes(total) + " recuperabili.");
        }

        private void SetAll(bool value)
        {
            foreach (ListViewItem it in _list.Items) it.Checked = value;
        }

        private List<JunkItem> GetChecked()
        {
            return _list.Items.Cast<ListViewItem>()
                .Where(i => i.Checked)
                .Select(i => i.Tag as JunkItem)
                .Where(i => i != null).ToList();
        }

        private void OnOpen(object sender, EventArgs e)
        {
            JunkItem j = GetChecked().FirstOrDefault();
            if (j == null) { Info("Nessun elemento selezionato."); return; }
            string msg;
            if (j.IsDirectory) ProcessTools.OpenFolder(j.Path, out msg);
            else ProcessTools.OpenFileLocation(j.Path, out msg);
        }

        private void OnClean(object sender, EventArgs e)
        {
            if (_cleanWorker.IsBusy) return;
            List<JunkItem> sel = GetChecked();
            if (sel.Count == 0) { Info("Nessun elemento selezionato."); return; }
            long total = sel.Sum(i => i.SizeBytes);
            if (!Ask("Eliminare definitivamente " + sel.Count + " elementi per circa " + Util.FormatBytes(total) + "?\r\n\r\nL'operazione non e reversibile.")) return;
            Host.SetBusy(true);
            Host.SetStatus("Pulizia in corso...");
            _cleanWorker.RunWorkerAsync(sel);
        }

        private void OnCleanCompleted(object sender, RunWorkerCompletedEventArgs e)
        {
            Host.SetBusy(false);
            if (e.Error != null)
            {
                Err("Errore durante la pulizia: " + e.Error.Message);
                return;
            }
            object[] res = (object[])e.Result;
            int freed = (int)res[0];
            string report = (string)res[1];
            Util.Log(Util.LogFile(), "Pulizia: " + report.Replace(Environment.NewLine, " | "));
            MessageBox.Show(this, report, Host.Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
            Host.SetStatus("Pulizia completata: " + freed + " file eliminati.");
            OnScan(null, null);
        }
    }

    // ------------------------------------------------------------------
    // Strumenti file: file grandi, duplicati, cartelle vuote
    // ------------------------------------------------------------------
    public class ToolsPage : PageBase
    {
        private TabControl _tabs;
        private ListView _lvLarge, _lvDup, _lvEmpty;
        private TextBox _rootLarge, _rootDup, _rootEmpty;
        private NumericUpDown _minSize;
        private Label _lblLarge, _lblDup, _lblEmpty;
        private BackgroundWorker _worker;
        private string _mode = "";
        private List<LargeFileItem> _large = new List<LargeFileItem>();
        private List<List<string>> _dups = new List<List<string>>();
        private List<EmptyFolderItem> _empty = new List<EmptyFolderItem>();

        public ToolsPage(MainForm host) : base(host)
        {
            _tabs = new TabControl();
            _tabs.Dock = DockStyle.Fill;
            _tabs.Font = Theme.Ui;
            _tabs.Padding = new Point(14, 6);

            _tabs.TabPages.Add(BuildLargeTab());
            _tabs.TabPages.Add(BuildDuplicatesTab());
            _tabs.TabPages.Add(BuildEmptyTab());

            Controls.Add(_tabs);

            _worker = new BackgroundWorker();
            _worker.WorkerSupportsCancellation = true;
            _worker.DoWork += OnDoWork;
            _worker.RunWorkerCompleted += OnCompleted;
        }

        public override string Title { get { return "Strumenti file"; } }
        public override string Subtitle { get { return "Ricerca di file di grandi dimensioni, file duplicati (confronto SHA-256) e cartelle vuote."; } }

        private TabPage NewTab(string title)
        {
            TabPage t = new TabPage(title);
            t.BackColor = Theme.Bg;
            t.Padding = new Padding(12);
            return t;
        }

        private Panel MakeRootBar(TextBox box, EventHandler browse, EventHandler scan, string scanText)
        {
            Panel bar = new Panel();
            bar.Dock = DockStyle.Top;
            bar.Height = 44;
            bar.BackColor = Theme.Panel;
            bar.Padding = new Padding(10, 8, 10, 4);

            Label l = new Label();
            l.Text = "Cartella:";
            l.AutoSize = true;
            l.Location = new Point(10, 14);
            bar.Controls.Add(l);

            box.Width = 520;
            box.Location = new Point(66, 10);
            Theme.StyleTextBox(box);
            bar.Controls.Add(box);

            Button b1 = new Button();
            b1.Text = "Sfoglia...";
            b1.Location = new Point(596, 9);
            Theme.StyleButton(b1, false, false);
            b1.Click += browse;
            bar.Controls.Add(b1);

            Button b2 = new Button();
            b2.Text = scanText;
            b2.Location = new Point(686, 9);
            Theme.StyleButton(b2, true, false);
            b2.Click += scan;
            bar.Controls.Add(b2);

            return bar;
        }

        private TabPage BuildLargeTab()
        {
            TabPage t = NewTab("File grandi");
            Panel card = new Panel();
            card.Dock = DockStyle.Fill;
            card.BackColor = Theme.Panel;

            _rootLarge = new TextBox();
            _rootLarge.Text = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            Panel bar = MakeRootBar(_rootLarge, delegate { Browse(_rootLarge); }, delegate { StartScan("large"); }, "Cerca");

            Panel opt = new Panel();
            opt.Dock = DockStyle.Top;
            opt.Height = 38;
            opt.BackColor = Theme.Panel;
            Label l = new Label();
            l.Text = "Dimensione minima (MB):";
            l.AutoSize = true;
            l.Location = new Point(10, 11);
            opt.Controls.Add(l);
            _minSize = new NumericUpDown();
            _minSize.Minimum = 1;
            _minSize.Maximum = 102400;
            _minSize.Value = AppState.GetInt("scanMinSizeMb", 100);
            _minSize.Location = new Point(160, 8);
            _minSize.Width = 90;
            opt.Controls.Add(_minSize);
            _lblLarge = new Label();
            _lblLarge.AutoSize = true;
            _lblLarge.ForeColor = Theme.Muted;
            _lblLarge.Location = new Point(270, 11);
            opt.Controls.Add(_lblLarge);

            _lvLarge = new ListView();
            _lvLarge.Dock = DockStyle.Fill;
            Theme.StyleListView(_lvLarge);
            _lvLarge.Columns.Add("Percorso", 720);
            _lvLarge.Columns.Add("Dimensione", 130);
            _lvLarge.Columns.Add("Modificato", 160);

            FlowLayoutPanel actions = MakeButtonBar();
            actions.BackColor = Theme.Panel;
            AddButton(actions, "Apri posizione", delegate { OpenFrom(_lvLarge); }, false, false);
            AddButton(actions, "Copia percorso", delegate { CopyFrom(_lvLarge); }, false, false);
            AddButton(actions, "Sposta nel Cestino", delegate { RecycleFrom(_lvLarge); }, false, true);

            card.Controls.Add(_lvLarge);
            card.Controls.Add(opt);
            card.Controls.Add(actions);
            card.Controls.Add(bar);
            t.Controls.Add(card);
            return t;
        }

        private TabPage BuildDuplicatesTab()
        {
            TabPage t = NewTab("File duplicati");
            Panel card = new Panel();
            card.Dock = DockStyle.Fill;
            card.BackColor = Theme.Panel;

            _rootDup = new TextBox();
            _rootDup.Text = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            Panel bar = MakeRootBar(_rootDup, delegate { Browse(_rootDup); }, delegate { StartScan("dup"); }, "Cerca");

            Panel info = new Panel();
            info.Dock = DockStyle.Top;
            info.Height = 34;
            info.BackColor = Theme.Panel;
            _lblDup = new Label();
            _lblDup.AutoSize = true;
            _lblDup.ForeColor = Theme.Muted;
            _lblDup.Location = new Point(10, 9);
            _lblDup.Text = "I gruppi sono verificati con hash SHA-256.";
            info.Controls.Add(_lblDup);

            _lvDup = new ListView();
            _lvDup.Dock = DockStyle.Fill;
            Theme.StyleListView(_lvDup);
            _lvDup.Columns.Add("Gruppo", 80);
            _lvDup.Columns.Add("Dimensione", 130);
            _lvDup.Columns.Add("Percorso", 800);

            FlowLayoutPanel actions = MakeButtonBar();
            actions.BackColor = Theme.Panel;
            AddButton(actions, "Apri posizione", delegate { OpenFrom(_lvDup); }, false, false);
            AddButton(actions, "Copia percorso", delegate { CopyFrom(_lvDup); }, false, false);
            AddButton(actions, "Sposta nel Cestino", delegate { RecycleFrom(_lvDup); }, false, true);

            card.Controls.Add(_lvDup);
            card.Controls.Add(info);
            card.Controls.Add(actions);
            card.Controls.Add(bar);
            t.Controls.Add(card);
            return t;
        }

        private TabPage BuildEmptyTab()
        {
            TabPage t = NewTab("Cartelle vuote");
            Panel card = new Panel();
            card.Dock = DockStyle.Fill;
            card.BackColor = Theme.Panel;

            _rootEmpty = new TextBox();
            _rootEmpty.Text = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            Panel bar = MakeRootBar(_rootEmpty, delegate { Browse(_rootEmpty); }, delegate { StartScan("empty"); }, "Cerca");

            Panel info = new Panel();
            info.Dock = DockStyle.Top;
            info.Height = 34;
            info.BackColor = Theme.Panel;
            _lblEmpty = new Label();
            _lblEmpty.AutoSize = true;
            _lblEmpty.ForeColor = Theme.Muted;
            _lblEmpty.Location = new Point(10, 9);
            _lblEmpty.Text = "Nessuna scansione eseguita.";
            info.Controls.Add(_lblEmpty);

            _lvEmpty = new ListView();
            _lvEmpty.Dock = DockStyle.Fill;
            Theme.StyleListView(_lvEmpty);
            _lvEmpty.CheckBoxes = true;
            _lvEmpty.Columns.Add("Percorso", 860);
            _lvEmpty.Columns.Add("Modificata", 180);

            FlowLayoutPanel actions = MakeButtonBar();
            actions.BackColor = Theme.Panel;
            AddButton(actions, "Seleziona tutto", delegate { foreach (ListViewItem i in _lvEmpty.Items) i.Checked = true; }, false, false);
            AddButton(actions, "Deseleziona", delegate { foreach (ListViewItem i in _lvEmpty.Items) i.Checked = false; }, false, false);
            AddButton(actions, "Apri cartella", delegate { OpenFrom(_lvEmpty); }, false, false);
            AddButton(actions, "Elimina selezionate", OnDeleteEmpty, false, true);

            card.Controls.Add(_lvEmpty);
            card.Controls.Add(info);
            card.Controls.Add(actions);
            card.Controls.Add(bar);
            t.Controls.Add(card);
            return t;
        }

        private void Browse(TextBox target)
        {
            using (FolderBrowserDialog dlg = new FolderBrowserDialog())
            {
                dlg.Description = "Selezionare la cartella da analizzare";
                if (Directory.Exists(target.Text)) dlg.SelectedPath = target.Text;
                if (dlg.ShowDialog(this) == DialogResult.OK) target.Text = dlg.SelectedPath;
            }
        }

        private void StartScan(string mode)
        {
            if (_worker.IsBusy) { Info("Una scansione e gia in corso."); return; }
            _mode = mode;
            Host.SetBusy(true);
            Host.SetStatus("Scansione in corso...");
            _worker.RunWorkerAsync(mode);
        }

        private void OnDoWork(object sender, DoWorkEventArgs e)
        {
            string mode = (string)e.Argument;
            if (mode == "large")
            {
                long min = (long)_minSize.Value * 1024L * 1024L;
                e.Result = FileTools.FindLargeFiles(_rootLarge.Text, min, _worker, 2000);
            }
            else if (mode == "dup")
            {
                e.Result = FileTools.FindDuplicates(_rootDup.Text, 1024L * 1024L, _worker, 500);
            }
            else
            {
                e.Result = FileTools.FindEmptyFolders(_rootEmpty.Text, _worker, 2000);
            }
        }

        private void OnCompleted(object sender, RunWorkerCompletedEventArgs e)
        {
            Host.SetBusy(false);
            if (e.Cancelled) { Host.SetStatus("Scansione interrotta."); return; }
            if (e.Error != null) { Err("Errore durante la scansione: " + e.Error.Message); return; }

            if (_mode == "large")
            {
                _large = (List<LargeFileItem>)e.Result;
                _lvLarge.BeginUpdate();
                _lvLarge.Items.Clear();
                foreach (LargeFileItem i in _large)
                {
                    ListViewItem it = new ListViewItem(i.Path);
                    it.SubItems.Add(i.SizeDisplay);
                    it.SubItems.Add(i.Modified.ToString("yyyy-MM-dd HH:mm"));
                    it.Tag = i.Path;
                    _lvLarge.Items.Add(it);
                }
                _lvLarge.EndUpdate();
                long total = _large.Sum(i => i.SizeBytes);
                _lblLarge.Text = _large.Count + " file, " + Util.FormatBytes(total);
                Host.SetStatus("File grandi trovati: " + _large.Count);
            }
            else if (_mode == "dup")
            {
                _dups = (List<List<string>>)e.Result;
                _lvDup.BeginUpdate();
                _lvDup.Items.Clear();
                int g = 0;
                long wasted = 0;
                foreach (List<string> group in _dups)
                {
                    g++;
                    long size = 0;
                    try { size = new FileInfo(group[0]).Length; } catch { }
                    wasted += size * (group.Count - 1);
                    foreach (string f in group)
                    {
                        ListViewItem it = new ListViewItem("#" + g);
                        it.SubItems.Add(Util.FormatBytes(size));
                        it.SubItems.Add(f);
                        it.Tag = f;
                        _lvDup.Items.Add(it);
                    }
                }
                _lvDup.EndUpdate();
                _lblDup.Text = _dups.Count + " gruppi di duplicati, spazio sprecato: " + Util.FormatBytes(wasted);
                Host.SetStatus("Gruppi di duplicati: " + _dups.Count);
            }
            else
            {
                _empty = (List<EmptyFolderItem>)e.Result;
                _lvEmpty.BeginUpdate();
                _lvEmpty.Items.Clear();
                foreach (EmptyFolderItem i in _empty)
                {
                    ListViewItem it = new ListViewItem(i.Path);
                    it.SubItems.Add(i.Modified.ToString("yyyy-MM-dd HH:mm"));
                    it.Tag = i.Path;
                    _lvEmpty.Items.Add(it);
                }
                _lvEmpty.EndUpdate();
                _lblEmpty.Text = _empty.Count + " cartelle vuote trovate.";
                Host.SetStatus("Cartelle vuote: " + _empty.Count);
            }
        }

        private string SelectedPath(ListView lv)
        {
            if (lv.SelectedItems.Count == 0) return null;
            return lv.SelectedItems[0].Tag as string;
        }

        private void OpenFrom(ListView lv)
        {
            string p = SelectedPath(lv);
            if (p == null) { Info("Selezionare un elemento."); return; }
            string msg;
            if (Directory.Exists(p)) ProcessTools.OpenFolder(p, out msg);
            else if (!ProcessTools.OpenFileLocation(p, out msg)) Warn(msg);
        }

        private void CopyFrom(ListView lv)
        {
            string p = SelectedPath(lv);
            if (p == null) { Info("Selezionare un elemento."); return; }
            Clipboard.SetText(p);
            Host.SetStatus("Percorso copiato negli appunti.");
        }

        private void RecycleFrom(ListView lv)
        {
            string p = SelectedPath(lv);
            if (p == null) { Info("Selezionare un elemento."); return; }
            if (!Ask("Spostare nel Cestino:\r\n\r\n" + p)) return;
            try
            {
                if (Directory.Exists(p)) FileTools.RecyclePath(p, true);
                else if (File.Exists(p)) FileTools.RecyclePath(p, false);
                Util.Log(Util.LogFile(), "Spostato nel Cestino: " + p);
                Host.SetStatus("Elemento spostato nel Cestino.");
            }
            catch (Exception ex) { Err("Impossibile eliminare: " + ex.Message); }
        }

        private void OnDeleteEmpty(object sender, EventArgs e)
        {
            List<string> sel = _lvEmpty.Items.Cast<ListViewItem>().Where(i => i.Checked).Select(i => i.Tag as string).Where(s => s != null).ToList();
            if (sel.Count == 0) { Info("Nessuna cartella selezionata."); return; }
            if (!Ask("Spostare nel Cestino " + sel.Count + " cartelle vuote?")) return;
            int ok = 0, fail = 0;
            foreach (string d in sel)
            {
                try { FileTools.RecyclePath(d, true); ok++; }
                catch { fail++; }
            }
            Util.Log(Util.LogFile(), "Cartelle vuote eliminate: " + ok + " ok, " + fail + " errori");
            Info("Cartelle eliminate: " + ok + "\r\nErrori: " + fail);
            _lvEmpty.Items.Clear();
            _lblEmpty.Text = "Nessuna scansione eseguita.";
        }
    }

    // ------------------------------------------------------------------
    // Snapshot e confronto
    // ------------------------------------------------------------------
    public class SnapshotPage : PageBase
    {
        private ListView _list;
        private Label _info;
        private List<DiffEntry> _diff = new List<DiffEntry>();

        public SnapshotPage(MainForm host) : base(host)
        {
            Panel card = MakeCardPanel();

            FlowLayoutPanel actions = MakeButtonBar();
            actions.BackColor = Theme.Panel;
            AddButton(actions, "Crea snapshot", OnCreate, true, false);
            AddButton(actions, "Confronta con...", OnCompare, false, false);
            AddButton(actions, "Confronta con ultimo", OnCompareLatest, false, false);
            AddButton(actions, "Apri cartella snapshot", OnOpenFolder, false, false);
            AddButton(actions, "Esporta differenze", OnExport, false, false);

            Panel info = new Panel();
            info.Dock = DockStyle.Top;
            info.Height = 34;
            info.BackColor = Theme.Panel;
            _info = new Label();
            _info.AutoSize = true;
            _info.ForeColor = Theme.Muted;
            _info.Location = new Point(12, 9);
            _info.Text = "Nessun confronto eseguito.";
            info.Controls.Add(_info);

            _list = new ListView();
            _list.Dock = DockStyle.Fill;
            Theme.StyleListView(_list);
            _list.Columns.Add("Modifica", 120);
            _list.Columns.Add("Nome", 340);
            _list.Columns.Add("Versione", 130);
            _list.Columns.Add("Publisher", 240);
            _list.Columns.Add("Chiave", 560);

            card.Controls.Add(_list);
            card.Controls.Add(info);
            card.Controls.Add(actions);
            Controls.Add(card);
        }

        public override string Title { get { return "Snapshot e confronto"; } }
        public override string Subtitle { get { return "Salva l'inventario dei programmi installati e confrontalo nel tempo per individuare nuove installazioni e rimozioni."; } }

        private string SnapshotDir()
        {
            string dir = Path.Combine(Util.GetDataDir(), "snapshots");
            try { if (!Directory.Exists(dir)) Directory.CreateDirectory(dir); } catch { }
            return dir;
        }

        private string LatestSnapshot()
        {
            try
            {
                string[] files = Directory.GetFiles(SnapshotDir(), "*.snap");
                if (files.Length == 0) return null;
                return files.OrderByDescending(f => File.GetLastWriteTime(f)).First();
            }
            catch { return null; }
        }

        private void OnCreate(object sender, EventArgs e)
        {
            Host.SetBusy(true);
            Host.SetStatus("Creazione dello snapshot...");
            try
            {
                List<SnapshotEntry> snap = RegistryTools.TakeSnapshot();
                string file = Path.Combine(SnapshotDir(), "snapshot-" + Util.Timestamp() + ".snap");
                RegistryTools.SaveSnapshot(snap, file);
                Util.Log(Util.LogFile(), "Snapshot creato: " + file + " (" + snap.Count + " voci)");
                Info("Snapshot creato con " + snap.Count + " voci:\r\n" + file);
                Host.SetStatus("Snapshot salvato.");
            }
            catch (Exception ex) { Err("Errore: " + ex.Message); }
            finally { Host.SetBusy(false); }
        }

        private void OnCompare(object sender, EventArgs e)
        {
            using (OpenFileDialog dlg = new OpenFileDialog())
            {
                dlg.Filter = "Snapshot (*.snap)|*.snap";
                dlg.InitialDirectory = SnapshotDir();
                if (dlg.ShowDialog(this) != DialogResult.OK) return;
                CompareWith(dlg.FileName);
            }
        }

        private void OnCompareLatest(object sender, EventArgs e)
        {
            string f = LatestSnapshot();
            if (f == null) { Info("Nessuno snapshot salvato. Crearne uno prima."); return; }
            CompareWith(f);
        }

        private void CompareWith(string file)
        {
            Host.SetBusy(true);
            Host.SetStatus("Confronto in corso...");
            try
            {
                List<SnapshotEntry> oldSnap = RegistryTools.LoadSnapshot(file);
                List<SnapshotEntry> newSnap = RegistryTools.TakeSnapshot();
                _diff = RegistryTools.Diff(oldSnap, newSnap);
                _list.BeginUpdate();
                _list.Items.Clear();
                foreach (DiffEntry d in _diff)
                {
                    ListViewItem it = new ListViewItem(d.Change ?? "");
                    it.SubItems.Add(d.Name ?? "");
                    it.SubItems.Add(d.Version ?? "");
                    it.SubItems.Add(d.Publisher ?? "");
                    it.SubItems.Add(d.Key ?? "");
                    _list.Items.Add(it);
                }
                _list.EndUpdate();
                int added = _diff.Count(d => d.Change == "Nuovo");
                int removed = _diff.Count(d => d.Change == "Rimosso");
                _info.Text = "Confronto con " + Path.GetFileName(file) + ": " + added + " nuovi, " + removed + " rimossi.";
                Host.SetStatus(_info.Text);
            }
            catch (Exception ex) { Err("Errore: " + ex.Message); }
            finally { Host.SetBusy(false); }
        }

        private void OnOpenFolder(object sender, EventArgs e)
        {
            string msg;
            ProcessTools.OpenFolder(SnapshotDir(), out msg);
        }

        private void OnExport(object sender, EventArgs e)
        {
            if (_diff.Count == 0) { Info("Nessuna differenza da esportare."); return; }
            using (SaveFileDialog dlg = new SaveFileDialog())
            {
                dlg.Filter = "CSV (*.csv)|*.csv";
                dlg.FileName = "differenze.csv";
                if (dlg.ShowDialog(this) != DialogResult.OK) return;
                try
                {
                    List<string> lines = new List<string>();
                    lines.Add("Modifica,Nome,Versione,Publisher,Chiave");
                    foreach (DiffEntry d in _diff)
                        lines.Add(string.Join(",", new string[] { Util.EscapeCsv(d.Change), Util.EscapeCsv(d.Name), Util.EscapeCsv(d.Version), Util.EscapeCsv(d.Publisher), Util.EscapeCsv(d.Key) }));
                    File.WriteAllLines(dlg.FileName, lines.ToArray(), new System.Text.UTF8Encoding(true));
                    Info("Esportate " + _diff.Count + " differenze.");
                }
                catch (Exception ex) { Err("Errore di esportazione: " + ex.Message); }
            }
        }
    }

    // ------------------------------------------------------------------
    // Backup e ripristino
    // ------------------------------------------------------------------
    public class BackupsPage : PageBase
    {
        private ListView _list;
        private Label _info;

        public BackupsPage(MainForm host) : base(host)
        {
            Panel card = MakeCardPanel();

            FlowLayoutPanel actions = MakeButtonBar();
            actions.BackColor = Theme.Panel;
            AddButton(actions, "Aggiorna", delegate { Load(); }, true, false);
            AddButton(actions, "Ripristina", OnRestore, false, false);
            AddButton(actions, "Importa file .reg...", OnImport, false, false);
            AddButton(actions, "Apri cartella backup", OnOpenFolder, false, false);
            AddButton(actions, "Elimina", OnDelete, false, true);

            Panel info = new Panel();
            info.Dock = DockStyle.Top;
            info.Height = 34;
            info.BackColor = Theme.Panel;
            _info = new Label();
            _info.AutoSize = true;
            _info.ForeColor = Theme.Muted;
            _info.Location = new Point(12, 9);
            info.Controls.Add(_info);

            _list = new ListView();
            _list.Dock = DockStyle.Fill;
            Theme.StyleListView(_list);
            _list.Columns.Add("File", 420);
            _list.Columns.Add("Dimensione", 130);
            _list.Columns.Add("Creato", 180);

            card.Controls.Add(_list);
            card.Controls.Add(info);
            card.Controls.Add(actions);
            Controls.Add(card);
        }

        public override string Title { get { return "Backup e ripristino"; } }
        public override string Subtitle { get { return "Backup delle chiavi di Registro (file .reg) creati dall'applicazione o importati dall'esterno."; } }

        public override void OnShown() { Load(); }

        private string BackupDir()
        {
            string dir = Path.Combine(Util.GetDataDir(), "backups");
            try { if (!Directory.Exists(dir)) Directory.CreateDirectory(dir); } catch { }
            return dir;
        }

        private void Load()
        {
            _list.BeginUpdate();
            _list.Items.Clear();
            string dir = BackupDir();
            string[] files = new string[0];
            try { files = Directory.GetFiles(dir, "*.reg"); } catch { }
            foreach (string f in files.OrderByDescending(x => File.GetLastWriteTime(x)))
            {
                FileInfo fi = new FileInfo(f);
                ListViewItem it = new ListViewItem(fi.Name);
                it.SubItems.Add(Util.FormatBytes(fi.Length));
                it.SubItems.Add(fi.CreationTime.ToString("yyyy-MM-dd HH:mm"));
                it.Tag = f;
                _list.Items.Add(it);
            }
            _list.EndUpdate();
            _info.Text = files.Length + " backup presenti in " + dir;
        }

        private string Selected()
        {
            if (_list.SelectedItems.Count == 0) return null;
            return _list.SelectedItems[0].Tag as string;
        }

        private void OnRestore(object sender, EventArgs e)
        {
            string f = Selected();
            if (f == null) { Info("Selezionare un backup."); return; }
            if (!Ask("Ripristinare le chiavi di Registro dal file:\r\n\r\n" + f + "\r\n\r\nLe chiavi esistenti verranno sovrascritte.")) return;
            string msg;
            if (RegistryTools.ImportRegistryFile(f, out msg)) { Info(msg); Util.Log(Util.LogFile(), "Ripristino registro: " + f); }
            else Err(msg);
        }

        private void OnImport(object sender, EventArgs e)
        {
            using (OpenFileDialog dlg = new OpenFileDialog())
            {
                dlg.Filter = "File Registro (*.reg)|*.reg";
                if (dlg.ShowDialog(this) != DialogResult.OK) return;
                try
                {
                    string dest = Path.Combine(BackupDir(), Path.GetFileName(dlg.FileName));
                    File.Copy(dlg.FileName, dest, true);
                    Host.SetStatus("File copiato nei backup: " + dest);
                    Load();
                }
                catch (Exception ex) { Err("Errore: " + ex.Message); }
            }
        }

        private void OnOpenFolder(object sender, EventArgs e)
        {
            string msg;
            ProcessTools.OpenFolder(BackupDir(), out msg);
        }

        private void OnDelete(object sender, EventArgs e)
        {
            string f = Selected();
            if (f == null) { Info("Selezionare un backup."); return; }
            if (!Ask("Eliminare il backup:\r\n\r\n" + f)) return;
            try { FileTools.RecyclePath(f, false); Load(); }
            catch (Exception ex) { Err("Errore: " + ex.Message); }
        }
    }

    // ------------------------------------------------------------------
    // Impostazioni
    // ------------------------------------------------------------------
    public class SettingsPage : PageBase
    {
        private CheckBox _uwp, _updates, _system, _confirm, _log;
        private NumericUpDown _minSize;

        public SettingsPage(MainForm host) : base(host)
        {
            Panel card = MakeCardPanel();
            card.Padding = new Padding(0);

            FlowLayoutPanel actions = MakeButtonBar();
            actions.BackColor = Theme.Panel;
            actions.Padding = new Padding(16, 10, 16, 8);
            AddButton(actions, "Salva", OnSave, true, false);
            AddButton(actions, "Ripristina predefiniti", OnReset, false, false);
            AddButton(actions, "Apri cartella dati", OnOpenData, false, false);
            AddButton(actions, "Apri file di log", OnOpenLog, false, false);

            Panel divider = new Panel();
            divider.Dock = DockStyle.Top;
            divider.Height = 1;
            divider.BackColor = Theme.Line;

            Panel content = new Panel();
            content.Dock = DockStyle.Fill;
            content.BackColor = Theme.Panel;
            content.Padding = new Padding(20);
            content.AutoScroll = true;
            card.Controls.Add(content);
            card.Controls.Add(divider);
            card.Controls.Add(actions);

            int y = 20;
            _uwp = AddCheck(content, "Includi le app Microsoft Store (AppX) nell'inventario", ref y);
            _updates = AddCheck(content, "Mostra gli aggiornamenti installati", ref y);
            _system = AddCheck(content, "Mostra i componenti di sistema", ref y);
            _confirm = AddCheck(content, "Chiedi conferma prima di ogni eliminazione", ref y);
            _log = AddCheck(content, "Registra le operazioni nel file di log", ref y);

            Label l = new Label();
            l.Text = "Dimensione minima predefinita per la ricerca dei file grandi (MB):";
            l.AutoSize = true;
            l.Location = new Point(20, y + 10);
            content.Controls.Add(l);

            _minSize = new NumericUpDown();
            _minSize.Minimum = 1;
            _minSize.Maximum = 102400;
            _minSize.Location = new Point(20, y + 32);
            _minSize.Width = 120;
            content.Controls.Add(_minSize);

            Dictionary<string, string> s = AppState.LoadSettings();
            _uwp.Checked = GetBool(s, "includeUwp", false);
            _updates.Checked = GetBool(s, "showUpdates", true);
            _system.Checked = GetBool(s, "showSystemComponents", false);
            _confirm.Checked = GetBool(s, "confirmDelete", true);
            _log.Checked = GetBool(s, "logEnabled", true);
            int min;
            _minSize.Value = int.TryParse(s.ContainsKey("scanMinSizeMb") ? s["scanMinSizeMb"] : "100", out min) ? Math.Max(1, Math.Min(102400, min)) : 100;

            Controls.Add(card);
        }

        public override string Title { get { return "Impostazioni"; } }
        public override string Subtitle { get { return "Preferenze dell'applicazione, salvate in data\\settings.ini."; } }

        private static bool GetBool(Dictionary<string, string> d, string key, bool def)
        {
            string v;
            bool r;
            if (d.TryGetValue(key, out v) && bool.TryParse(v, out r)) return r;
            return def;
        }

        private CheckBox AddCheck(Control parent, string text, ref int y)
        {
            CheckBox c = new CheckBox();
            c.Text = text;
            c.AutoSize = true;
            c.Location = new Point(20, y);
            c.Font = Theme.Ui;
            parent.Controls.Add(c);
            y += 28;
            return c;
        }

        private void OnSave(object sender, EventArgs e)
        {
            Dictionary<string, string> d = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            d["includeUwp"] = _uwp.Checked.ToString();
            d["showUpdates"] = _updates.Checked.ToString();
            d["showSystemComponents"] = _system.Checked.ToString();
            d["confirmDelete"] = _confirm.Checked.ToString();
            d["logEnabled"] = _log.Checked.ToString();
            d["scanMinSizeMb"] = _minSize.Value.ToString();
            AppState.SaveSettings(d);
            Info("Impostazioni salvate.");
        }

        private void OnReset(object sender, EventArgs e)
        {
            _uwp.Checked = false;
            _updates.Checked = true;
            _system.Checked = false;
            _confirm.Checked = true;
            _log.Checked = true;
            _minSize.Value = 100;
        }

        private void OnOpenData(object sender, EventArgs e)
        {
            string msg;
            ProcessTools.OpenFolder(Util.GetDataDir(), out msg);
        }

        private void OnOpenLog(object sender, EventArgs e)
        {
            string file = Util.LogFile();
            if (!File.Exists(file))
            {
                Info("Il file di log non esiste ancora:\r\n" + file);
                return;
            }
            string msg;
            ProcessTools.RunCommand("notepad.exe", "\"" + file + "\"", out msg);
        }
    }
}
