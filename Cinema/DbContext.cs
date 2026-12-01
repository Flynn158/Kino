using Microsoft.Data.Sqlite;
using System;

namespace CinemaDb;
public class DbContext
{
    private readonly string _connectionString;

    public DbContext(string dbPath = "cinema.db")
    {
        _connectionString = $"Data Source={dbPath}";
        InitializeDatabase();
    }
    private SqliteConnection CreateConnection()
    {
        var conn = new SqliteConnection(_connectionString);
        conn.Open();
        using var pragma = conn.CreateCommand();
        pragma.CommandText = "PRAGMA foreign_keys = ON;";
        pragma.ExecuteNonQuery();
        return conn;
    }
    private void InitializeDatabase()
    {
        using var conn = CreateConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = """
            CREATE TABLE IF NOT EXISTS Movies (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                Title TEXT NOT NULL,
                DurationMinutes INTEGER NOT NULL,
                AgeRating TEXT NOT NULL
            );

            CREATE TABLE IF NOT EXISTS Halls (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                Name TEXT NOT NULL UNIQUE,
                Rows INTEGER NOT NULL,
                SeatsPerRow INTEGER NOT NULL
            );

            CREATE TABLE IF NOT EXISTS Screenings (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                MovieId INTEGER NOT NULL,
                HallId INTEGER NOT NULL,
                StartTime TEXT NOT NULL,
                Price REAL NOT NULL,
                FOREIGN KEY (MovieId) REFERENCES Movies(Id) ON DELETE CASCADE,
                FOREIGN KEY (HallId) REFERENCES Halls(Id) ON DELETE CASCADE
            );

            CREATE TABLE IF NOT EXISTS Tickets (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                ScreeningId INTEGER NOT NULL,
                RowNumber INTEGER NOT NULL,
                SeatNumber INTEGER NOT NULL,
                BuyerName TEXT NOT NULL,
                PurchasedAt TEXT NOT NULL,
                FOREIGN KEY (ScreeningId) REFERENCES Screenings(Id) ON DELETE CASCADE,
                UNIQUE (ScreeningId, RowNumber, SeatNumber)
            );
            """;
        cmd.ExecuteNonQuery();
        SeedIfEmpty(conn);
    }
    private static void SeedIfEmpty(SqliteConnection conn)
    {
        using var check = conn.CreateCommand();
        check.CommandText = "SELECT COUNT(*) FROM Movies;";
        var count = (long)(check.ExecuteScalar() ?? 0L);
        if (count > 0) return;

        using var seed = conn.CreateCommand();
        seed.CommandText = """
            INSERT INTO Movies (Title, DurationMinutes, AgeRating) VALUES
                ('Интерстеллар', 169, '12+'),
                ('Начало', 148, '12+');

            INSERT INTO Halls (Name, Rows, SeatsPerRow) VALUES
                ('Зал 1 (IMAX)', 5, 8),
                ('Зал 2 (Комфорт)', 4, 6);

            INSERT INTO Screenings (MovieId, HallId, StartTime, Price) VALUES
                (1, 1, '2026-12-02 18:30', 450.0),
                (2, 2, '2026-12-02 20:15', 350.0);
            """;
        seed.ExecuteNonQuery();
    }
    public int AddMovie(string title, int durationMinutes, string ageRating)
    {
        using var conn = CreateConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = """
            INSERT INTO Movies (Title, DurationMinutes, AgeRating)
            VALUES ($title, $duration, $rating);
            SELECT last_insert_rowid();
            """;
        cmd.Parameters.AddWithValue("$title", title);
        cmd.Parameters.AddWithValue("$duration", durationMinutes);
        cmd.Parameters.AddWithValue("$rating", ageRating);
        return Convert.ToInt32(cmd.ExecuteScalar());
    }
    public List<Movie> GetMovies()
    {
        var list = new List<Movie>();
        using var conn = CreateConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT Id, Title, DurationMinutes, AgeRating FROM Movies ORDER BY Id;";
        using var reader = cmd.ExecuteReader();
        while (reader.Read())
        {
            list.Add(new Movie(
                reader.GetInt32(0),
                reader.GetString(1),
                reader.GetInt32(2),
                reader.GetString(3)
            ));
        }
        return list;
    }
    public int AddHall(string name, int rows, int seatsPerRow)
    {
        using var conn = CreateConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = """
            INSERT INTO Halls (Name, Rows, SeatsPerRow)
            VALUES ($name, $rows, $seats);
            SELECT last_insert_rowid();
            """;
        cmd.Parameters.AddWithValue("$name", name);
        cmd.Parameters.AddWithValue("$rows", rows);
        cmd.Parameters.AddWithValue("$seats", seatsPerRow);
        return Convert.ToInt32(cmd.ExecuteScalar());
    }
    public List<Hall> GetHalls()
    {
        var list = new List<Hall>();
        using var conn = CreateConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT Id, Name, Rows, SeatsPerRow FROM Halls ORDER BY Id;";
        using var reader = cmd.ExecuteReader();
        while (reader.Read())
        {
            list.Add(new Hall(
                reader.GetInt32(0),
                reader.GetString(1),
                reader.GetInt32(2),
                reader.GetInt32(3)
            ));
        }
        return list;
    }
    public int AddScreening(int movieId, int hallId, DateTime startTime, decimal price)
    {
        using var conn = CreateConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = """
            INSERT INTO Screenings (MovieId, HallId, StartTime, Price)
            VALUES ($movieId, $hallId, $startTime, $price);
            SELECT last_insert_rowid();
            """;
        cmd.Parameters.AddWithValue("$movieId", movieId);
        cmd.Parameters.AddWithValue("$hallId", hallId);
        cmd.Parameters.AddWithValue("$startTime", startTime.ToString("yyyy-MM-dd HH:mm"));
        cmd.Parameters.AddWithValue("$price", (double)price);
        return Convert.ToInt32(cmd.ExecuteScalar());
    }

