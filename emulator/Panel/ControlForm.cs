using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using MySql.Data.MySqlClient;

namespace GlockControl
{
    public sealed class ControlForm : Form
    {
        static readonly Color Background = Color.FromArgb(13, 17, 25), Surface = Color.FromArgb(22, 28, 40), Border = Color.FromArgb(39, 48, 65);
        static readonly Color TextColor = Color.FromArgb(227, 233, 243), Muted = Color.FromArgb(144, 158, 180), Accent = Color.FromArgb(244, 83, 78), Green = Color.FromArgb(69, 214, 163);
        Settings settings;
        Process worker;
        bool ready, stopping, closing, allowClose, busy;
        volatile bool plannedRestart;
        int failures;
        DateTime started, lastSample, nextCron, retryAt = DateTime.MaxValue;
        TimeSpan previousCpu;
        CancellationTokenSource cronCancel = new CancellationTokenSource();
        bool cronBusy;
        readonly HttpClient http = new HttpClient(new HttpClientHandler { AllowAutoRedirect = false }) { Timeout = TimeSpan.FromSeconds(25) };
        readonly ConcurrentQueue<string> pending = new ConcurrentQueue<string>();
        int pendingCount;
        readonly List<string> history = new List<string>();
        readonly System.Windows.Forms.Timer timer = new System.Windows.Forms.Timer { Interval = 500 };
        readonly NotifyIcon tray = new NotifyIcon { Icon = SystemIcons.Application, Text = "GLOCK • Emulator Control", Visible = true };
        Label status, online, uptime, ram, cpu, automation;
        Button startButton, stopButton, restartButton, announceButton, chatButton, testDatabaseButton;
        NumericUpDown gamePort, chatPort, socketPort, databasePort, cronMinutes, restartHours;
        CheckBox cronEnabled, autoRestart, crashRestart, closeTray, showPassword;
        TextBox databaseHost, databaseUser, databasePassword, databaseName, cronUrl, message, filter;
        ListBox log;
        ComboBox severity;
        FlowLayoutPanel portFields;

        public ControlForm()
        {
            Text = "GLOCK PvP • Emulator Control"; BackColor = Background; ForeColor = TextColor;
            Font = new Font("Segoe UI", 10); Size = new Size(1240, 880); MinimumSize = new Size(1020, 740);
            StartPosition = FormStartPosition.CenterScreen; AutoScaleMode = AutoScaleMode.Dpi;
            string loadError = null;
            try { settings = Settings.Load(); } catch (Exception e) { settings = new Settings(); loadError = e.Message; }
            BuildLayout(); FillSettings();
            var menu = new ContextMenuStrip();
            menu.Items.Add("Paneli göster", null, (_, __) => Restore());
            menu.Items.Add("Başlat", null, (_, __) => StartWorker());
            menu.Items.Add("Durdur", null, async (_, __) => await StopWorker(false));
            menu.Items.Add("Çıkış", null, (_, __) => { closing = true; Close(); });
            tray.ContextMenuStrip = menu; tray.DoubleClick += (_, __) => Restore();
            FormClosing += OnClosing;
            timer.Tick += async (_, __) => await Tick(); timer.Start();
            Log("PANEL", "DarkOrbit 10.0 hazır. Ayarları kaydedip BAŞLAT'a basın.");
            if (loadError != null) Log("ERROR", "Ayar dosyası okunamadı; varsayılanlar gösteriliyor: " + loadError);
            UpdateButtons();
        }

