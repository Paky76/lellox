using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace Lellox
{
    // ------------------------------------------------------------------
    // Avvio automatico
    // ------------------------------------------------------------------
    public class StartupPage : PageBase
    {
        private ListView _list;
        private TextBox _filter;
        private Label _count;
        private List<StartupEntry> _all = new List<StartupEntry>();

        public StartupPage(MainForm host) : base(host)
        {
            Panel card = MakeCardPanel();

            Panel bar = new Panel();
            bar.Dock = DockStyle.Top;
            bar.Height = 42;
            bar.BackColor = Theme.Panel;
            bar.Padding = new Padding(10, 8, 10, 4);

            Label l = new Label();
            l.Text = "Cerca:";
            l.AutoSize = true;
            l.Location = new Point(10, 14);
            bar.Controls.Add(l);

            _filter = new TextBox();
            _filter.Width = 260;
            _filter.Location = new Point(58, 10);
            Theme.StyleTextBox(_filter);
            _filter.TextChanged += delegate { ApplyFilter(); };
            bar.Controls.Add(_filter);

            _count = new Label();
            _count.AutoSize = true;
            _count.ForeColor = Theme.Muted;
            _count.Location = new Point(340, 14);
            bar.Controls.Add(_count);

            FlowLayoutPanel actions = MakeButtonBar();
            actions.BackColor = Theme.Panel;
            AddButton(actions, "Aggiorna", delegate { Load(); }, true, false);
            AddButton(actions, "Disattiva", delegate { Toggle(false); }, false, false);
            AddButton(actions, "Attiva", delegate { Toggle(true); }, false, false);
            AddButton(actions, "Elimina voce", OnDelete, false, true);
            AddButton(actions, "Apri percorso", OnOpen, false, false);
            AddButton(actions, "Copia comando", OnCopy, false, false);

            _list = new ListView();
            _list.Dock = DockStyle.Fill;
            Theme.StyleListView(_list);
            _list.Columns.Add("Nome", 220);
            _list.Columns.Add("Stato", 100);
            _list.Columns.Add("Origine", 180);
            _list.Columns.Add("Comando", 520);
            _list.Columns.Add("Eseguibile", 300);

            card.Controls.Add(_list);
            card.Controls.Add(actions);
            card.Controls.Add(bar);
            Controls.Add(card);
        }

        public override string Title { get { return "Avvio automatico"; } }
        public override string Subtitle { get { return "Voci Run/RunOnce di Registro e cartelle Startup. Disattivare una voce la sposta in Run-Disabled o rinomina il collegamento."; } }

        public override void OnShown()
        {
            if (_all.Count == 0) Load();
            else ApplyFilter();
        }

        private void Load()
        {
            Host.SetBusy(true);
            Host.SetStatus("Lettura delle voci di avvio...");
            try { _all = RegistryTools.GetStartupEntries(); }
            catch (Exception ex) { Err("Errore: " + ex.Message); }
            finally { Host.SetBusy(false); }
            ApplyFilter();
            Host.SetStatus("Voci di avvio: " + _all.Count);
        }

        private void ApplyFilter()
        {
            IEnumerable<StartupEntry> q = _all;
            if (!string.IsNullOrWhiteSpace(_filter.Text))
            {
                string f = _filter.Text.Trim().ToLowerInvariant();
                q = q.Where(e => ((e.Name ?? "") + " " + (e.Command ?? "") + " " + (e.Location ?? "")).ToLowerInvariant().Contains(f));
            }
            List<StartupEntry> view = q.OrderBy(e => e.Location).ThenBy(e => e.Name, StringComparer.OrdinalIgnoreCase).ToList();
            _list.BeginUpdate();
            _list.Items.Clear();
            foreach (StartupEntry e in view)
            {
                ListViewItem it = new ListViewItem(e.Name ?? "");
                it.SubItems.Add(e.StateDisplay);
                it.SubItems.Add(e.Location ?? "");
                it.SubItems.Add(e.Command ?? "");
                it.SubItems.Add(e.FilePath ?? "");
                it.Tag = e;
                _list.Items.Add(it);
            }
            _list.EndUpdate();
            _count.Text = view.Count + " di " + _all.Count;
        }

        private StartupEntry Selected()
        {
            if (_list.SelectedItems.Count == 0) return null;
            return _list.SelectedItems[0].Tag as StartupEntry;
        }

        private void Toggle(bool enable)
        {
            StartupEntry e = Selected();
            if (e == null) { Info("Selezionare una voce."); return; }
            if (e.Enabled == enable) { Info("La voce e gia in questo stato."); return; }
            if (!enable && !Ask("Disattivare la voce di avvio \"" + e.Name + "\"?\r\n\r\n" + e.Command)) return;
            string msg;
            if (RegistryTools.SetStartupEnabled(e, enable, out msg)) { Host.SetStatus(msg); Load(); }
            else Err(msg);
        }

        private void OnDelete(object sender, EventArgs e)
        {
            StartupEntry en = Selected();
            if (en == null) { Info("Selezionare una voce."); return; }
            if (!Ask("Eliminare la voce di avvio \"" + en.Name + "\"?\r\n\r\n" + en.Command)) return;
            string msg;
            if (RegistryTools.DeleteStartupEntry(en, out msg)) { Host.SetStatus(msg); Load(); }
            else Err(msg);
        }

        private void OnOpen(object sender, EventArgs e)
        {
            StartupEntry en = Selected();
            if (en == null) return;
            string msg;
            if (!ProcessTools.OpenFileLocation(en.FilePath, out msg)) Warn(msg);
        }

        private void OnCopy(object sender, EventArgs e)
        {
            StartupEntry en = Selected();
            if (en == null) return;
            Clipboard.SetText(en.Command ?? "");
            Host.SetStatus("Comando copiato negli appunti.");
        }
    }

    // ------------------------------------------------------------------
    // Servizi
    // ------------------------------------------------------------------
    public class ServicesPage : PageBase
    {
        private ListView _list;
        private TextBox _filter;
        private Label _count;
        private CheckBox _onlyRunning;
        private List<ServiceEntry> _all = new List<ServiceEntry>();

        public ServicesPage(MainForm host) : base(host)
        {
            Panel card = MakeCardPanel();

            Panel bar = new Panel();
            bar.Dock = DockStyle.Top;
            bar.Height = 42;
            bar.BackColor = Theme.Panel;
            bar.Padding = new Padding(10, 8, 10, 4);

            Label l = new Label();
            l.Text = "Cerca:";
            l.AutoSize = true;
            l.Location = new Point(10, 14);
            bar.Controls.Add(l);

            _filter = new TextBox();
            _filter.Width = 240;
            _filter.Location = new Point(58, 10);
            Theme.StyleTextBox(_filter);
            _filter.TextChanged += delegate { ApplyFilter(); };
            bar.Controls.Add(_filter);

            _onlyRunning = new CheckBox();
            _onlyRunning.Text = "Solo in esecuzione";
            _onlyRunning.AutoSize = true;
            _onlyRunning.Location = new Point(316, 12);
            _onlyRunning.CheckedChanged += delegate { ApplyFilter(); };
            bar.Controls.Add(_onlyRunning);

            _count = new Label();
            _count.AutoSize = true;
            _count.ForeColor = Theme.Muted;
            _count.Location = new Point(480, 14);
            bar.Controls.Add(_count);

            FlowLayoutPanel actions = MakeButtonBar();
            actions.BackColor = Theme.Panel;
            AddButton(actions, "Aggiorna", delegate { Load(); }, true, false);
            AddButton(actions, "Avvia", delegate { Control("start"); }, false, false);
            AddButton(actions, "Arresta", delegate { Control("stop"); }, false, false);
            AddButton(actions, "Riavvia", delegate { Control("restart"); }, false, false);
            AddButton(actions, "Avvio automatico", delegate { SetStart("Automatic"); }, false, false);
            AddButton(actions, "Avvio manuale", delegate { SetStart("Manual"); }, false, false);
            AddButton(actions, "Disabilita", delegate { SetStart("Disabled"); }, false, true);
            AddButton(actions, "Copia dettagli", OnCopy, false, false);

            _list = new ListView();
            _list.Dock = DockStyle.Fill;
            Theme.StyleListView(_list);
            _list.Columns.Add("Nome visualizzato", 300);
            _list.Columns.Add("Nome servizio", 200);
            _list.Columns.Add("Stato", 110);
            _list.Columns.Add("Tipo avvio", 110);
            _list.Columns.Add("Account", 220);
            _list.Columns.Add("Descrizione", 460);

            card.Controls.Add(_list);
            card.Controls.Add(actions);
            card.Controls.Add(bar);
            Controls.Add(card);
        }

        public override string Title { get { return "Servizi di Windows"; } }
        public override string Subtitle { get { return "Elenco dei servizi con stato, tipo di avvio e account. Le modifiche richiedono privilegi di amministratore."; } }

        public override void OnShown()
        {
            if (_all.Count == 0) Load();
            else ApplyFilter();
        }

        private void Load()
        {
            Host.SetBusy(true);
            Host.SetStatus("Lettura dei servizi...");
            try { _all = RegistryTools.GetServices(); }
            catch (Exception ex) { Err("Errore: " + ex.Message); }
            finally { Host.SetBusy(false); }
            ApplyFilter();
            Host.SetStatus("Servizi: " + _all.Count);
        }

        private void ApplyFilter()
        {
            IEnumerable<ServiceEntry> q = _all;
            if (_onlyRunning.Checked) q = q.Where(s => s.Status == "Running");
            if (!string.IsNullOrWhiteSpace(_filter.Text))
            {
                string f = _filter.Text.Trim().ToLowerInvariant();
                q = q.Where(s => ((s.DisplayName ?? "") + " " + (s.Name ?? "") + " " + (s.Description ?? "")).ToLowerInvariant().Contains(f));
            }
            List<ServiceEntry> view = q.ToList();
            _list.BeginUpdate();
            _list.Items.Clear();
            foreach (ServiceEntry s in view)
            {
                ListViewItem it = new ListViewItem(s.DisplayName ?? "");
                it.SubItems.Add(s.Name ?? "");
                it.SubItems.Add(s.Status ?? "");
                it.SubItems.Add(s.StartType ?? "");
                it.SubItems.Add(s.Account ?? "");
                it.SubItems.Add(s.Description ?? "");
                it.Tag = s;
                _list.Items.Add(it);
            }
            _list.EndUpdate();
            _count.Text = view.Count + " di " + _all.Count;
        }

        private ServiceEntry Selected()
        {
            if (_list.SelectedItems.Count == 0) return null;
            return _list.SelectedItems[0].Tag as ServiceEntry;
        }

        private void Control(string action)
        {
            ServiceEntry s = Selected();
            if (s == null) { Info("Selezionare un servizio."); return; }
            if (action != "start" && !Ask("Eseguire \"" + action + "\" sul servizio \"" + s.DisplayName + "\" (" + s.Name + ")?")) return;
            Host.SetBusy(true);
            string msg;
            bool ok = RegistryTools.ControlService(s.Name, action, out msg);
            Host.SetBusy(false);
            if (ok) { Host.SetStatus(msg); Load(); } else Err(msg);
        }

        private void SetStart(string type)
        {
            ServiceEntry s = Selected();
            if (s == null) { Info("Selezionare un servizio."); return; }
            if (!Ask("Impostare il tipo di avvio di \"" + s.DisplayName + "\" su " + type + "?")) return;
            string msg;
            if (RegistryTools.SetServiceStartType(s.Name, type, out msg)) { Host.SetStatus(msg); Load(); }
            else Err(msg);
        }

        private void OnCopy(object sender, EventArgs e)
        {
            ServiceEntry s = Selected();
            if (s == null) return;
            Clipboard.SetText("Nome: " + s.DisplayName + "\r\nServizio: " + s.Name + "\r\nStato: " + s.Status +
                              "\r\nTipo avvio: " + s.StartType + "\r\nAccount: " + s.Account + "\r\nDescrizione: " + s.Description);
            Host.SetStatus("Dettagli copiati negli appunti.");
        }
    }

    // ------------------------------------------------------------------
    // Attivita pianificate
    // ------------------------------------------------------------------
    public class TasksPage : PageBase
    {
        private ListView _list;
        private TextBox _filter;
        private Label _count;
        private List<TaskEntry> _all = new List<TaskEntry>();
        private string _lastError = "";

        public TasksPage(MainForm host) : base(host)
        {
            Panel card = MakeCardPanel();

            Panel bar = new Panel();
            bar.Dock = DockStyle.Top;
            bar.Height = 42;
            bar.BackColor = Theme.Panel;
            bar.Padding = new Padding(10, 8, 10, 4);

            Label l = new Label();
            l.Text = "Cerca:";
            l.AutoSize = true;
            l.Location = new Point(10, 14);
            bar.Controls.Add(l);

            _filter = new TextBox();
            _filter.Width = 260;
            _filter.Location = new Point(58, 10);
            Theme.StyleTextBox(_filter);
            _filter.TextChanged += delegate { ApplyFilter(); };
            bar.Controls.Add(_filter);

            _count = new Label();
            _count.AutoSize = true;
            _count.ForeColor = Theme.Muted;
            _count.Location = new Point(340, 14);
            bar.Controls.Add(_count);

            FlowLayoutPanel actions = MakeButtonBar();
            actions.BackColor = Theme.Panel;
            AddButton(actions, "Aggiorna", delegate { Load(); }, true, false);
            AddButton(actions, "Esegui ora", OnRun, false, false);
            AddButton(actions, "Termina", OnEnd, false, false);
            AddButton(actions, "Elimina", OnDelete, false, true);
            AddButton(actions, "Copia percorso", OnCopy, false, false);

            _list = new ListView();
            _list.Dock = DockStyle.Fill;
            Theme.StyleListView(_list);
            _list.Columns.Add("Nome", 260);
            _list.Columns.Add("Percorso", 380);
            _list.Columns.Add("Stato", 120);
            _list.Columns.Add("Prossima esecuzione", 160);
            _list.Columns.Add("Autore", 200);
            _list.Columns.Add("Comando", 420);

            card.Controls.Add(_list);
            card.Controls.Add(actions);
            card.Controls.Add(bar);
            Controls.Add(card);
        }

        public override string Title { get { return "Attivita pianificate"; } }
        public override string Subtitle { get { return "Elenco delle attivita di Windows (schtasks). Esecuzione, arresto ed eliminazione richiedono privilegi adeguati."; } }

        public override void OnShown()
        {
            if (_all.Count == 0) Load();
            else ApplyFilter();
        }

        private void Load()
        {
            Host.SetBusy(true);
            Host.SetStatus("Lettura delle attivita pianificate...");
            try { _all = TaskTools.GetTasks(out _lastError); }
            catch (Exception ex) { _lastError = ex.Message; }
            finally { Host.SetBusy(false); }
            ApplyFilter();
            Host.SetStatus(_lastError.Length > 0 ? "Attivita: " + _all.Count + " (" + _lastError + ")" : "Attivita: " + _all.Count);
        }

        private void ApplyFilter()
        {
            IEnumerable<TaskEntry> q = _all;
            if (!string.IsNullOrWhiteSpace(_filter.Text))
            {
                string f = _filter.Text.Trim().ToLowerInvariant();
                q = q.Where(t => ((t.Name ?? "") + " " + (t.Path ?? "") + " " + (t.TaskToRun ?? "")).ToLowerInvariant().Contains(f));
            }
            List<TaskEntry> view = q.ToList();
            _list.BeginUpdate();
            _list.Items.Clear();
            foreach (TaskEntry t in view)
            {
                ListViewItem it = new ListViewItem(t.Name ?? "");
                it.SubItems.Add(t.Path ?? "");
                it.SubItems.Add(t.Status ?? "");
                it.SubItems.Add(t.NextRun ?? "");
                it.SubItems.Add(t.Author ?? "");
                it.SubItems.Add(t.TaskToRun ?? "");
                it.Tag = t;
                _list.Items.Add(it);
            }
            _list.EndUpdate();
            _count.Text = view.Count + " di " + _all.Count;
        }

        private TaskEntry Selected()
        {
            if (_list.SelectedItems.Count == 0) return null;
            return _list.SelectedItems[0].Tag as TaskEntry;
        }

        private void OnRun(object sender, EventArgs e)
        {
            TaskEntry t = Selected();
            if (t == null) { Info("Selezionare un'attivita."); return; }
            string msg;
            if (TaskTools.RunTask(t.Path, out msg)) Host.SetStatus(msg); else Err(msg);
        }

        private void OnEnd(object sender, EventArgs e)
        {
            TaskEntry t = Selected();
            if (t == null) { Info("Selezionare un'attivita."); return; }
            string msg;
            if (TaskTools.EndTask(t.Path, out msg)) Host.SetStatus(msg); else Err(msg);
        }

        private void OnDelete(object sender, EventArgs e)
        {
            TaskEntry t = Selected();
            if (t == null) { Info("Selezionare un'attivita."); return; }
            if (!Ask("Eliminare l'attivita pianificata \"" + t.Path + "\"?\r\nL'operazione non e reversibile.")) return;
            string msg;
            if (TaskTools.DeleteTask(t.Path, out msg)) { Host.SetStatus(msg); Load(); } else Err(msg);
        }

        private void OnCopy(object sender, EventArgs e)
        {
            TaskEntry t = Selected();
            if (t == null) return;
            Clipboard.SetText(t.Path ?? "");
            Host.SetStatus("Percorso copiato negli appunti.");
        }
    }

    // ------------------------------------------------------------------
    // Processi
    // ------------------------------------------------------------------
    public class ProcessesPage : PageBase
    {
        private ListView _list;
        private TextBox _filter;
        private Label _count;
        private Timer _timer;
        private CheckBox _autoRefresh;

        public ProcessesPage(MainForm host) : base(host)
        {
            Panel card = MakeCardPanel();

            Panel bar = new Panel();
            bar.Dock = DockStyle.Top;
            bar.Height = 42;
            bar.BackColor = Theme.Panel;
            bar.Padding = new Padding(10, 8, 10, 4);

            Label l = new Label();
            l.Text = "Cerca:";
            l.AutoSize = true;
            l.Location = new Point(10, 14);
            bar.Controls.Add(l);

            _filter = new TextBox();
            _filter.Width = 240;
            _filter.Location = new Point(58, 10);
            Theme.StyleTextBox(_filter);
            _filter.TextChanged += delegate { ApplyFilter(); };
            bar.Controls.Add(_filter);

            _autoRefresh = new CheckBox();
            _autoRefresh.Text = "Aggiorna ogni 3 s";
            _autoRefresh.AutoSize = true;
            _autoRefresh.Location = new Point(316, 12);
            _autoRefresh.CheckedChanged += delegate { _timer.Enabled = _autoRefresh.Checked; };
            bar.Controls.Add(_autoRefresh);

            _count = new Label();
            _count.AutoSize = true;
            _count.ForeColor = Theme.Muted;
            _count.Location = new Point(480, 14);
            bar.Controls.Add(_count);

            FlowLayoutPanel actions = MakeButtonBar();
            actions.BackColor = Theme.Panel;
            AddButton(actions, "Aggiorna", delegate { Load(); }, true, false);
            AddButton(actions, "Termina processo", OnKill, false, true);
            AddButton(actions, "Apri posizione", OnOpen, false, false);
            AddButton(actions, "Copia percorso", OnCopy, false, false);

            _list = new ListView();
            _list.Dock = DockStyle.Fill;
            Theme.StyleListView(_list);
            _list.Columns.Add("Nome", 220);
            _list.Columns.Add("PID", 80);
            _list.Columns.Add("Memoria", 110);
            _list.Columns.Add("Stato", 120);
            _list.Columns.Add("Sessione", 80);
            _list.Columns.Add("Avvio", 140);
            _list.Columns.Add("Titolo finestra", 240);
            _list.Columns.Add("Percorso", 480);

            card.Controls.Add(_list);
            card.Controls.Add(actions);
            card.Controls.Add(bar);
            Controls.Add(card);

            _timer = new Timer();
            _timer.Interval = 3000;
            _timer.Tick += delegate { if (Visible) Load(); };
        }

        public override string Title { get { return "Processi in esecuzione"; } }
        public override string Subtitle { get { return "Elenco dei processi ordinati per memoria. Terminare un processo di sistema puo causare instabilita."; } }

        public override void OnShown() { Load(); }
        public override void OnHidden() { _timer.Enabled = false; _autoRefresh.Checked = false; }

        private List<ProcessRow> _all = new List<ProcessRow>();

        private void Load()
        {
            try { _all = ProcessTools.GetProcesses(); }
            catch (Exception ex) { Err("Errore: " + ex.Message); return; }
            ApplyFilter();
        }

        private void ApplyFilter()
        {
            IEnumerable<ProcessRow> q = _all;
            if (!string.IsNullOrWhiteSpace(_filter.Text))
            {
                string f = _filter.Text.Trim().ToLowerInvariant();
                q = q.Where(p => ((p.Name ?? "") + " " + (p.Title ?? "") + " " + (p.Path ?? "")).ToLowerInvariant().Contains(f));
            }
            List<ProcessRow> view = q.ToList();
            _list.BeginUpdate();
            _list.Items.Clear();
            foreach (ProcessRow p in view)
            {
                ListViewItem it = new ListViewItem(p.Name ?? "");
                it.SubItems.Add(p.Pid.ToString());
                it.SubItems.Add(p.MemoryDisplay);
                it.SubItems.Add(p.StateDisplay);
                it.SubItems.Add(p.SessionId.ToString());
                it.SubItems.Add(p.StartDisplay);
                it.SubItems.Add(p.Title ?? "");
                it.SubItems.Add(p.Path ?? "");
                it.Tag = p;
                _list.Items.Add(it);
            }
            _list.EndUpdate();
            _count.Text = view.Count + " di " + _all.Count;
        }

        private ProcessRow Selected()
        {
            if (_list.SelectedItems.Count == 0) return null;
            return _list.SelectedItems[0].Tag as ProcessRow;
        }

        private void OnKill(object sender, EventArgs e)
        {
            ProcessRow p = Selected();
            if (p == null) { Info("Selezionare un processo."); return; }
            if (!Ask("Terminare il processo \"" + p.Name + "\" (PID " + p.Pid + ")?\r\n\r\n" + p.Path + "\r\n\r\nI dati non salvati andranno persi.")) return;
            string msg;
            if (ProcessTools.Kill(p.Pid, out msg)) { Host.SetStatus(msg); Load(); }
            else Err(msg);
        }

        private void OnOpen(object sender, EventArgs e)
        {
            ProcessRow p = Selected();
            if (p == null) return;
            string msg;
            if (!ProcessTools.OpenFileLocation(p.Path, out msg)) Warn(msg);
        }

        private void OnCopy(object sender, EventArgs e)
        {
            ProcessRow p = Selected();
            if (p == null) return;
            Clipboard.SetText(p.Path ?? "");
            Host.SetStatus("Percorso copiato negli appunti.");
        }
    }
}
