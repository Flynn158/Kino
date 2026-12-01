using CinemaDb;

Console.OutputEncoding = System.Text.Encoding.UTF8;
var db = new DbContext("cinema.db");

while (true)
{
    Console.WriteLine("\nкино");
    Console.WriteLine("1 Список фильмов");
    Console.WriteLine("2 Добавить фильм");
    Console.WriteLine("3 Список залов");
    Console.WriteLine("4 Добавить зал");
    Console.WriteLine("5 Расписание сеансов");
    Console.WriteLine("6 Добавить сеанс");
    Console.WriteLine("7 Купить билет (схема зала)");
    Console.WriteLine("8 Проданные билеты на сеанс");
    Console.WriteLine("0 Выход");
    Console.Write("Выберите пункт: ");

    var choice = Console.ReadLine()?.Trim();
    Console.WriteLine();

    switch (choice)
    {
        case "1":
            ShowMovies();
            break;
        case "2":
            AddMovie();
            break;
        case "3":
            ShowHalls();
            break;
        case "4":
            AddHall();
            break;
        case "5":
            ShowScreenings();
            break;
        case "6":
            AddScreening();
            break;
        case "7":
            BuyTicket();
            break;
        case "8":
            ShowScreeningTickets();
            break;
        case "0":
            return;
        default:
            Console.WriteLine("Неизвестный пункт меню.");
            break;
    }
}

void ShowMovies()
{
    var movies = db.GetMovies();
    if (movies.Count == 0) { Console.WriteLine("Фильмов пока нет."); return; }
    foreach (var m in movies)
        Console.WriteLine($"[{m.Id}] {m.Title} — {m.DurationMinutes} мин. ({m.AgeRating})");
}

void AddMovie()
{
    Console.Write("Название фильма: ");
    var title = (Console.ReadLine() ?? "").Trim();
    if (string.IsNullOrWhiteSpace(title)) { Console.WriteLine("Название не может быть пустым."); return; }

    Console.Write("Длительность (мин): ");
    if (!int.TryParse(Console.ReadLine(), out var duration) || duration <= 0)
    { Console.WriteLine("Некорректная длительность."); return; }

    Console.Write("Возрастной рейтинг (например, 16+): ");
    var rating = (Console.ReadLine() ?? "").Trim();
    if (string.IsNullOrWhiteSpace(rating)) rating = "0+";

    var id = db.AddMovie(title, duration, rating);
    Console.WriteLine($"Фильм добавлен с ID {id}.");
}

void ShowHalls()
{
    var halls = db.GetHalls();
    if (halls.Count == 0) { Console.WriteLine("Залов пока нет."); return; }
    foreach (var h in halls)
        Console.WriteLine($"[{h.Id}] {h.Name} — {h.Rows} рядов x {h.SeatsPerRow} мест (всего {h.TotalSeats})");
}

void AddHall()
{
    Console.Write("Название зала: ");
    var name = (Console.ReadLine() ?? "").Trim();
    if (string.IsNullOrWhiteSpace(name)) { Console.WriteLine("Название не может быть пустым."); return; }

    Console.Write("Количество рядов: ");
    if (!int.TryParse(Console.ReadLine(), out var rows) || rows <= 0)
    { Console.WriteLine("Некорректное число рядов."); return; }

    Console.Write("Мест в ряду: ");
    if (!int.TryParse(Console.ReadLine(), out var seats) || seats <= 0)
    { Console.WriteLine("Некорректное число мест."); return; }

    try
    {
        var id = db.AddHall(name, rows, seats);
        Console.WriteLine($"Зал добавлен с ID {id}.");
    }
    catch
    {
        Console.WriteLine("Не удалось добавить зал (возможно, зал с таким названием уже существует).");
    }
}

void ShowScreenings()
{
    var screenings = db.GetScreenings();
    if (screenings.Count == 0) { Console.WriteLine("Сеансов пока нет."); return; }
    foreach (var s in screenings)
        Console.WriteLine($"{s.Id} {s.StartTime:dd.MM.yyyy HH:mm}  {s.MovieTitle}  {s.HallName}  {s.Price:0.##}");
}

void AddScreening()
{
    ShowMovies();
    Console.Write("ID фильма: ");
    if (!int.TryParse(Console.ReadLine(), out var movieId)) { Console.WriteLine("Некорректный ID."); return; }

    ShowHalls();
    Console.Write("ID зала: ");
    if (!int.TryParse(Console.ReadLine(), out var hallId)) { Console.WriteLine("Некорректный ID."); return; }

    Console.Write("Дата и время (гггг-ММ-дд ЧЧ:мм): ");
    if (!DateTime.TryParse(Console.ReadLine(), out var startTime))
    { Console.WriteLine("Некорректный формат даты/времени."); return; }

    Console.Write("Цена билета: ");
    if (!decimal.TryParse(Console.ReadLine(), out var price) || price < 0)
    { Console.WriteLine("Некорректная цена."); return; }

    try
    {
        var id = db.AddScreening(movieId, hallId, startTime, price);
        Console.WriteLine($"Сеанс создан с ID {id}.");
    }
    catch
    {
        Console.WriteLine("Ошибка создания сеанса (проверьте ID фильма и зала).");
    }
}
void BuyTicket()
{
    ShowScreenings();
    Console.Write("Выберите ID сеанса: ");
    if (!int.TryParse(Console.ReadLine(), out var screeningId)) { Console.WriteLine("Некорректный ID."); return; }

    var screening = db.GetScreeningById(screeningId);
    if (screening is null) { Console.WriteLine("Сеанс не найден."); return; }

    var hall = db.GetHallById(screening.HallId);
    if (hall is null) { Console.WriteLine("Зал не найден."); return; }

    var occupied = db.GetOccupiedSeats(screeningId);
    Console.WriteLine($"\nСхема зала «{hall.Name}» (  — свободно, X — занято):");
    for (int r = 1; r <= hall.Rows; r++)
    {
        Console.Write($"Ряд {r,2}: ");
        for (int s = 1; s <= hall.SeatsPerRow; s++)
        {
            var mark = occupied.Contains((r, s)) ? "X" : "  ";
            Console.Write($"{s}:{mark} ");
        }
        Console.WriteLine();
    }

    Console.Write("Номер ряда: ");
    if (!int.TryParse(Console.ReadLine(), out var row)) { Console.WriteLine("Некорректный ряд."); return; }

    Console.Write("Номер места: ");
    if (!int.TryParse(Console.ReadLine(), out var seat)) { Console.WriteLine("Некорректное место."); return; }

    Console.Write("Имя покупателя: ");
    var buyer = (Console.ReadLine() ?? "").Trim();
    if (string.IsNullOrWhiteSpace(buyer)) buyer = "Гость";

    var result = db.BuyTicket(screeningId, row, seat, buyer);
    Console.WriteLine(result.Message);
}

void ShowScreeningTickets()
{
    ShowScreenings();
    Console.Write("Введите ID сеанса: ");
    if (!int.TryParse(Console.ReadLine(), out var screeningId)) { Console.WriteLine("Некорректный ID."); return; }

    var tickets = db.GetTicketsByScreening(screeningId);
    if (tickets.Count == 0) { Console.WriteLine("На этот сеанс билетов ещё нет."); return; }

    foreach (var t in tickets)
        Console.WriteLine($"Билет #{t.Id} Ряд {t.RowNumber}, место {t.SeatNumber}  {t.BuyerName}  {t.PurchasedAt:dd.MM HH:mm}");
}