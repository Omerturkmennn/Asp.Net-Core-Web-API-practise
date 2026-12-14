namespace Entities1.DTO
{
    // Kitap + kategori bilgisi. Entity (Book) doğrudan döndürülürse Book -> Category -> Books -> Category ...
    // şeklinde sonsuz döngü oluşur ve JSON serileştirme hata verir; bu yüzden DTO kullanılır.
    public record BookDtoWithDetails
    {
        public int Id { get; init; }
        public string Title { get; init; } = string.Empty;
        public int Price { get; init; }
        public int CategoryId { get; init; }
        public string? CategoryName { get; init; }
    }
}
