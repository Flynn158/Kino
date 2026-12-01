namespace CinemaDb;

public record Movie(int Id, string Title, int DurationMinutes, string AgeRating);

public record Hall(int Id, string Name, int Rows, int SeatsPerRow)
{
    public int TotalSeats => Rows * SeatsPerRow;
}
public record Screening(
    int Id,
    int MovieId,
    string MovieTitle,
    int HallId,
    string HallName,
    DateTime StartTime,
    decimal Price
);
public record Ticket(
    int Id,
    int ScreeningId,
    int RowNumber,
    int SeatNumber,
    string BuyerName,
    DateTime PurchasedAt
);