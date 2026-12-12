using MySQLManager.Database.Session_Details.Interfaces;
using Newtonsoft.Json;
using Ow.Chat;
using Ow.Game;
using Ow.Game.Ticks;
using Ow.Managers;
using Ow.Managers.MySQLManager;
using Ow.Net;
using Ow.Net.netty;
using Ow.Utils;
using System;
using System.Collections.Generic;
using System.Data;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace Ow
{
    class Program
    {
        public static TickManager TickManager = new TickManager();

        public static void Main(string[] args)
        {
            try
            {
                ControlBridge.Configure(args);
                if (!ControlBridge.Enabled)
                {
                    LaunchControlPanel();
                    return;
                }

                // WinExe has no console handle when started directly. The panel supplies
                // redirected standard streams, but encoding setup is still best-effort.
                try { Console.OutputEncoding = Encoding.UTF8; }
                catch (IOException) { }
                Task.Factory.StartNew(KeepAlive, CancellationToken.None, TaskCreationOptions.LongRunning, TaskScheduler.Default);
                CheckMySQLConnection();
                LoadDatabase();
                InitiateServer();
                Thread.Sleep(Timeout.Infinite);
            } 
            catch(Exception e)
            {
                Out.WriteLine("Main void exception: " + e, "Program.cs");
                Logger.Log("error_log", $"- [Program.cs] Main void exception: {e}");
                Environment.Exit(1);
            }
        }

        private static void LaunchControlPanel()
        {
            var baseDirectory = AppDomain.CurrentDomain.BaseDirectory;
            var candidates = new[]
            {
                Path.Combine(baseDirectory, "GLOCK PvP Emulator.exe"),
                Path.GetFullPath(Path.Combine(baseDirectory, "..", "..", "..", "Run", "GLOCK PvP Emulator.exe"))
            };

            var panel = candidates.FirstOrDefault(File.Exists);
            if (panel != null)
            {
                Process.Start(new ProcessStartInfo(panel) { UseShellExecute = true });
                return;
            }

            Debug.WriteLine("GLOCK PvP Emulator.exe bulunamadı. Build.ps1 ile çözümü derleyin.");
        }

        private static void KeepAlive()
        {
            while (true)
            {
                var l = Console.ReadLine();
                if (l == null) { if (ControlBridge.Enabled) { GameManager.Restart(1); Thread.Sleep(Timeout.Infinite); } return; }
                if (ControlBridge.Command(l)) continue;
                if (l != "" && l.StartsWith("/"))
                    ExecuteCommand(l);
            }
        }

        public static bool CheckMySQLConnection()
        {
            if (!SqlDatabaseManager.Initialized)
            {
                int tries = 0;
                TRY:
                try
                {
                    SqlDatabaseManager.Initialize();
                    Out.WriteLine("DarkOrbit is started..", "EMU");
                    return true;
                }
                catch (Exception e)
                {
                    Debug.WriteLine("MYSQL Connection failed: " + e);
                    Out.WriteLine("Bağlantı başarısız: " + SqlDatabaseManager.SERVER + ":" + SqlDatabaseManager.PORT + "/" + SqlDatabaseManager.DB + " - " + e.GetBaseException().Message, "MYSQL", ConsoleColor.Red);
                    if (tries < 6)
                    {
                        Out.WriteLine("Trying to reconnect in .. " + tries + " seconds.");
                        Thread.Sleep(tries * 1000);
                        tries++;
                        goto TRY;
                    } else Environment.Exit(1);
                }
            }
            return false;
        }

        public static void LoadDatabase()
        {
            QueryManager.LoadClans();
            QueryManager.LoadShips();
            QueryManager.LoadMaps();
        }

        public static void InitiateServer()
        {
            JsonConvert.DefaultSettings = () => new JsonSerializerSettings { ObjectCreationHandling = ObjectCreationHandling.Replace };
            Handler.AddCommands();
            Room.AddRooms();
            EventManager.InitiateEvents();
            StartListening();
        }

        public static void StartListening()
        {
            Task.Factory.StartNew(GameServer.StartListening);
            Task.Factory.StartNew(ChatServer.StartListening);
            Task.Factory.StartNew(SocketServer.StartListening);

            Task.Factory.StartNew(TickManager.Tick);
        }

        public static void ExecuteCommand(string txt)
        {
            var packet = txt.Replace("/", "");
            var splitted = packet.Split(' ');
        
            switch (splitted[0])
            {
                case "restart":
                    GameManager.Restart(Convert.ToInt32(splitted[1]));
                    break;
                case "list_players":
                    foreach (var gameSession in GameManager.GameSessions.Values)
                    {
                        if (gameSession != null)
                            Out.WriteLine($"{gameSession.Player.Name} ({gameSession.Player.Id})");
                    }
                    break;
            }        
        }
    }
}
