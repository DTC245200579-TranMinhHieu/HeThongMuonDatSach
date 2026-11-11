using System.Net.Http.Json;

// Nhận địa chỉ API từ tham số dòng lệnh, mặc định là http://localhost:5000
var apiBaseUrl = args.Length > 0 ? args[0] : "http://localhost:5000";

using var http = new HttpClient
{
    BaseAddress = new Uri(apiBaseUrl)
};

try
{
    // 1. Lấy danh sách sách
    Console.WriteLine("=== DANH SACH SACH TRONG THU VIEN ===");
    var books = await http.GetFromJsonAsync<List<Book>>("/books");
    foreach (var b in books ?? [])
    {
        Console.WriteLine($"- [{b.Id}] {b.Title} ({b.Author}) | Kha dung: {b.AvailableCopies}/{b.TotalCopies}");
    }

    // 2. Gửi yêu cầu đặt mượn sách
    Console.WriteLine("\n=== GUI YEU CAU DAT MUON ===");
    var req = new CreateReservationRequest(UserId: "SV001", BookId: 1);
    var response = await http.PostAsJsonAsync("/reservations", req);
    response.EnsureSuccessStatusCode();

    var created = await response.Content.ReadFromJsonAsync<Reservation>();
    Console.WriteLine($"Da tao yeu cau dat muon! Ma: {created?.Id}");
    Console.WriteLine($"Trang thai hien tai: {created?.Status}");

    // 3. Tra cứu lại danh sách đặt mượn của SV001
    Console.WriteLine("\n=== DANH SACH DAT MUON CUA SV001 ===");
    var userReservations = await http.GetFromJsonAsync<List<Reservation>>("/users/SV001/reservations");
    foreach (var r in userReservations ?? [])
    {
        Console.WriteLine($"- Ma: {r.Id} | Sach Id: {r.BookId} | Trang thai: {r.Status}");
    }
}
catch (Exception ex)
{
    Console.WriteLine($"Loi giao tiep voi API: {ex.Message}");
}

// Các record có cấu trúc khớp với JSON của Library.Api
public sealed record Book(int Id, string Title, string Author, int TotalCopies, int AvailableCopies);
public sealed record CreateReservationRequest(string UserId, int BookId);
public sealed record Reservation(Guid Id, string UserId, int BookId, string Status, DateTimeOffset CreatedAt);