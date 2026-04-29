using BaseCore.Entities;
using Microsoft.EntityFrameworkCore;

namespace BaseCore.Repository
{
    public class MySqlDbContext : DbContext
    {
        public MySqlDbContext(DbContextOptions<MySqlDbContext> options) : base(options)
        {
        }

        public DbSet<CinemaRole> CinemaRoles { get; set; }
        public DbSet<CinemaUser> CinemaUsers { get; set; }
        public DbSet<CinemaChain> CinemaChains { get; set; }
        public DbSet<Cinema> Cinemas { get; set; }
        public DbSet<CinemaHallType> CinemaHallTypes { get; set; }
        public DbSet<CinemaHall> CinemaHalls { get; set; }
        public DbSet<CinemaSeatType> CinemaSeatTypes { get; set; }
        public DbSet<CinemaSeat> CinemaSeats { get; set; }
        public DbSet<CinemaGenre> CinemaGenres { get; set; }
        public DbSet<CinemaCountry> CinemaCountries { get; set; }
        public DbSet<CinemaMovie> CinemaMovies { get; set; }
        public DbSet<CinemaMovieGenre> CinemaMovieGenres { get; set; }
        public DbSet<CinemaShowtime> CinemaShowtimes { get; set; }
        public DbSet<CinemaDayType> CinemaDayTypes { get; set; }
        public DbSet<CinemaTicketPrice> CinemaTicketPrices { get; set; }
        public DbSet<CinemaConcessionCategory> CinemaConcessionCategories { get; set; }
        public DbSet<CinemaConcessionItem> CinemaConcessionItems { get; set; }
        public DbSet<CinemaBooking> CinemaBookings { get; set; }
        public DbSet<CinemaTicket> CinemaTickets { get; set; }
        public DbSet<CinemaBookingConcession> CinemaBookingConcessions { get; set; }
        public DbSet<CinemaPaymentMethod> CinemaPaymentMethods { get; set; }
        public DbSet<CinemaPayment> CinemaPayments { get; set; }
        public DbSet<CinemaPromotion> CinemaPromotions { get; set; }
        public DbSet<CinemaPromoUsage> CinemaPromoUsages { get; set; }
        public DbSet<CinemaSeatLock> CinemaSeatLocks { get; set; }
        public DbSet<CinemaReview> CinemaReviews { get; set; }
        public DbSet<CinemaNotification> CinemaNotifications { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            ConfigureCinemaBooking(modelBuilder);
        }

