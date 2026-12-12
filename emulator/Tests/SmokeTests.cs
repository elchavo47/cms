using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Reflection;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using GlockControl;

class SmokeTests
{
    static BindingFlags hidden = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;
    static Assembly engine;
    static object Invoke(object o, string name, params object[] args) { return o.GetType().GetMethod(name, hidden).Invoke(o, args); }
    static object Get(object o, string name) { return o.GetType().GetField(name, hidden).GetValue(o); }
    static object Engine(string type, string method, params object[] args) { return engine.GetType(type).GetMethod(method, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static).Invoke(null, args); }
    static void Assert(bool value, string test) { if (!value) throw new Exception("FAIL: " + test); Console.WriteLine("PASS: " + test); }
    static void Pump(int ms) { var end = DateTime.UtcNow.AddMilliseconds(ms); while (DateTime.UtcNow < end) { Application.DoEvents(); Thread.Sleep(10); } }
    static int[] Ports()
    {
        var listeners = Enumerable.Range(0, 3).Select(_ => new TcpListener(IPAddress.Loopback, 0)).ToArray();
        foreach (var l in listeners) l.Start(); var ports = listeners.Select(l => ((IPEndPoint)l.LocalEndpoint).Port).ToArray(); foreach (var l in listeners) l.Stop(); return ports;
    }
    static Process Child(int[] ports, StringBuilder output)
    {
        var p = new Process { StartInfo = new ProcessStartInfo(Assembly.GetExecutingAssembly().Location, "--listeners " + string.Join(" ", ports)) { UseShellExecute = false, CreateNoWindow = true, RedirectStandardInput = true, RedirectStandardOutput = true, RedirectStandardError = true, StandardOutputEncoding = Encoding.UTF8 } };
        p.OutputDataReceived += (_, e) => { if (e.Data != null) lock (output) output.AppendLine(e.Data); };
        p.Start(); p.BeginOutputReadLine(); return p;
    }
    [STAThread]
    static int Main(string[] args)
    {
        try
        {
            if (args.Length == 1 && args[0] == "--exit-test") return 3;
            engine = Assembly.LoadFrom(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "DarkOrbit.Server.exe"));
            if (args.Length == 4 && args[0] == "--listeners")
            {
                Console.OutputEncoding = Encoding.UTF8;
                Engine("Ow.ControlBridge", "Configure", new object[] { new[] { "--panel", args[1], args[2], args[3] } });
                foreach (var type in new[] { "Ow.Net.GameServer", "Ow.Net.ChatServer", "SocketServer" }) { var name = type; Task.Run(() => Engine(name, "StartListening")); }
                string line; while ((line = Console.ReadLine()) != null) Engine("Ow.ControlBridge", "Command", line);
                return 0;
            }
            var settings = new Settings { GamePort = 18080, ChatPort = 19338, SocketPort = 14301, DatabaseHost = "db.local", DatabasePort = 3307, DatabaseUser = "glock_user", DatabasePassword = "p<&test", DatabaseName = "glock_db", CronEnabled = true, CronUrl = "http://127.0.0.1/cronjobs/ranking", CloseToTray = true };
            settings.Save(); var loaded = Settings.Load(); Assert(loaded.GamePort == 18080 && loaded.CloseToTray && loaded.CronEnabled, "settings round trip");
            Assert(loaded.DatabaseHost == "db.local" && loaded.DatabasePort == 3307 && loaded.DatabaseUser == "glock_user" && loaded.DatabasePassword == "p<&test" && loaded.DatabaseName == "glock_db", "database fields round trip");
            var serverConfig = File.ReadAllText(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "DarkOrbit.Server.exe.config"));
            Assert(serverConfig.Contains("Database.Port") && serverConfig.Contains("3307") && serverConfig.Contains("glock_user") && serverConfig.Contains("p&lt;&amp;test"), "database GUI writes escaped server config");
            settings.Save(); Assert(File.Exists(Settings.FilePath + ".bak"), "atomic settings replacement backup");
            settings.ChatPort = settings.GamePort; bool rejected = false; try { settings.Validate(); } catch (ArgumentException) { rejected = true; } Assert(rejected, "duplicate ports rejected");
            settings.ChatPort = 19338; settings.CronUrl = "file:///x"; rejected = false; try { settings.Validate(); } catch (ArgumentException) { rejected = true; } Assert(rejected, "non-HTTP cron rejected");
            new Settings { DatabaseUser = "__glock_smoke_missing__", DatabasePassword = "invalid", DatabaseName = "__glock_smoke_missing__" }.Save();
            Application.EnableVisualStyles(); Application.SetCompatibleTextRenderingDefault(false);
            using (var form = new ControlForm())
            {
                form.Opacity = 0; form.ShowInTaskbar = false; form.Show(); form.Size = new Size(1240, 880); form.PerformLayout(); Pump(700);
                using (var bitmap = new Bitmap(form.Width, form.Height)) { form.DrawToBitmap(bitmap, new Rectangle(Point.Empty, form.Size)); bitmap.Save("panel-preview.png"); }
                Assert(((Button)Get(form, "startButton")).Enabled && !((Button)Get(form, "announceButton")).Enabled, "stopped UI state");
                Invoke(form, "Log", "ERROR", "test-error"); Invoke(form, "Log", "CRON", "test-cron"); Pump(700);
                ((ComboBox)Get(form, "severity")).SelectedIndex = 1;
                Assert(string.Join(" ", ((ListBox)Get(form, "log")).Items.Cast<object>()).Contains("test-error") && !string.Join(" ", ((ListBox)Get(form, "log")).Items.Cast<object>()).Contains("test-cron"), "log severity filter");
                ((ComboBox)Get(form, "severity")).SelectedIndex = 0; ((TextBox)Get(form, "filter")).Text = "test-cron";
                Assert(string.Join(" ", ((ListBox)Get(form, "log")).Items.Cast<object>()).Contains("test-cron") && !string.Join(" ", ((ListBox)Get(form, "log")).Items.Cast<object>()).Contains("test-error"), "log text filter");
                ((TextBox)Get(form, "filter")).Clear();
                form.Size = form.MinimumSize; form.PerformLayout();
                using (var bitmap = new Bitmap(form.Width, form.Height)) { form.DrawToBitmap(bitmap, new Rectangle(Point.Empty, form.Size)); bitmap.Save("panel-small.png"); }
                // Isolated test directory has no database. Full game boot is intentionally not tested here.
                Invoke(form, "StartWorker", true); Pump(6500);
                Assert(Get(form, "worker") == null && !((Button)Get(form, "announceButton")).Enabled, "failed database preflight does not launch server");
                Assert(string.Join(" ", ((ListBox)Get(form, "log")).Items.Cast<object>()).Contains("MySQL bağlantısı başarısız"), "database preflight error is visible in live log");
                var stop = (Task<bool>)Invoke(form, "StopWorker", false);
                var until = DateTime.UtcNow.AddSeconds(40); while (!stop.IsCompleted && DateTime.UtcNow < until) Pump(50);
                Assert(stop.IsCompleted && stop.Result && Get(form, "worker") == null, "stop during database startup / failure");
                var liveSettings = (Settings)Get(form, "settings");
                var web = new TcpListener(IPAddress.Loopback, 0); web.Start();
                liveSettings.CronUrl = "http://127.0.0.1:" + ((IPEndPoint)web.LocalEndpoint).Port + "/ranking";
                var response = Task.Run(() => { using (var client = web.AcceptTcpClient()) { var stream = client.GetStream(); stream.ReadTimeout = 5000; var buffer = new byte[4096]; stream.Read(buffer, 0, buffer.Length); var bytes = Encoding.ASCII.GetBytes("HTTP/1.1 204 No Content\r\nContent-Length: 0\r\nConnection: close\r\n\r\n"); stream.Write(bytes, 0, bytes.Length); } });
                Invoke(form, "RunCron"); var cronEnd = DateTime.UtcNow.AddSeconds(5); while ((bool)Get(form, "cronBusy") && DateTime.UtcNow < cronEnd) Pump(50); web.Stop(); Pump(600);
                Assert(response.IsCompleted && string.Join(" ", ((ListBox)Get(form, "log")).Items.Cast<object>()).Contains("HTTP 204"), "ranking real local HTTP success");
                Invoke(form, "RunCron"); cronEnd = DateTime.UtcNow.AddSeconds(5); while ((bool)Get(form, "cronBusy") && DateTime.UtcNow < cronEnd) Pump(50); Pump(600);
                Assert(string.Join(" ", ((ListBox)Get(form, "log")).Items.Cast<object>()).Contains("Ranking isteği başarısız"), "ranking connection failure logged");
                liveSettings.CrashRestart = true;
                var failed = new Process { StartInfo = new ProcessStartInfo(Assembly.GetExecutingAssembly().Location, "--exit-test") { UseShellExecute = false, CreateNoWindow = true } }; failed.Start(); failed.WaitForExit();
                form.GetType().GetField("worker", hidden).SetValue(form, failed); form.GetType().GetField("started", hidden).SetValue(form, DateTime.UtcNow);
                Pump(700); Assert((DateTime)Get(form, "retryAt") < DateTime.UtcNow.AddSeconds(6), "crash schedules bounded automatic retry");
                var cancelRetry = (Task<bool>)Invoke(form, "StopWorker", false); Assert(cancelRetry.Result && (DateTime)Get(form, "retryAt") == DateTime.MaxValue, "manual stop cancels pending crash retry");
                liveSettings.CloseToTray = true; form.Close(); Assert(!form.Visible && !form.IsDisposed, "close to tray preserves panel");
                Invoke(form, "Restore"); Assert(form.Visible, "tray restore"); liveSettings.CloseToTray = false;
                Invoke(form, "OnClosing", form, new FormClosingEventArgs(CloseReason.UserClosing, false));
            }
            var ports = Ports(); var output = new StringBuilder();
            using (var p = Child(ports, output))
            {
                try
                {
                    var until = DateTime.UtcNow.AddSeconds(10); bool isReady = false;
                    while (!isReady && DateTime.UtcNow < until) { Thread.Sleep(50); lock (output) isReady = output.ToString().Contains("@GLOCK@READY"); }
                    Assert(isReady, "real three-listener readiness");
                    foreach (var port in ports) using (var client = new TcpClient()) { client.Connect(IPAddress.Loopback, port); Assert(client.Connected, "real TCP bind " + port); }
                    p.StandardInput.WriteLine("/panel-announce " + Convert.ToBase64String(Encoding.UTF8.GetBytes("Smoke test"))); p.StandardInput.Flush();
                    p.StandardInput.WriteLine("/panel-chat " + Convert.ToBase64String(Encoding.UTF8.GetBytes("Smoke test"))); p.StandardInput.Flush();
                    p.StandardInput.WriteLine("/panel-stop"); p.StandardInput.Flush();
                    Assert(p.WaitForExit(10000) && p.ExitCode == 0, "graceful empty-session shutdown"); p.WaitForExit();
                    lock (output) { Assert(output.ToString().Contains("@GLOCK@ONLINE 0"), "real session count telemetry"); Assert(output.ToString().Contains("[MESSAGE]"), "existing broadcast functions invoked with empty sessions"); }
                }
                finally { if (!p.HasExited) p.Kill(); }
            }
            ports = Ports(); var blocker = new TcpListener(IPAddress.Any, ports[0]); blocker.Start();
            try
            {
                using (var p = Child(ports, new StringBuilder()))
                { try { Assert(p.WaitForExit(10000) && p.ExitCode == 2, "occupied port reports failure exit"); } finally { if (!p.HasExited) p.Kill(); } }
            }
            finally { blocker.Stop(); }
            Engine("Ow.Utils.Logger", "Log", "smoke", "entry-one"); Engine("Ow.Utils.Logger", "Log", "smoke", "entry-two");
            var savedLog = File.ReadAllText(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "logs", "smoke_" + DateTime.Now.ToString("dd.MM.yyyy") + ".txt"));
            Assert(savedLog.Contains("entry-one") && savedLog.Contains("entry-two"), "disk logs append without truncation");
            Console.WriteLine("All smoke tests passed. No database/player gameplay validation performed."); return 0;
        }
        catch (Exception e) { Console.Error.WriteLine(e); return 1; }
    }
}


