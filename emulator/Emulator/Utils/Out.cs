using System;
using System.Diagnostics;
using System.IO;
using System.Text;
namespace Ow.Utils
{
    class Out
    {
        private static readonly object OutputSync = new object();

        public static void WriteLine(string message, string header = "", ConsoleColor color = ConsoleColor.Gray)
        {
            var line = "[" + DateTime.Now.ToString("dd.MM.yyyy HH:mm:ss") + "][" + header + "] - " + message;
            Debug.WriteLine(line);
            try
            {
                lock (OutputSync)
                {
                    using (var writer = new StreamWriter(Console.OpenStandardOutput(), new UTF8Encoding(false), 4096, true))
                    {
                        writer.WriteLine(line);
                        writer.Flush();
                    }
                }
            }
            catch (IOException) { }
            catch (ObjectDisposedException) { }
        }
    }
}
