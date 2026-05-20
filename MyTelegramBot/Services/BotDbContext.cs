using Microsoft.EntityFrameworkCore;
using MyTelegramBot.Models;

namespace MyTelegramBot.Services
{
    public class BotDbContext : DbContext
    {
        public DbSet<User> Users { get; set; }
        public DbSet<FavoritePhoto> Favorites { get; set; }

        public BotDbContext()
        {
            Database.EnsureCreated();
        }

        protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
        {
            optionsBuilder.UseSqlite("Data Source=bot_database.db");
        }
    }
}