        private static void ConfigureCinemaBooking(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<CinemaMovieGenre>().HasKey(e => new { e.MovieId, e.GenreId });

            modelBuilder.Entity<CinemaRole>().HasIndex(e => e.RoleName).IsUnique();
            modelBuilder.Entity<CinemaUser>().HasIndex(e => e.Email).IsUnique();
            modelBuilder.Entity<CinemaUser>().HasIndex(e => e.Phone);
            modelBuilder.Entity<CinemaHallType>().HasIndex(e => e.TypeName).IsUnique();
            modelBuilder.Entity<CinemaSeatType>().HasIndex(e => e.TypeName).IsUnique();
            modelBuilder.Entity<CinemaHall>().HasIndex(e => new { e.CinemaId, e.HallName }).IsUnique();
            modelBuilder.Entity<CinemaSeat>().HasIndex(e => new { e.HallId, e.SeatCode }).IsUnique();
            modelBuilder.Entity<CinemaSeat>().HasIndex(e => new { e.HallId, e.RowLabel });
            modelBuilder.Entity<CinemaGenre>().HasIndex(e => e.GenreName).IsUnique();
            modelBuilder.Entity<CinemaShowtime>().HasIndex(e => new { e.MovieId, e.StartTime });
            modelBuilder.Entity<CinemaShowtime>().HasIndex(e => new { e.HallId, e.StartTime });
            modelBuilder.Entity<CinemaDayType>().HasIndex(e => e.TypeName).IsUnique();
            modelBuilder.Entity<CinemaBooking>().HasIndex(e => e.BookingCode).IsUnique();
            modelBuilder.Entity<CinemaBooking>().HasIndex(e => e.UserId);
            modelBuilder.Entity<CinemaBooking>().HasIndex(e => e.ShowtimeId);
            modelBuilder.Entity<CinemaBooking>().HasIndex(e => new { e.Status, e.CreatedAt });
            modelBuilder.Entity<CinemaTicket>().HasIndex(e => e.QrCode).IsUnique();
            modelBuilder.Entity<CinemaTicket>().HasIndex(e => new { e.BookingId, e.SeatId }).IsUnique();
            modelBuilder.Entity<CinemaTicketPrice>().HasIndex(e => new { e.CinemaId, e.HallTypeId, e.SeatTypeId, e.DayTypeId, e.TimeSlot });
            modelBuilder.Entity<CinemaConcessionItem>().HasIndex(e => e.CatId);
            modelBuilder.Entity<CinemaPayment>().HasIndex(e => e.BookingId);
            modelBuilder.Entity<CinemaPayment>().HasIndex(e => e.TransactionRef);
            modelBuilder.Entity<CinemaPromotion>().HasIndex(e => e.PromoCode).IsUnique();
            modelBuilder.Entity<CinemaPromoUsage>().HasIndex(e => new { e.PromoId, e.UserId });
            modelBuilder.Entity<CinemaSeatLock>().HasIndex(e => new { e.ShowtimeId, e.SeatId }).IsUnique();
            modelBuilder.Entity<CinemaReview>().HasIndex(e => new { e.MovieId, e.UserId }).IsUnique();
            modelBuilder.Entity<CinemaReview>().HasIndex(e => e.MovieId);
            modelBuilder.Entity<CinemaNotification>().HasIndex(e => new { e.UserId, e.IsRead });

            modelBuilder.Entity<CinemaUser>().Property(e => e.RoleId).HasDefaultValue((byte)1);
            modelBuilder.Entity<CinemaUser>().Property(e => e.IsActive).HasDefaultValue(true);
            modelBuilder.Entity<CinemaUser>().Property(e => e.CreatedAt).HasDefaultValueSql("GETUTCDATE()");
            modelBuilder.Entity<CinemaUser>().Property(e => e.UpdatedAt).HasDefaultValueSql("GETUTCDATE()");
            modelBuilder.Entity<Cinema>().Property(e => e.IsActive).HasDefaultValue(true);

            modelBuilder.Entity<CinemaHallType>().Property(e => e.SurchargePct).HasPrecision(5, 2);
            modelBuilder.Entity<CinemaSeatType>().Property(e => e.PriceModifier).HasPrecision(8, 2);
            modelBuilder.Entity<Cinema>().Property(e => e.Latitude).HasPrecision(10, 7);
            modelBuilder.Entity<Cinema>().Property(e => e.Longitude).HasPrecision(10, 7);
            modelBuilder.Entity<CinemaMovie>().Property(e => e.ImdbRating).HasPrecision(3, 1);
            modelBuilder.Entity<CinemaTicketPrice>().Property(e => e.BasePrice).HasPrecision(10, 2);
            modelBuilder.Entity<CinemaConcessionItem>().Property(e => e.Price).HasPrecision(10, 2);
            modelBuilder.Entity<CinemaBooking>().Property(e => e.TotalAmount).HasPrecision(12, 2);
            modelBuilder.Entity<CinemaBooking>().Property(e => e.DiscountAmount).HasPrecision(12, 2);
            modelBuilder.Entity<CinemaBooking>().Property(e => e.FinalAmount).HasPrecision(12, 2);
            modelBuilder.Entity<CinemaTicket>().Property(e => e.Price).HasPrecision(10, 2);
            modelBuilder.Entity<CinemaBookingConcession>().Property(e => e.UnitPrice).HasPrecision(10, 2);
            modelBuilder.Entity<CinemaBookingConcession>().Property(e => e.Subtotal).HasPrecision(10, 2);
            modelBuilder.Entity<CinemaPayment>().Property(e => e.Amount).HasPrecision(12, 2);
            modelBuilder.Entity<CinemaPayment>().Property(e => e.RefundAmount).HasPrecision(12, 2);
            modelBuilder.Entity<CinemaPromotion>().Property(e => e.DiscountValue).HasPrecision(10, 2);
            modelBuilder.Entity<CinemaPromotion>().Property(e => e.MinOrderAmt).HasPrecision(10, 2);
            modelBuilder.Entity<CinemaPromotion>().Property(e => e.MaxDiscount).HasPrecision(10, 2);
        }
    }
}
