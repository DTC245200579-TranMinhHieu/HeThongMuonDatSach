using System.Net;
using System.Net.Http.Json;

var apiBaseUrl = args.Length > 0 ? args[0] : "http://localhost:5000";

using var http = new HttpClient
{
    BaseAddress = new Uri(apiBaseUrl)
};

try
{
    // Bước 1: Lấy danh sách sách
    var books = await http.GetFromJsonAsync<List<BookDto>>("/books");
    Console.WriteLine("=== DANH SACH SACH ===");
    foreach (var book in books ?? [])
    {
        Console.WriteLine($"- [{book.Id}] {book.Title} ({book.Author}) | Kha dung: {book.AvailableCopies}/{book.TotalCopies}");
    }

    var selectedBookId = books?.FirstOrDefault()?.Id ?? 1;

    // Bước 2: Gọi chi tiết sách đã chọn (Bài tập 3 của Bài 2)
    Console.WriteLine($"\n=== CHI TIET SACH ID = {selectedBookId} ===");
    var bookDetailResponse = await http.GetAsync($"/books/{selectedBookId}");
    if (bookDetailResponse.IsSuccessStatusCode)
    {
        var bookDetail = await bookDetailResponse.Content.ReadFromJsonAsync<BookDto>();
        Console.WriteLine($"Ten: {bookDetail?.Title} | Tac gia: {bookDetail?.Author} | Con lai: {bookDetail?.AvailableCopies}/{bookDetail?.TotalCopies}");
    }
    else
    {
        await PrintApiErrorAsync(bookDetailResponse);
    }

    // Bước 3: Gửi yêu cầu đặt mượn hợp lệ
    Console.WriteLine("\n=== TAO YEU CAU DAT MUON ===");
    var createRequest = new CreateReservationRequest(UserId: "SV001", BookId: selectedBookId);
    var createResponse = await http.PostAsJsonAsync("/reservations", createRequest);

    if (createResponse.StatusCode != HttpStatusCode.Created)
    {
        await PrintApiErrorAsync(createResponse);
        return;
    }

    var createdReservation = await createResponse.Content.ReadFromJsonAsync<ReservationDto>();
    Console.WriteLine($"Da tao yeu cau dat muon: {createdReservation?.Id}");
    Console.WriteLine($"Trang thai ban dau: {createdReservation?.Status}");

    // Bước 4: Đọc lại chi tiết yêu cầu vừa tạo
    var detail = await http.GetFromJsonAsync<ReservationDto>($"/reservations/{createdReservation?.Id}");
    Console.WriteLine($"Doc lai yeu cau: User={detail?.UserId}, BookId={detail?.BookId}, Status={detail?.Status}");

    // Bước 5: Chủ động gửi yêu cầu SAI để quan sát lỗi 400 BadRequest
    Console.WriteLine("\n=== THU GUI DU LIEU SAI (400) ===");
    var invalidResponse = await http.PostAsJsonAsync(
        "/reservations",
        new CreateReservationRequest(UserId: "", BookId: 0));
    Console.WriteLine($"Ma trang thai: {(int)invalidResponse.StatusCode} {invalidResponse.StatusCode}");
    await PrintApiErrorAsync(invalidResponse);

    // Bước 6: Chủ động gọi sách không tồn tại để quan sát lỗi 404 NotFound (Bài tập 4 của Bài 2)
    Console.WriteLine("\n=== THU GOI SACH KHONG TON TAI (404) ===");
    var notFoundResponse = await http.GetAsync("/books/999");
    Console.WriteLine($"Ma trang thai: {(int)notFoundResponse.StatusCode} {notFoundResponse.StatusCode}");
    await PrintApiErrorAsync(notFoundResponse);
}
catch (Exception ex)
{
    Console.WriteLine($"Loi ket noi toi API: {ex.Message}");
}

static async Task PrintApiErrorAsync(HttpResponseMessage response)
{
    if (response.IsSuccessStatusCode)
    {
        return;
    }

    var error = await response.Content.ReadFromJsonAsync<ApiError>();
    Console.WriteLine($"{error?.Code}: {error?.Message}");
}

// ===== DTOs (khớp với hợp đồng API) =====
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