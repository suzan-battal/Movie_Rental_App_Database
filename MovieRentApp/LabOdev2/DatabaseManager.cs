using Microsoft.Data.Sqlite;
using System;
using System.IO;

namespace LabOdev2 {
    public class DatabaseManager {
        private static readonly string DatabasePath = Path.Combine(
            AppDomain.CurrentDomain.BaseDirectory, 
            "MovieRental.db"
        );
        
        private static readonly string ConnectionString = $"Data Source={DatabasePath}";

        public static SqliteConnection GetConnection() {
            return new SqliteConnection(ConnectionString);
        }

        public static void InitializeDatabase() {
            using (var connection = GetConnection()) {
                connection.Open();

                // Films tablosu
                var createFilmsTable = @"
                    CREATE TABLE IF NOT EXISTS Films (
                        Id INTEGER PRIMARY KEY AUTOINCREMENT,
                        Ad TEXT NOT NULL,
                        Dil TEXT,
                        Sure TEXT,
                        Tur TEXT,
                        KiralamaDurumu TEXT,
                        Ucret REAL
                    )";

                using (var command = new SqliteCommand(createFilmsTable, connection)) {
                    command.ExecuteNonQuery();
                }

                // Kisiler tablosu
                var createKisilerTable = @"
                    CREATE TABLE IF NOT EXISTS Kisiler (
                        Id INTEGER PRIMARY KEY AUTOINCREMENT,
                        Ad TEXT NOT NULL,
                        Soyad TEXT NOT NULL
                    )";

                using (var command = new SqliteCommand(createKisilerTable, connection)) {
                    command.ExecuteNonQuery();
                }

                // Kiralamalar tablosu
                var createKiralamalarTable = @"
                    CREATE TABLE IF NOT EXISTS Kiralamalar (
                        Id INTEGER PRIMARY KEY AUTOINCREMENT,
                        KisiId INTEGER,
                        FilmId INTEGER,
                        AlimTarihi TEXT,
                        TeslimTarihi TEXT,
                        FOREIGN KEY (KisiId) REFERENCES Kisiler(Id),
                        FOREIGN KEY (FilmId) REFERENCES Films(Id)
                    )";

                using (var command = new SqliteCommand(createKiralamalarTable, connection)) {
                    command.ExecuteNonQuery();
                }
            }
        }

        public static bool DatabaseExists() {
            return File.Exists(DatabasePath);
        }
    }
}
