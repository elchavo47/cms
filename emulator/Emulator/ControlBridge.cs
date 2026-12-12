using System;
using System.Linq;
using System.Text;
using System.Threading;
using Ow.Managers;
using Ow.Net;
using Ow.Utils;

namespace Ow
{
    // Private parent/child channel uses redirected standard I/O, never a public port.
    internal static class ControlBridge
    {
        internal static bool Enabled;
        internal static volatile bool Stopping;
        private static int listeners;
        private static Timer telemetry;
        private static readonly object outputLock = new object();

        internal static void Configure(string[] args)
        {
            Enabled = args.Length == 4 && args[0] == "--panel";
            if (!Enabled) return;
            var ports = args.Skip(1).Select(int.Parse).ToArray();
            if (ports.Any(p => p < 1 || p > 65535) || ports.Distinct().Count() != 3)
                throw new ArgumentException("Geçersiz veya çakışan portlar.");
            GameServer.Port = ports[0]; ChatServer.Port = ports[1]; SocketServer.Port = ports[2];
        }

        internal static void Emit(string value)
        {
            if (Enabled) lock (outputLock) Console.WriteLine("@GLOCK@" + value);
        }

        internal static void Listening(string name)
        {
            Out.WriteLine(name + " bağlantı kabul ediyor.", "SERVER");
            if (Interlocked.Increment(ref listeners) == 3)
            {
                Emit("READY");
                telemetry = new Timer(_ => Emit("ONLINE " + GameManager.GameSessions.Values.Count(s => s != null && s.Player != null)), null, 0, 1000);
            }
        }

        internal static void ListenerFailed(Exception error)
        {
            if (!Enabled) return;
            Out.WriteLine("Dinleyici durdu: " + error.Message, "ERROR");
            Environment.Exit(2);
        }

        internal static bool Command(string line)
        {
            if (!Enabled || !line.StartsWith("/panel-", StringComparison.Ordinal)) return false;
            try
            {
                if (line == "/panel-stop")
                {
                    if (!Stopping) { Stopping = true; GameManager.Restart(1); }
                }
                else if (line.StartsWith("/panel-announce ") || line.StartsWith("/panel-chat "))
                {
                    if (Stopping) throw new InvalidOperationException("Sunucu kapanıyor.");
                    var text = Encoding.UTF8.GetString(Convert.FromBase64String(line.Substring(line.IndexOf(' ') + 1)));
                    if (text.Length == 0 || text.Length > 500 || text.IndexOfAny(new[] {'|', '%', '#', '\r', '\n', '\0'}) >= 0)
                        throw new ArgumentException("Mesaj 1–500 karakter olmalı; | % # ve satır sonları kullanılamaz.");
                    if (line.StartsWith("/panel-announce ")) GameManager.SendPacketToAll("0|A|STD|" + text);
                    else GameManager.SendChatSystemMessage(text);
                    Out.WriteLine("Mesaj mevcut yayın işlevine iletildi.", "MESSAGE");
                }
            }
            catch (Exception e) { Out.WriteLine(e.Message, "ERROR"); }
            return true;
        }
    }
}
