using System.Data.SQLite;

using H2.Server.Android.Services.Files;

namespace H2.Server.Android.Database
{
    public static class SqliteProcess
    {
        private static readonly string DatabaseDirectory =
            AppStoragePathService.Default.GetPath(
                "Database"
            );

        private static readonly string DeviceDatabasePath =
            Path.Combine(
                DatabaseDirectory,
                "Device.db"
            );

        private static readonly string H2PHONEDatabasePath =
            Path.Combine(
                DatabaseDirectory,
                "H2PHONEDB.db"
            );


        public static SQLiteConnection GetDeviceConnection()
        {
            if (!File.Exists(DeviceDatabasePath))
            {
                throw new FileNotFoundException(
                    "Không tìm thấy database Device: " +
                    DeviceDatabasePath
                );
            }

            return CreateConnection(
                DeviceDatabasePath
            );
        }


        public static SQLiteConnection GetConnection()
        {
            return GetDeviceConnection();
        }


        public static SQLiteConnection GetH2PHONEDBConnection()
        {
            EnsureH2PHONEDatabaseExists();

            return CreateConnection(
                H2PHONEDatabasePath
            );
        }

        public static string GetDeviceDatabasePath()
        {
            return DeviceDatabasePath;
        }

        public static string GetH2PHONEDatabasePath()
        {
            EnsureH2PHONEDatabaseExists();

            return H2PHONEDatabasePath;
        }

        private static SQLiteConnection CreateConnection(
            string databasePath
        )
        {
            return new SQLiteConnection(
                $"Data Source={databasePath};" +
                "Version=3;" +
                "Foreign Keys=True;"
            );
        }

        private static void EnsureH2PHONEDatabaseExists()
        {
            Directory.CreateDirectory(
                DatabaseDirectory
            );

            if (!File.Exists(H2PHONEDatabasePath))
            {
                SQLiteConnection.CreateFile(
                    H2PHONEDatabasePath
                );
            }
        }
    }
}
