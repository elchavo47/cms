using System;
using System.IO;
using System.Reflection;
namespace Ow.Utils
{
    class Logger
    {
        private static readonly object Sync = new object();
        public static void Log(string fileName, string message)
        {
            Out.WriteLine(message, fileName);
            try
            {
                lock (Sync)
                {
                    var path = Path.Combine(Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location), "logs");
                    Directory.CreateDirectory(path);
                    File.AppendAllText(Path.Combine(path, fileName + "_" + DateTime.Now.ToString("dd.MM.yyyy") + ".txt"),
                        "[" + DateTime.Now.ToString("dd.MM.yyyy HH:mm:ss") + "] " + message + Environment.NewLine);
                }
            }
            catch (Exception e) { Out.WriteLine("Log yazılamadı: " + e.Message, "ERROR"); }
        }
    }
}
