using System.ComponentModel.DataAnnotations;

namespace MyTelegramBot.Models
{
    public class FavoritePhoto
    {
        [Key]
        public int Id { get; set; }
        public long ChatId { get; set; }
        public string? PhotoId { get; set; }
        public string? Url { get; set; }
        public string? Query { get; set; }
    }
}