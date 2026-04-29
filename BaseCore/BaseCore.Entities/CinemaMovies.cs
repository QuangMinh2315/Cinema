using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BaseCore.Entities
{
    [Table("movies")]
    public class CinemaMovie
    {
        [Key]
        [Column("movie_id")]
        public int MovieId { get; set; }

        [Column("title")]
        public string Title { get; set; } = "";

        [Column("title_en")]
        public string? TitleEn { get; set; }

        [Column("country_id")]
        public int? CountryId { get; set; }

        [Column("duration_mins")]
        public short DurationMins { get; set; }

        [Column("release_date")]
        public DateTime? ReleaseDate { get; set; }

        [Column("end_date")]
        public DateTime? EndDate { get; set; }

        [Column("age_rating")]
        public string AgeRating { get; set; } = "P";

        [Column("status")]
        public string Status { get; set; } = "coming_soon";

        [Column("synopsis")]
        public string? Synopsis { get; set; }

        [Column("director")]
        public string? Director { get; set; }

        [Column("cast_members")]
        public string? CastMembers { get; set; }

        [Column("language")]
        public string? Language { get; set; }

        [Column("subtitle")]
        public string? Subtitle { get; set; }

        [Column("poster_url")]
        public string? PosterUrl { get; set; }

        [Column("banner_url")]
        public string? BannerUrl { get; set; }

        [Column("trailer_url")]
        public string? TrailerUrl { get; set; }

        [Column("imdb_rating")]
        public decimal? ImdbRating { get; set; }

        [Column("created_at")]
        public DateTime CreatedAt { get; set; }

        [Column("updated_at")]
        public DateTime UpdatedAt { get; set; }
    }

    [Table("movie_genres")]
    public class CinemaMovieGenre
    {
        [Column("movie_id")]
        public int MovieId { get; set; }

        [Column("genre_id")]
        public int GenreId { get; set; }
    }

    [Table("showtimes")]
    public class CinemaShowtime
    {
        [Key]
        [Column("showtime_id")]
        public int ShowtimeId { get; set; }

        [Column("movie_id")]
        public int MovieId { get; set; }

        [Column("hall_id")]
        public int HallId { get; set; }

        [Column("start_time")]
        public DateTime StartTime { get; set; }

        [Column("end_time")]
        public DateTime EndTime { get; set; }

        [Column("language_type")]
        public string LanguageType { get; set; } = "subtitled";

        [Column("is_special")]
        public bool IsSpecial { get; set; }

        [Column("status")]
        public string Status { get; set; } = "scheduled";

        [Column("created_at")]
        public DateTime CreatedAt { get; set; }
    }

    [Table("ticket_prices")]
    public class CinemaTicketPrice
    {
        [Key]
        [Column("price_id")]
        public int PriceId { get; set; }

        [Column("cinema_id")]
        public int CinemaId { get; set; }

        [Column("hall_type_id")]
        public byte HallTypeId { get; set; }

        [Column("seat_type_id")]
        public byte SeatTypeId { get; set; }

        [Column("day_type_id")]
        public byte DayTypeId { get; set; }

        [Column("time_slot")]
        public string TimeSlot { get; set; } = "all_day";

        [Column("base_price")]
        public decimal BasePrice { get; set; }

        [Column("effective_from")]
        public DateTime EffectiveFrom { get; set; }

        [Column("effective_to")]
        public DateTime? EffectiveTo { get; set; }
    }
}
