var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

// Dữ liệu mẫu trong bộ nhớ (bám sát Đề tài 20)
var books = new List<BookDto>
{
    new(1, "Clean Code", "Robert C. Martin", TotalCopies: 5, AvailableCopies: 3),
    new(2, "Designing Data-Intensive Applications", "Martin Kleppmann", TotalCopies: 4, AvailableCopies: 2),
    new(3, "Patterns of Enterprise Application Architecture", "Martin Fowler", TotalCopies: 2, AvailableCopies: 0)
};

var reservations = new List<ReservationDto>();

// Endpoint kiểm tra trạng thái service
app.MapGet("/", () => Results.Ok(new
{
    service = "Library.Api",
    status = "running"
}));

// 1. Lấy danh sách sách (hỗ trợ lọc tùy chọn qua query string ?keyword=...)
app.MapGet("/books", (string? keyword) =>
{
    var result = string.IsNullOrWhiteSpace(keyword)
        ? books
        : books.Where(b =>
            b.Title.Contains(keyword.Trim(), StringComparison.OrdinalIgnoreCase) ||
            b.Author.Contains(keyword.Trim(), StringComparison.OrdinalIgnoreCase))
          .ToList();

    return Results.Ok(result);
});

// 2. Lấy chi tiết sách và số bản đang khả dụng (có ràng buộc :int)
app.MapGet("/books/{id:int}", (int id) =>
{
    var book = books.FirstOrDefault(b => b.Id == id);
    return book is null
        ? Results.NotFound(new ApiError("BOOK_NOT_FOUND", $"Khong tim thay sach co Id = {id}."))
        : Results.Ok(book);
});

// 3. Gửi yêu cầu đặt mượn sách
app.MapPost("/reservations", (CreateReservationRequest request) =>
{
    if (request.BookId <= 0 || string.IsNullOrWhiteSpace(request.UserId))
    {
        return Results.BadRequest(new ApiError(
            "INVALID_RESERVATION",
            "Du lieu dat muon khong hop le (can BookId > 0 va UserId khong de trong)."));
    }

    var book = books.FirstOrDefault(b => b.Id == request.BookId);
    if (book is null)
    {
        return Results.NotFound(new ApiError(
            "BOOK_NOT_FOUND",
            $"Khong tim thay sach co Id = {request.BookId}."));
    }

    var reservation = new ReservationDto(
        Id: Guid.NewGuid(),
        UserId: request.UserId.Trim(),
        BookId: request.BookId,
        Status: "Pending",
        CreatedAt: DateTimeOffset.UtcNow);

    reservations.Add(reservation);

    // Trả về 201 Created kèm header Location trỏ tới endpoint đọc lại tài nguyên vừa tạo
    return Results.Created($"/reservations/{reservation.Id}", reservation);
});

// 4. Tra cứu trạng thái một yêu cầu đặt mượn (có ràng buộc :guid)
app.MapGet("/reservations/{id:guid}", (Guid id) =>
{
    var reservation = reservations.FirstOrDefault(r => r.Id == id);
    return reservation is null
        ? Results.NotFound(new ApiError("RESERVATION_NOT_FOUND", $"Khong tim thay yeu cau dat muon co Id = {id}."))
        : Results.Ok(reservation);
});

// 5. Tra cứu danh sách sách đang mượn hoặc đã đặt của một người dùng
app.MapGet("/users/{userId}/reservations", (string userId) =>
{
    if (string.IsNullOrWhiteSpace(userId))
    {
        return Results.BadRequest(new ApiError("INVALID_USER_ID", "UserId khong duoc de trong."));
    }

    var userReservations = reservations
        .Where(r => string.Equals(r.UserId, userId.Trim(), StringComparison.OrdinalIgnoreCase))
        .ToList();

    return Results.Ok(userReservations);
});

app.Run();

// ===== DTOs (Data Transfer Objects) =====
public sealed record BookDto(
    int Id,
    string Title,
    string Author,
    int TotalCopies,
    int AvailableCopies);

public sealed record CreateReservationRequest(
    string UserId,
    int BookId);

public sealed record ReservationDto(
    Guid Id,
    string UserId,
    int BookId,
    string Status,
    DateTimeOffset CreatedAt);

public sealed record ApiError(
    string Code,
    string Message);