        Label Label(string text, int size = 10, Color? color = null)
        { return new Label { Text = text, ForeColor = color ?? TextColor, Font = new Font("Segoe UI", size, size >= 13 ? FontStyle.Bold : FontStyle.Regular), AutoSize = true, Margin = new Padding(0, 0, 0, 9) }; }
        Button Button(string text, Color color, int width = 150)
        {
            var button = new DarkButton { Text = text, Width = width, Height = 42, FlatStyle = FlatStyle.Flat, BackColor = color, ForeColor = TextColor, Cursor = Cursors.Hand, Margin = new Padding(0, 0, 10, 0), Font = new Font("Segoe UI Semibold", 10) };
            button.FlatAppearance.BorderSize = 0; return button;
        }
        TextBox Input() { return new TextBox { BackColor = Background, ForeColor = TextColor, BorderStyle = BorderStyle.FixedSingle, Width = 324, Margin = new Padding(0, 0, 0, 12) }; }
        NumericUpDown Number(int max) { return new NumericUpDown { Minimum = 1, Maximum = max, BackColor = Background, ForeColor = TextColor, Width = 324, Margin = new Padding(0, 0, 0, 12) }; }
        CheckBox Check(string text) { return new CheckBox { Text = text, AutoSize = true, Margin = new Padding(0, 0, 0, 12), ForeColor = TextColor }; }
        FlowLayoutPanel Stack() { return new FlowLayoutPanel { FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoSize = true, Margin = Padding.Empty, Padding = Padding.Empty }; }
        void Heading(FlowLayoutPanel stack, string text) { var l = Label(text, 10, Accent); l.Margin = new Padding(0, 15, 0, 12); stack.Controls.Add(l); }

