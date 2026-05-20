using System;
using System.ComponentModel.DataAnnotations;

namespace MyTelegramBot.Models
{
    public class User
    {
        [Key]
        public long ChatId { get; set; }
        public string? Username { get; set; }
        public DateTime JoinedAt { get; set; } = DateTime.UtcNow;
    }
}