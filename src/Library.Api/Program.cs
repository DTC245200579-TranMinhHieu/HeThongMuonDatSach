var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

// Dữ liệu mẫu trong bộ nhớ (bám sát yêu cầu tối thiểu: sách, số bản khả dụng, yêu cầu đặt mượn)
var books = new List<Book>
{
    new(1, "Clean Code", "Robert C. Martin", TotalCopies: 5, AvailableCopies: 3),
    new(2, "Designing Data-Intensive Applications", "Martin Kleppmann", TotalCopies: 4, AvailableCopies: 2),
    new(3, "Patterns of Enterprise Application Architecture", "Martin Fowler", TotalCopies: 2, AvailableCopies: 0)
};

var reservations = new List<Reservation>();

// Endpoint kiểm tra API đang chạy
app.MapGet("/", () => Results.Ok(new
{
    service = "Library.Api",
    status = "running"
}));

// 1. Tra cứu danh sách sách
app.MapGet("/books", () => Results.Ok(books));

// 2. Tra cứu chi tiết sách & số bản khả dụng
app.MapGet("/books/{id:int}", (int id) =>
{
    var book = books.FirstOrDefault(b => b.Id == id);
    return book is not null
        ? Results.Ok(book)
        : Results.NotFound(new { message = $"Không tìm thấy sách có Id = {id}" });
});

// 3. Gửi yêu cầu đặt mượn sách (lát cắt đầu tiên ghi nhận trạng thái Pending)
app.MapPost("/reservations", (CreateReservationRequest request) =>
{
    if (request.BookId <= 0 || string.IsNullOrWhiteSpace(request.UserId))
    {
        return Results.BadRequest(new { message = "Dữ liệu đặt mượn không hợp lệ (cần BookId > 0 và UserId)." });
    }

    var book = books.FirstOrDefault(b => b.Id == request.BookId);
    if (book is null)
    {
        return Results.NotFound(new { message = $"Không tìm thấy sách có Id = {request.BookId}" });
    }

    var reservation = new Reservation(
        Id: Guid.NewGuid(),
        UserId: request.UserId.Trim(),
        BookId: request.BookId,
        Status: "Pending", // Các trạng thái của đề tài: Pending, Reserved, Rejected, Borrowed, Returned
        CreatedAt: DateTimeOffset.UtcNow
    );

    reservations.Add(reservation);
    return Results.Created($"/reservations/{reservation.Id}", reservation);
});

// 4. Tra cứu trạng thái một yêu cầu đặt mượn
app.MapGet("/reservations/{id:guid}", (Guid id) =>
{
    var res = reservations.FirstOrDefault(r => r.Id == id);
    return res is not null
        ? Results.Ok(res)
        : Results.NotFound(new { message = $"Không tìm thấy yêu cầu đặt mượn có Id = {id}" });
});

// 5. Tra cứu danh sách sách đã đặt/đang mượn của một người dùng
app.MapGet("/users/{userId}/reservations", (string userId) =>
{
    var userReservations = reservations
        .Where(r => string.Equals(r.UserId, userId, StringComparison.OrdinalIgnoreCase))
        .ToList();

    return Results.Ok(userReservations);
});

app.Run();

// Các kiểu dữ liệu (DTO / Record) trao đổi qua HTTP
public sealed record Book(int Id, string Title, string Author, int TotalCopies, int AvailableCopies);
public sealed record CreateReservationRequest(string UserId, int BookId);
public sealed record Reservation(Guid Id, string UserId, int BookId, string Status, DateTimeOffset CreatedAt);