    public List<Screening> GetScreenings()
    {
        var list = new List<Screening>();
        using var conn = CreateConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = """
            SELECT s.Id, s.MovieId, m.Title, s.HallId, h.Name, s.StartTime, s.Price
            FROM Screenings s
            JOIN Movies m ON m.Id = s.MovieId
            JOIN Halls h ON h.Id = s.HallId
            ORDER BY s.StartTime;
            """;
        using var reader = cmd.ExecuteReader();
        while (reader.Read())
        {
            list.Add(new Screening(
                reader.GetInt32(0),
                reader.GetInt32(1),
                reader.GetString(2),
                reader.GetInt32(3),
                reader.GetString(4),
                DateTime.Parse(reader.GetString(5)),
                Convert.ToDecimal(reader.GetDouble(6))
            ));
        }
        return list;
    }

    public Screening? GetScreeningById(int screeningId)
    {
        using var conn = CreateConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = """
            SELECT s.Id, s.MovieId, m.Title, s.HallId, h.Name, s.StartTime, s.Price
            FROM Screenings s
            JOIN Movies m ON m.Id = s.MovieId
            JOIN Halls h ON h.Id = s.HallId
            WHERE s.Id = $id;
            """;
        cmd.Parameters.AddWithValue("$id", screeningId);
        using var reader = cmd.ExecuteReader();
        if (!reader.Read()) return null;

        return new Screening(
            reader.GetInt32(0),
            reader.GetInt32(1),
            reader.GetString(2),
            reader.GetInt32(3),
            reader.GetString(4),
            DateTime.Parse(reader.GetString(5)),
            Convert.ToDecimal(reader.GetDouble(6))
        );
    }
    public Hall? GetHallById(int hallId)
    {
        using var conn = CreateConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT Id, Name, Rows, SeatsPerRow FROM Halls WHERE Id = $id;";
        cmd.Parameters.AddWithValue("$id", hallId);
        using var reader = cmd.ExecuteReader();
        if (!reader.Read()) return null;
        return new Hall(reader.GetInt32(0), reader.GetString(1), reader.GetInt32(2), reader.GetInt32(3));
    }
    public HashSet<(int Row, int Seat)> GetOccupiedSeats(int screeningId)
    {
        var occupied = new HashSet<(int Row, int Seat)>();
        using var conn = CreateConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT RowNumber, SeatNumber FROM Tickets WHERE ScreeningId = $screeningId;";
        cmd.Parameters.AddWithValue("$screeningId", screeningId);
        using var reader = cmd.ExecuteReader();
        while (reader.Read())
        {
            occupied.Add((reader.GetInt32(0), reader.GetInt32(1)));
        }
        return occupied;
    }
    public (bool Ok, string Message) BuyTicket(int screeningId, int row, int seat, string buyerName)
    {
        var screening = GetScreeningById(screeningId);
        if (screening is null)
            return (false, "Сеанс не найден.");

        var hall = GetHallById(screening.HallId);
        if (hall is null)
            return (false, "Зал не найден.");

        if (row < 1 || row > hall.Rows || seat < 1 || seat > hall.SeatsPerRow)
            return (false, $"Некорректное место. В зале рядов: 1..{hall.Rows}, мест в ряду: 1..{hall.SeatsPerRow}.");

        try
        {
            using var conn = CreateConnection();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = """
                INSERT INTO Tickets (ScreeningId, RowNumber, SeatNumber, BuyerName, PurchasedAt)
                VALUES ($screeningId, $row, $seat, $buyer, $now);
                """;
            cmd.Parameters.AddWithValue("$screeningId", screeningId);
            cmd.Parameters.AddWithValue("$row", row);
            cmd.Parameters.AddWithValue("$seat", seat);
            cmd.Parameters.AddWithValue("$buyer", buyerName);
            cmd.Parameters.AddWithValue("$now", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
            cmd.ExecuteNonQuery();
            return (true, $"Билет оформлен! {screening.MovieTitle} ({screening.StartTime:dd.MM HH:mm}), ряд {row}, место {seat}, цена {screening.Price}.");
        }
        catch (SqliteException ex) when (ex.SqliteExtendedErrorCode == 2067) // SQLITE_CONSTRAINT_UNIQUE
        {
            return (false, $"Место (ряд {row}, место {seat}) на этот сеанс уже продано.");
        }
    }
    public List<Ticket> GetTicketsByScreening(int screeningId)
    {
        var list = new List<Ticket>();
        using var conn = CreateConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = """
            SELECT Id, ScreeningId, RowNumber, SeatNumber, BuyerName, PurchasedAt
            FROM Tickets
            WHERE ScreeningId = $screeningId
            ORDER BY RowNumber, SeatNumber;
            """;
        cmd.Parameters.AddWithValue("$screeningId", screeningId);
        using var reader = cmd.ExecuteReader();
        while (reader.Read())
        {
            list.Add(new Ticket(
                reader.GetInt32(0),
                reader.GetInt32(1),
                reader.GetInt32(2),
                reader.GetInt32(3),
                reader.GetString(4),
                DateTime.Parse(reader.GetString(5))
            ));
        }
        return list;
    }
}