using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Microsoft.Data.Sqlite;

namespace LabOdev2 {
    public class FilmDukkani {
        private List<Film> filmler;
        private List<Kisi> kisiler;
        private List<Kiralama> kiralamalar;

        public FilmDukkani() {
            filmler = new List<Film>();
            kisiler = new List<Kisi>();
            kiralamalar = new List<Kiralama>();
            
            // Initialize database
            DatabaseManager.InitializeDatabase();
            
            // Migrate data from CSV if database is empty
            MigrateDataIfNeeded();
            
            // Load data from database
            FilmleriYukle();
            KiralamalariYukle();
        }

        private void MigrateDataIfNeeded() {
            // Check if database has any films
            using (var connection = DatabaseManager.GetConnection()) {
                connection.Open();
                var command = new SqliteCommand("SELECT COUNT(*) FROM Films", connection);
                var count = (long)command.ExecuteScalar();
                
                // If no films in database, try to migrate from CSV
                if (count == 0) {
                    MigrateFromCSV();
                }
            }
        }

        private void MigrateFromCSV() {
            string filmDosyaYolu = "Filmler.csv";
            string kiralamaDosyaYolu = "Kiralamalar.csv";

            // Migrate films
            if (File.Exists(filmDosyaYolu)) {
                using (var connection = DatabaseManager.GetConnection()) {
                    connection.Open();
                    foreach (var line in File.ReadLines(filmDosyaYolu)) {
                        var parts = line.Split(',');
                        var command = new SqliteCommand(
                            "INSERT INTO Films (Ad, Dil, Sure, Tur, KiralamaDurumu, Ucret) VALUES (@ad, @dil, @sure, @tur, @durum, @ucret)",
                            connection);
                        command.Parameters.AddWithValue("@ad", parts[0]);
                        command.Parameters.AddWithValue("@dil", parts[1]);
                        command.Parameters.AddWithValue("@sure", parts[2]);
                        command.Parameters.AddWithValue("@tur", parts[3]);
                        command.Parameters.AddWithValue("@durum", parts[4]);
                        command.Parameters.AddWithValue("@ucret", decimal.Parse(parts[5]));
                        command.ExecuteNonQuery();
                    }
                }
            }

            // Migrate kiralamalar
            if (File.Exists(kiralamaDosyaYolu)) {
                using (var connection = DatabaseManager.GetConnection()) {
                    connection.Open();
                    foreach (var line in File.ReadLines(kiralamaDosyaYolu)) {
                        var parts = line.Split(',');
                        
                        // First, insert or get Kisi
                        var kisiCommand = new SqliteCommand(
                            "INSERT INTO Kisiler (Ad, Soyad) VALUES (@ad, @soyad); SELECT last_insert_rowid();",
                            connection);
                        kisiCommand.Parameters.AddWithValue("@ad", parts[0]);
                        kisiCommand.Parameters.AddWithValue("@soyad", parts[1]);
                        var kisiId = (long)kisiCommand.ExecuteScalar();

                        // Get Film ID
                        var filmCommand = new SqliteCommand(
                            "SELECT Id FROM Films WHERE Ad = @ad",
                            connection);
                        filmCommand.Parameters.AddWithValue("@ad", parts[2]);
                        var filmId = filmCommand.ExecuteScalar();

                        if (filmId != null) {
                            var kiralamaCommand = new SqliteCommand(
                                "INSERT INTO Kiralamalar (KisiId, FilmId, AlimTarihi, TeslimTarihi) VALUES (@kisiId, @filmId, @alim, @teslim)",
                                connection);
                            kiralamaCommand.Parameters.AddWithValue("@kisiId", kisiId);
                            kiralamaCommand.Parameters.AddWithValue("@filmId", filmId);
                            kiralamaCommand.Parameters.AddWithValue("@alim", parts[3]);
                            kiralamaCommand.Parameters.AddWithValue("@teslim", parts[4]);
                            kiralamaCommand.ExecuteNonQuery();
                        }
                    }
                }
            }
        }