        void BuildLayout()
        {
            var root = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(26, 20, 26, 20), ColumnCount = 1, RowCount = 5 };
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 58)); root.RowStyles.Add(new RowStyle(SizeType.Absolute, 58));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 79)); root.RowStyles.Add(new RowStyle(SizeType.Percent, 100)); root.RowStyles.Add(new RowStyle(SizeType.Absolute, 30)); Controls.Add(root);
            var header = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = false };
            header.Controls.Add(Label("GLOCK", 25, Accent)); var subtitle = Label("EMULATOR CONTROL  /  DARKORBIT 10.0", 10, Muted); subtitle.Margin = new Padding(18, 17, 0, 0); header.Controls.Add(subtitle); root.Controls.Add(header, 0, 0);
            var actions = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1 }; actions.RowStyles.Add(new RowStyle(SizeType.Percent, 100)); actions.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 75)); actions.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25));
            var buttons = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = false };
            startButton = Button("▶  BAŞLAT", Color.FromArgb(24, 133, 102), 170); stopButton = Button("■  DURDUR", Accent, 150); restartButton = Button("↻  YENİDEN BAŞLAT", Border, 190);
            startButton.Click += (_, __) => StartWorker(); stopButton.Click += async (_, __) => await StopWorker(false); restartButton.Click += async (_, __) => await StopWorker(true);
            buttons.Controls.AddRange(new Control[] { startButton, stopButton, restartButton }); actions.Controls.Add(buttons, 0, 0);
            status = Label("●  DURDURULDU", 11, Muted); status.Anchor = AnchorStyles.Right | AnchorStyles.Top; status.Margin = new Padding(0, 12, 0, 0); actions.Controls.Add(status, 1, 0); root.Controls.Add(actions, 0, 1);
            var metrics = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 5, Margin = new Padding(0, 0, 0, 14) };
            online = Metric(metrics, "ONLINE OYUNCU", "—", 0); uptime = Metric(metrics, "UPTIME", "00:00:00", 1); ram = Metric(metrics, "RAM", "— MB", 2); cpu = Metric(metrics, "CPU", "— %", 3); automation = Metric(metrics, "OTO-RESTART", "Kapalı", 4); root.Controls.Add(metrics, 0, 2);
            var body = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, Margin = Padding.Empty };
            body.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 380)); body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100)); root.Controls.Add(body, 0, 3);
            var left = new TableLayoutPanel { Dock = DockStyle.Fill, BackColor = Surface, ColumnCount = 1, RowCount = 2, Margin = new Padding(0, 0, 16, 0) };
            left.RowStyles.Add(new RowStyle(SizeType.Percent, 100)); left.RowStyles.Add(new RowStyle(SizeType.Absolute, 68)); body.Controls.Add(left, 0, 0);
            var scroll = new Panel { Dock = DockStyle.Fill, BackColor = Surface, AutoScroll = true, Padding = new Padding(18), Margin = Padding.Empty };
            var fields = Stack(); fields.Location = new Point(18, 18); scroll.Controls.Add(fields); left.Controls.Add(scroll, 0, 0);
            fields.Controls.Add(Label("SUNUCU AYARLARI", 13));
            portFields = Stack(); gamePort = Number(65535); chatPort = Number(65535); socketPort = Number(65535);
            portFields.Controls.Add(Label("Game Port", 10, Muted)); portFields.Controls.Add(gamePort); portFields.Controls.Add(Label("Chat Port", 10, Muted)); portFields.Controls.Add(chatPort); portFields.Controls.Add(Label("Socket Port", 10, Muted)); portFields.Controls.Add(socketPort); fields.Controls.Add(portFields);
            Heading(portFields, "VERİTABANI");
            portFields.Controls.Add(Label("Sunucu / IP", 10, Muted)); databaseHost = Input(); portFields.Controls.Add(databaseHost);
            portFields.Controls.Add(Label("MySQL Port", 10, Muted)); databasePort = Number(65535); portFields.Controls.Add(databasePort);
            portFields.Controls.Add(Label("Kullanıcı", 10, Muted)); databaseUser = Input(); portFields.Controls.Add(databaseUser);
            portFields.Controls.Add(Label("Parola", 10, Muted)); databasePassword = Input(); databasePassword.UseSystemPasswordChar = true; portFields.Controls.Add(databasePassword);
            showPassword = Check("Parolayı göster"); showPassword.CheckedChanged += (_, __) => databasePassword.UseSystemPasswordChar = !showPassword.Checked; portFields.Controls.Add(showPassword);
            portFields.Controls.Add(Label("Veritabanı adı", 10, Muted)); databaseName = Input(); portFields.Controls.Add(databaseName);
            testDatabaseButton = Button("BAĞLANTIYI TEST ET", Color.FromArgb(34, 105, 150), 324); testDatabaseButton.Click += async (_, __) => await TestDatabaseConnection(true); portFields.Controls.Add(testDatabaseButton);
            Heading(fields, "RANKING CRONJOB"); cronEnabled = Check("Cronjob aktif"); fields.Controls.Add(cronEnabled); fields.Controls.Add(Label("Cronjob URL", 10, Muted)); cronUrl = Input(); fields.Controls.Add(cronUrl); fields.Controls.Add(Label("Aralık (dakika)", 10, Muted)); cronMinutes = Number(10080); fields.Controls.Add(cronMinutes);
            Heading(fields, "OTOMATİK / ARKA PLAN"); autoRestart = Check("Zamanlı yeniden başlatma"); fields.Controls.Add(autoRestart); fields.Controls.Add(Label("Kaç saatte bir", 10, Muted)); restartHours = Number(720); fields.Controls.Add(restartHours); crashRestart = Check("Çökme sonrası yeniden başlat"); fields.Controls.Add(crashRestart); closeTray = Check("Kapatınca sistem tepsisine al"); fields.Controls.Add(closeTray);
            var save = Button("AYARLARI KAYDET", Border, 324); save.Dock = DockStyle.Fill; save.Margin = new Padding(18, 12, 18, 14); save.Click += (_, __) => SaveSettings(); left.Controls.Add(save, 0, 1);
            var right = new TableLayoutPanel { Dock = DockStyle.Fill, BackColor = Surface, Padding = new Padding(18), ColumnCount = 1, RowCount = 4, Margin = Padding.Empty };
            right.RowStyles.Add(new RowStyle(SizeType.Absolute, 40)); right.RowStyles.Add(new RowStyle(SizeType.Absolute, 38)); right.RowStyles.Add(new RowStyle(SizeType.Percent, 100)); right.RowStyles.Add(new RowStyle(SizeType.Absolute, 110)); body.Controls.Add(right, 1, 0);
            right.Controls.Add(Label("CANLI LOG", 13), 0, 0);
            var filters = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 4, Margin = Padding.Empty }; filters.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100)); filters.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 95)); filters.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 92)); filters.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 80));
            filter = Input(); filter.Dock = DockStyle.Fill; filter.AccessibleName = "Log metni filtresi"; filter.TextChanged += (_, __) => RenderLog();
            severity = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Dock = DockStyle.Fill, BackColor = Background, ForeColor = TextColor }; severity.Items.AddRange(new object[] { "Tümü", "Hatalar", "Cron", "Mesaj" }); severity.SelectedIndex = 0; severity.SelectedIndexChanged += (_, __) => RenderLog();
            var copy = Button("Kopyala", Border, 88); copy.Height = 28; copy.Click += (_, __) => CopyLogLines(log.Items.Cast<string>());
            var clear = Button("Temizle", Border, 76); clear.Height = 28; clear.Click += (_, __) => { history.Clear(); log.Items.Clear(); }; filters.Controls.Add(filter, 0, 0); filters.Controls.Add(severity, 1, 0); filters.Controls.Add(copy, 2, 0); filters.Controls.Add(clear, 3, 0); right.Controls.Add(filters, 0, 1);
            log = new ListBox { Dock = DockStyle.Fill, BackColor = Background, ForeColor = Green, Font = new Font("Consolas", 10), BorderStyle = BorderStyle.None, HorizontalScrollbar = true, IntegralHeight = false, DrawMode = DrawMode.OwnerDrawFixed, SelectionMode = SelectionMode.MultiExtended, ItemHeight = 22, Margin = new Padding(0, 6, 0, 12) };
            log.DrawItem += (_, e) => { if (e.Index < 0) return; e.DrawBackground(); var line = log.Items[e.Index].ToString(); TextRenderer.DrawText(e.Graphics, line, log.Font, e.Bounds, line.IndexOf("ERROR", StringComparison.OrdinalIgnoreCase) >= 0 ? Accent : Green, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix); };
            log.KeyDown += (_, e) => { if (e.Control && e.KeyCode == Keys.A) { for (var i = 0; i < log.Items.Count; i++) log.SetSelected(i, true); e.SuppressKeyPress = true; } else if (e.Control && e.KeyCode == Keys.C) { CopyLogLines(log.SelectedItems.Cast<string>()); e.SuppressKeyPress = true; } };
            var logMenu = new ContextMenuStrip();
            logMenu.Items.Add("Seçili satırları kopyala", null, (_, __) => CopyLogLines(log.SelectedItems.Cast<string>()));
            logMenu.Items.Add("Görünen logları kopyala", null, (_, __) => CopyLogLines(log.Items.Cast<string>()));
            logMenu.Items.Add("Tüm log geçmişini kopyala", null, (_, __) => CopyLogLines(history));
            log.ContextMenuStrip = logMenu;
            right.Controls.Add(log, 0, 2);
            var messaging = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, Margin = Padding.Empty }; messaging.RowStyles.Add(new RowStyle(SizeType.Absolute, 24)); messaging.RowStyles.Add(new RowStyle(SizeType.Absolute, 32)); messaging.RowStyles.Add(new RowStyle(SizeType.Absolute, 44));
            messaging.Controls.Add(Label("OYUNCULARA MESAJ  ·  en fazla 500 karakter", 9, Muted), 0, 0); message = Input(); message.Dock = DockStyle.Fill; message.MaxLength = 500; messaging.Controls.Add(message, 0, 1);
            var sends = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = false }; announceButton = Button("DUYURU GÖNDER", Accent, 185); chatButton = Button("SOHBETE GÖNDER", Border, 185); announceButton.Click += (_, __) => SendMessage(true); chatButton.Click += (_, __) => SendMessage(false); sends.Controls.AddRange(new Control[] { announceButton, chatButton }); messaging.Controls.Add(sends, 0, 2); right.Controls.Add(messaging, 0, 3);
            var footer = Label("●  Yerel kontrol  •  Port değişiklikleri bir sonraki başlatmada uygulanır.", 9, Muted); footer.Margin = new Padding(0, 10, 0, 0); root.Controls.Add(footer, 0, 4);
        }

        Label Metric(TableLayoutPanel parent, string title, string value, int column)
        {
            parent.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 20));
            var card = new Panel { Dock = DockStyle.Fill, BackColor = Surface, Margin = new Padding(column == 0 ? 0 : 6, 0, 0, 0) };
            var name = Label(title, 8, Muted); name.Location = new Point(14, 8); var number = Label(value, 15); number.Location = new Point(14, 28); card.Controls.AddRange(new Control[] { name, number }); parent.Controls.Add(card, column, 0); return number;
        }
        void FillSettings()
        { gamePort.Value = settings.GamePort; chatPort.Value = settings.ChatPort; socketPort.Value = settings.SocketPort; databaseHost.Text = settings.DatabaseHost; databasePort.Value = settings.DatabasePort; databaseUser.Text = settings.DatabaseUser; databasePassword.Text = settings.DatabasePassword; databaseName.Text = settings.DatabaseName; cronEnabled.Checked = settings.CronEnabled; cronUrl.Text = settings.CronUrl; cronMinutes.Value = settings.CronMinutes; autoRestart.Checked = settings.ScheduledRestart; restartHours.Value = settings.RestartHours; crashRestart.Checked = settings.CrashRestart; closeTray.Checked = settings.CloseToTray; }
        bool SaveSettings()
        {
            try
            {
                var updated = new Settings { GamePort = (int)gamePort.Value, ChatPort = (int)chatPort.Value, SocketPort = (int)socketPort.Value, DatabaseHost = databaseHost.Text.Trim(), DatabasePort = (int)databasePort.Value, DatabaseUser = databaseUser.Text.Trim(), DatabasePassword = databasePassword.Text, DatabaseName = databaseName.Text.Trim(), CronEnabled = cronEnabled.Checked, CronUrl = cronUrl.Text.Trim(), CronMinutes = (int)cronMinutes.Value, ScheduledRestart = autoRestart.Checked, RestartHours = (int)restartHours.Value, CrashRestart = crashRestart.Checked, CloseToTray = closeTray.Checked };
                updated.Save(); settings = updated; cronCancel.Cancel(); cronCancel.Dispose(); cronCancel = new CancellationTokenSource(); nextCron = DateTime.UtcNow.AddMinutes(settings.CronMinutes);
                if (!settings.CrashRestart) retryAt = DateTime.MaxValue;
                Log("PANEL", "Panel ve veritabanı ayarları kaydedildi."); return true;
            }
            catch (Exception e) { Log("ERROR", e.Message); MessageBox.Show(this, e.Message, "Ayarlar kaydedilemedi", MessageBoxButtons.OK, MessageBoxIcon.Warning); return false; }
        }
        void Restore() { Show(); WindowState = FormWindowState.Normal; Activate(); }
        void CopyLogLines(IEnumerable<string> lines)
        {
            var text = String.Join(Environment.NewLine, lines);
            if (String.IsNullOrEmpty(text)) return;
            try { Clipboard.SetText(text); }
            catch (System.Runtime.InteropServices.ExternalException e) { Log("ERROR", "Log panoya kopyalanamadı: " + e.Message); }
        }
        void Log(string source, string text)
        {
            if (Interlocked.Increment(ref pendingCount) <= 4000) pending.Enqueue("[" + DateTime.Now.ToString("HH:mm:ss") + "][" + source + "] " + text);
            else Interlocked.Decrement(ref pendingCount);
        }
        void OnUi(Action action)
        { try { if (!IsDisposed && IsHandleCreated) BeginInvoke(action); } catch (InvalidOperationException) { } }
        void ReadWorker(Process process, string line, bool error)
        {
            if (line == null) return;
            if (line.StartsWith("@GLOCK@"))
            {
                if (line == "@GLOCK@RESTART" && worker == process && !stopping) plannedRestart = true;
                OnUi(() =>
                {
                    if (worker != process || stopping) return;
                    if (line == "@GLOCK@READY") { ready = true; started = DateTime.UtcNow; nextCron = started; Log("PANEL", "Üç sunucu portu açık. Emülatör çalışıyor."); UpdateButtons(); }
                    else if (line.StartsWith("@GLOCK@ONLINE ")) { int count; if (int.TryParse(line.Substring(14), out count)) online.Text = count.ToString(); }
                });
                return;
            }
            Log(error ? "ERROR" : "EMU", line);
        }
        async void StartWorker(bool automatic = false)
        {
            if (worker != null || busy || closing) return;
            if (!automatic && !SaveSettings()) return;
            if (!automatic) failures = 0;
            busy = true; UpdateButtons();
            var databaseReady = await TestDatabaseConnection(!automatic);
            busy = false;
            if (!databaseReady)
            {
                if (automatic && settings.CrashRestart) retryAt = DateTime.UtcNow.AddSeconds(15);
                UpdateButtons(); return;
            }
            retryAt = DateTime.MaxValue; plannedRestart = false; ready = false; stopping = false;
            var executable = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "DarkOrbit.Server.exe");
            try
            {
                if (!File.Exists(executable)) throw new FileNotFoundException("DarkOrbit.Server.exe bulunamadı. Önce Build.ps1 çalıştırın.");
                var p = new Process { StartInfo = new ProcessStartInfo(executable, "--panel " + settings.GamePort + " " + settings.ChatPort + " " + settings.SocketPort) { WorkingDirectory = Path.GetDirectoryName(executable), UseShellExecute = false, CreateNoWindow = true, RedirectStandardInput = true, RedirectStandardOutput = true, RedirectStandardError = true, StandardOutputEncoding = Encoding.UTF8, StandardErrorEncoding = Encoding.UTF8 } };
                p.OutputDataReceived += (_, e) => ReadWorker(p, e.Data, false); p.ErrorDataReceived += (_, e) => ReadWorker(p, e.Data, true);
                worker = p; p.Start(); p.StandardInput.AutoFlush = true; p.BeginOutputReadLine(); p.BeginErrorReadLine();
                started = lastSample = DateTime.UtcNow; previousCpu = TimeSpan.Zero;
                Log("PANEL", "Emülatör başlatılıyor; veritabanı ve dinleyiciler bekleniyor.");
            }
            catch (Exception e) { if (worker != null) worker.Dispose(); worker = null; Log("ERROR", "Başlatılamadı: " + e.Message); }
            UpdateButtons();
        }

        async Task<bool> TestDatabaseConnection(bool showDialog)
        {
            if (testDatabaseButton != null) testDatabaseButton.Enabled = false;
            try
            {
                var builder = new MySqlConnectionStringBuilder
                {
                    Server = databaseHost.Text.Trim(), Port = (uint)databasePort.Value,
                    UserID = databaseUser.Text.Trim(), Password = databasePassword.Text,
                    Database = databaseName.Text.Trim(), ConnectionTimeout = 5,
                    ConvertZeroDateTime = true, SslMode = MySqlSslMode.None
                };
                await Task.Run(() =>
                {
                    using (var connection = new MySqlConnection(builder.ConnectionString))
                    {
                        connection.Open();
                        using (var command = new MySqlCommand("SELECT 1", connection)) command.ExecuteScalar();
                    }
                });
                Log("MYSQL", "Bağlantı başarılı: " + builder.Server + ":" + builder.Port + "/" + builder.Database);
                return true;
            }
            catch (Exception e)
            {
                var detail = e.GetBaseException().Message;
                Log("ERROR", "MySQL bağlantısı başarısız: " + databaseHost.Text.Trim() + ":" + databasePort.Value + "/" + databaseName.Text.Trim() + " - " + detail);
                if (showDialog) MessageBox.Show(this, "MySQL bağlantısı kurulamadı.\r\n\r\n" + detail + "\r\n\r\nSunucu/IP, port, kullanıcı, parola ve veritabanı adını kontrol edin.", "Veritabanı bağlantısı başarısız", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return false;
            }
            finally { if (testDatabaseButton != null && worker == null && !closing) testDatabaseButton.Enabled = true; }
        }
        async Task<bool> StopWorker(bool restart)
        {
            retryAt = DateTime.MaxValue;
            if (busy) return false;
            if (worker == null) { if (restart) StartWorker(true); return true; }
            busy = true; stopping = true; plannedRestart = false; cronCancel.Cancel(); UpdateButtons();
            var p = worker;
            try
            {
                if (!p.HasExited)
                {
                    p.StandardInput.WriteLine("/panel-stop"); Log("PANEL", "Oyuncular kaydedilip bağlantılar kapatılıyor…");
                    var exited = await Task.Run(() => p.WaitForExit(30000));
                    if (!exited) { Log("ERROR", "Kapanış 30 saniyeyi aştı. Süreç korunuyor; logu kontrol edip Durdur'u tekrar deneyin."); return false; }
                }
                var exitCode = p.ExitCode; CleanupWorker(p); Log("PANEL", "Emülatör durduruldu. Çıkış kodu: " + exitCode);
            }
            catch (Exception e) { Log("ERROR", "Durdurma hatası: " + e.Message); return false; }
            finally { busy = false; stopping = false; UpdateButtons(); }
            if (restart && !closing) StartWorker(true);
            return true;
        }
        void CleanupWorker(Process p)
        {
            if (worker != p) return;
            worker = null; ready = false; p.Dispose(); online.Text = "—"; ram.Text = "— MB"; cpu.Text = "— %"; uptime.Text = "00:00:00";
            cronCancel.Cancel(); cronCancel.Dispose(); cronCancel = new CancellationTokenSource();
        }
        void SendMessage(bool announcement)
        {
            var text = message.Text.Trim();
            if (!ready || stopping || worker == null) return;
            if (text.Length == 0 || text.IndexOfAny(new[] { '|', '%', '#', '\r', '\n', '\0' }) >= 0) { Log("ERROR", "Mesaj boş olamaz; | % # ve satır sonları kullanılamaz."); return; }
            try { worker.StandardInput.WriteLine((announcement ? "/panel-announce " : "/panel-chat ") + Convert.ToBase64String(Encoding.UTF8.GetBytes(text))); message.Clear(); }
            catch (Exception e) { Log("ERROR", "Mesaj iletilemedi: " + e.Message); }
        }
        async Task Tick()
        {
            string line; bool changed = false;
            for (int i = 0; i < 250 && pending.TryDequeue(out line); i++) { Interlocked.Decrement(ref pendingCount); history.Add(line); changed = true; }
            if (history.Count > 2000) history.RemoveRange(0, history.Count - 2000);
            if (changed) RenderLog();
            if (!busy && worker != null)
            {
                if (worker.HasExited)
                {
                    worker.WaitForExit(); var exit = worker.ExitCode; var ran = DateTime.UtcNow - started; CleanupWorker(worker);
                    Log("ERROR", "Emülatör kapandı. Çıkış kodu: " + exit);
                    if (plannedRestart && !closing) { plannedRestart = false; StartWorker(true); }
                    else if (settings.CrashRestart && !closing)
                    {
                        failures = ran.TotalMinutes >= 5 ? 1 : failures + 1;
                        if (failures <= 5) { var delay = Math.Min(60, 5 * (1 << (failures - 1))); retryAt = DateTime.UtcNow.AddSeconds(delay); Log("PANEL", delay + " saniye sonra otomatik deneme " + failures + "/5."); }
                        else Log("ERROR", "Art arda başarısız başlatmalar nedeniyle auto-restart durdu. Sorunu giderip Başlat'a basın.");
                    }
                }
                else
                {
                    try
                    {
                        worker.Refresh(); ram.Text = (worker.WorkingSet64 / 1048576d).ToString("N1") + " MB";
                        var now = DateTime.UtcNow; var total = worker.TotalProcessorTime;
                        cpu.Text = Math.Min(100, Math.Max(0, (total - previousCpu).TotalMilliseconds / Math.Max(1, (now - lastSample).TotalMilliseconds) / Environment.ProcessorCount * 100)).ToString("N1") + " %";
                        lastSample = now; previousCpu = total;
                        if (ready) { var elapsed = now - started; uptime.Text = ((int)elapsed.TotalHours).ToString("00") + elapsed.ToString(@"\:mm\:ss"); }
                    }
                    catch (InvalidOperationException) { }
                    if (ready && settings.ScheduledRestart && DateTime.UtcNow - started >= TimeSpan.FromHours(settings.RestartHours)) { await StopWorker(true); return; }
                    if (ready && !stopping && settings.CronEnabled && !cronBusy && DateTime.UtcNow >= nextCron) RunCron();
                }
            }
            if (!busy && worker == null && DateTime.UtcNow >= retryAt && !closing) StartWorker(true);
            UpdateButtons();
        }
        async void RunCron()
        {
            cronBusy = true; nextCron = DateTime.UtcNow.AddMinutes(settings.CronMinutes);
            var token = cronCancel.Token;
            try
            {
                using (var response = await http.GetAsync(settings.CronUrl, HttpCompletionOption.ResponseHeadersRead, token))
                { response.EnsureSuccessStatusCode(); Log("CRON", "Ranking isteği başarılı. HTTP " + (int)response.StatusCode); }
            }
            catch (OperationCanceledException) { if (!token.IsCancellationRequested) Log("ERROR", "Ranking isteği zaman aşımına uğradı."); }
            catch (Exception e) { Log("ERROR", "Ranking isteği başarısız: " + e.Message); }
            finally { cronBusy = false; }
        }
        void UpdateButtons()
        {
            bool exists = worker != null;
            startButton.Enabled = !exists && !busy && !closing; stopButton.Enabled = (exists || retryAt != DateTime.MaxValue) && !busy; restartButton.Enabled = exists && !busy;
            announceButton.Enabled = chatButton.Enabled = ready && !stopping && !busy; portFields.Enabled = !exists && !busy;
            if (testDatabaseButton != null) testDatabaseButton.Enabled = !exists && !busy && !closing;
            status.Text = busy ? "●  DURDURULUYOR" : ready ? "●  ÇALIŞIYOR" : exists ? "●  BAŞLATILIYOR" : retryAt != DateTime.MaxValue ? "●  TEKRAR DENENECEK" : "●  DURDURULDU";
            status.ForeColor = ready && !busy ? Green : Muted;
            automation.Text = settings.ScheduledRestart ? settings.RestartHours + " saatte bir" : settings.CrashRestart ? "Çökme koruması" : "Kapalı";
        }
        void RenderLog()
        {
            if (log == null) return;
            var query = history.Where(l => l.IndexOf(filter.Text, StringComparison.OrdinalIgnoreCase) >= 0);
            if (severity.SelectedIndex == 1) query = query.Where(l => l.IndexOf("ERROR", StringComparison.OrdinalIgnoreCase) >= 0 || l.IndexOf("exception", StringComparison.OrdinalIgnoreCase) >= 0 || l.IndexOf("failed", StringComparison.OrdinalIgnoreCase) >= 0);
            if (severity.SelectedIndex == 2) query = query.Where(l => l.Contains("[CRON]") || l.Contains("Ranking"));
            if (severity.SelectedIndex == 3) query = query.Where(l => l.Contains("[MESSAGE]"));
            var selected = log.SelectedItem; var follow = log.Items.Count == 0 || log.TopIndex + Math.Max(1, log.ClientSize.Height / log.ItemHeight) >= log.Items.Count;
            var top = log.TopIndex;
            log.BeginUpdate(); log.Items.Clear(); log.Items.AddRange(query.Cast<object>().ToArray());
            log.HorizontalExtent = log.Items.Count == 0 ? 0 : log.Items.Cast<string>().Max(s => TextRenderer.MeasureText(s, log.Font, Size.Empty, TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine).Width) + 12;
            if (selected != null && log.Items.Contains(selected)) log.SelectedItem = selected;
            if (log.Items.Count > 0) log.TopIndex = follow ? log.Items.Count - 1 : Math.Min(top, log.Items.Count - 1);
            log.EndUpdate();
        }
        async void OnClosing(object sender, FormClosingEventArgs e)
        {
            if (allowClose) return;
            e.Cancel = true;
            if (!closing && settings.CloseToTray && e.CloseReason == CloseReason.UserClosing) { Hide(); return; }
            if (busy) { Log("PANEL", "Kapanış işlemi sürüyor; tamamlandığında tekrar çıkış yapabilirsiniz."); return; }
            closing = true; var stopped = await StopWorker(false);
            if (!stopped) { closing = false; Restore(); return; }
            allowClose = true; timer.Stop(); tray.Visible = false; tray.Dispose(); cronCancel.Cancel(); http.Dispose(); Close();
        }
        sealed class DarkButton : Button
        {
            protected override void OnPaint(PaintEventArgs e)
            {
                e.Graphics.Clear(Enabled ? BackColor : Border);
                TextRenderer.DrawText(e.Graphics, Text, Font, ClientRectangle, Enabled ? TextColor : Muted, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
                if (Focused) ControlPaint.DrawFocusRectangle(e.Graphics, Rectangle.Inflate(ClientRectangle, -4, -4), Muted, BackColor);
            }
        }
    }
}
