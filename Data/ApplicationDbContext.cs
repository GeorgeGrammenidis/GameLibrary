namespace GameLibrary.Data
{
    using Microsoft.EntityFrameworkCore;
    using GameLibrary.Models;
    using GameLibrary.Models;
    using System.Collections.Generic;

    public class ApplicationDbContext : DbContext
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options) { }

        public DbSet<User> Users { get; set; }
        public DbSet<Game> Games { get; set; }
        public DbSet<Bucket_List> bucket_list { get; set; }
        public DbSet<Rate> Rates { get; set; }
        public DbSet<Favorite> Favorites { get; set; }
        public DbSet<Request> Requests { get; set; }
        public DbSet<Friendship> Friendships { get; set; }


        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<Bucket_List>()
                .HasKey(b => new { b.user_id, b.game_id });
            modelBuilder.Entity<Rate>()
                .HasKey(r => new { r.user_id, r.game_id });
            modelBuilder.Entity<Favorite>()
                .HasKey(f => new { f.user_id, f.game_id });
            modelBuilder.Entity<Request>()
        .       HasKey(r => new { r.sender_id, r.receiver_id });
            modelBuilder.Entity<Friendship>()
                .HasKey(f => new { f.user_id, f.friend_id });

        }
    }
}