        private void FilmleriYukle() {
            filmler.Clear();
            using (var connection = DatabaseManager.GetConnection()) {
                connection.Open();
                var command = new SqliteCommand("SELECT Id, Ad, Dil, Sure, Tur, KiralamaDurumu, Ucret FROM Films", connection);
                using (var reader = command.ExecuteReader()) {
                    while (reader.Read()) {
                        var film = new Film(
                            reader.GetString(1),
                            reader.GetString(2),
                            reader.GetString(3),
                            reader.GetString(4),
                            reader.GetString(5),
                            reader.GetDecimal(6)
                        ) {
                            Id = reader.GetInt32(0)
                        };
                        filmler.Add(film);
                    }
                }
            }
        }

        private void KiralamalariYukle() {
            kiralamalar.Clear();
            using (var connection = DatabaseManager.GetConnection()) {
                connection.Open();
                var command = new SqliteCommand(@"
                    SELECT k.Id, k.KisiId, k.FilmId, k.AlimTarihi, k.TeslimTarihi,
                           ki.Ad, ki.Soyad,
                           f.Ad, f.Dil, f.Sure, f.Tur, f.KiralamaDurumu, f.Ucret
                    FROM Kiralamalar k
                    JOIN Kisiler ki ON k.KisiId = ki.Id
                    JOIN Films f ON k.FilmId = f.Id", connection);
                
                using (var reader = command.ExecuteReader()) {
                    while (reader.Read()) {
                        var kisi = new Kisi(reader.GetString(5), reader.GetString(6)) {
                            Id = reader.GetInt32(1)
                        };
                        
                        var film = new Film(
                            reader.GetString(7),
                            reader.GetString(8),
                            reader.GetString(9),
                            reader.GetString(10),
                            reader.GetString(11),
                            reader.GetDecimal(12)
                        ) {
                            Id = reader.GetInt32(2)
                        };
                        
                        var kiralama = new Kiralama(
                            kisi,
                            film,
                            DateTime.Parse(reader.GetString(3)),
                            DateTime.Parse(reader.GetString(4))
                        ) {
                            Id = reader.GetInt32(0),
                            KisiId = reader.GetInt32(1),
                            FilmId = reader.GetInt32(2)
                        };
                        
                        kiralamalar.Add(kiralama);
                    }
                }
            }
        }

        public void FilmEkle(Film film) {
            using (var connection = DatabaseManager.GetConnection()) {
                connection.Open();
                var command = new SqliteCommand(
                    "INSERT INTO Films (Ad, Dil, Sure, Tur, KiralamaDurumu, Ucret) VALUES (@ad, @dil, @sure, @tur, @durum, @ucret)",
                    connection);
                command.Parameters.AddWithValue("@ad", film.Ad);
                command.Parameters.AddWithValue("@dil", film.Dil);
                command.Parameters.AddWithValue("@sure", film.Sure);
                command.Parameters.AddWithValue("@tur", film.Tur);
                command.Parameters.AddWithValue("@durum", film.KiralamaDurumu);
                command.Parameters.AddWithValue("@ucret", film.Ucret);
                command.ExecuteNonQuery();
            }
            FilmleriYukle();
        }

        public void FilmSil(string filmAdi) {
            using (var connection = DatabaseManager.GetConnection()) {
                connection.Open();
                var command = new SqliteCommand("DELETE FROM Films WHERE Ad = @ad", connection);
                command.Parameters.AddWithValue("@ad", filmAdi);
                command.ExecuteNonQuery();
            }
            FilmleriYukle();
        }

        public void FilmGuncelle(int index, Film film) {
            if (index >= 0 && index < filmler.Count) {
                var eskiFilm = filmler[index];
                using (var connection = DatabaseManager.GetConnection()) {
                    connection.Open();
                    var command = new SqliteCommand(
                        "UPDATE Films SET Ad = @ad, Dil = @dil, Sure = @sure, Tur = @tur, KiralamaDurumu = @durum, Ucret = @ucret WHERE Id = @id",
                        connection);
                    command.Parameters.AddWithValue("@id", eskiFilm.Id);
                    command.Parameters.AddWithValue("@ad", film.Ad);
                    command.Parameters.AddWithValue("@dil", film.Dil);
                    command.Parameters.AddWithValue("@sure", film.Sure);
                    command.Parameters.AddWithValue("@tur", film.Tur);
                    command.Parameters.AddWithValue("@durum", film.KiralamaDurumu);
                    command.Parameters.AddWithValue("@ucret", film.Ucret);
                    command.ExecuteNonQuery();
                }
                FilmleriYukle();
            }
        }

        public void FilmleriKaydet() {
            // Not needed anymore - database operations are direct
        }

        public void KiralamaEkle(Kiralama kiralama) {
            using (var connection = DatabaseManager.GetConnection()) {
                connection.Open();
                
                // First insert or get Kisi
                var kisiCommand = new SqliteCommand(
                    "INSERT INTO Kisiler (Ad, Soyad) VALUES (@ad, @soyad); SELECT last_insert_rowid();",
                    connection);
                kisiCommand.Parameters.AddWithValue("@ad", kiralama.Kiralayan.Ad);
                kisiCommand.Parameters.AddWithValue("@soyad", kiralama.Kiralayan.Soyad);
                var kisiId = (long)kisiCommand.ExecuteScalar();
                
                // Insert kiralama
                var command = new SqliteCommand(
                    "INSERT INTO Kiralamalar (KisiId, FilmId, AlimTarihi, TeslimTarihi) VALUES (@kisiId, @filmId, @alim, @teslim)",
                    connection);
                command.Parameters.AddWithValue("@kisiId", kisiId);
                command.Parameters.AddWithValue("@filmId", kiralama.KiralananFilm.Id);
                command.Parameters.AddWithValue("@alim", kiralama.AlimTarihi.ToString("yyyy-MM-dd HH:mm:ss"));
                command.Parameters.AddWithValue("@teslim", kiralama.TeslimTarihi.ToString("yyyy-MM-dd HH:mm:ss"));
                command.ExecuteNonQuery();
            }
            KiralamalariYukle();
        }

        public void KiralamaSil(string filmAdi) {
            var kiralama = kiralamalar.FirstOrDefault(k => k.KiralananFilm.Ad == filmAdi);
            if (kiralama != null) {
                using (var connection = DatabaseManager.GetConnection()) {
                    connection.Open();
                    var command = new SqliteCommand("DELETE FROM Kiralamalar WHERE Id = @id", connection);
                    command.Parameters.AddWithValue("@id", kiralama.Id);
                    command.ExecuteNonQuery();
                }
                KiralamalariYukle();
            }
        }

        public void KiralamaGuncelle(int index, Kiralama kiralama) {
            if (index >= 0 && index < kiralamalar.Count) {
                var eskiKiralama = kiralamalar[index];
                using (var connection = DatabaseManager.GetConnection()) {
                    connection.Open();
                    var command = new SqliteCommand(
                        "UPDATE Kiralamalar SET AlimTarihi = @alim, TeslimTarihi = @teslim WHERE Id = @id",
                        connection);
                    command.Parameters.AddWithValue("@id", eskiKiralama.Id);
                    command.Parameters.AddWithValue("@alim", kiralama.AlimTarihi.ToString("yyyy-MM-dd HH:mm:ss"));
                    command.Parameters.AddWithValue("@teslim", kiralama.TeslimTarihi.ToString("yyyy-MM-dd HH:mm:ss"));
                    command.ExecuteNonQuery();
                }
                KiralamalariYukle();
            }
        }

        private void KiralamalariKaydet() {
            // Not needed anymore - database operations are direct
        }

        public List<Film> FilmleriGetir() {
            return filmler;
        }

        public List<Kiralama> KiralamalariGetir() {
            return kiralamalar;
        }
    }
}
