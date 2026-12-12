using MySql.Data.MySqlClient;
using System;
using System.Configuration;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Ow.Managers.MySQLManager
{
    static class SqlDatabaseManager
    {
        public static string SERVER = ConfigurationManager.AppSettings["Database.Host"] ?? "127.0.0.1";
        public static string UID = ConfigurationManager.AppSettings["Database.User"] ?? "root";
        public static string PWD = ConfigurationManager.AppSettings["Database.Password"] ?? "";
        public static string DB = ConfigurationManager.AppSettings["Database.Name"] ?? "server";
        public static uint PORT = LoadPort();
        public static bool Initialized = false;

        public static void Initialize()
        {
            GenerateConnectionString();

            using (var client = GetClient())
            {
                client.ExecuteNonQuery("SELECT 1");
                Initialized = true;
            }
        }

        public static SqlDatabaseClient GetClient()
        {
            var Connection = new MySqlConnection(GenerateConnectionString());
            Connection.Open();
            return new SqlDatabaseClient(Connection);
        }

        public static string GenerateConnectionString()
        {
            if (ConnectionString == "")
            {
                MySqlConnectionStringBuilder ConnectionStringBuilder = new MySqlConnectionStringBuilder();
                ConnectionStringBuilder.Server = SERVER;
                ConnectionStringBuilder.Port = PORT;
                ConnectionStringBuilder.UserID = UID;
                ConnectionStringBuilder.Password = PWD;
                ConnectionStringBuilder.Database = DB;
                ConnectionStringBuilder.ConvertZeroDateTime = true;
                ConnectionStringBuilder.Pooling = true;
                ConnectionStringBuilder.MaximumPoolSize = 100;
                ConnectionStringBuilder.SslMode = MySqlSslMode.None;
                ConnectionString = ConnectionStringBuilder.ToString();
            }
            return ConnectionString;
        }

        public static string ConnectionString = "";

        private static uint LoadPort()
        {
            uint configuredPort;
            return UInt32.TryParse(ConfigurationManager.AppSettings["Database.Port"], out configuredPort) && configuredPort > 0 && configuredPort <= 65535 ? configuredPort : 3306;
        }

    }
}
