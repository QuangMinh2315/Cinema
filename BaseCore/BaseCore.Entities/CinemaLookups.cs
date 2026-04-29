using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BaseCore.Entities
{
    [Table("roles")]
    public class CinemaRole
    {
        [Key]
        [Column("role_id")]
        public byte RoleId { get; set; }

        [Column("role_name")]
        public string RoleName { get; set; } = "";

        [Column("description")]
        public string? Description { get; set; }
    }

    [Table("hall_types")]
    public class CinemaHallType
    {
        [Key]
        [Column("hall_type_id")]
        public byte HallTypeId { get; set; }

        [Column("type_name")]
        public string TypeName { get; set; } = "";

        [Column("description")]
        public string? Description { get; set; }

        [Column("surcharge_pct")]
        public decimal SurchargePct { get; set; }
    }

    [Table("seat_types")]
    public class CinemaSeatType
    {
        [Key]
        [Column("seat_type_id")]
        public byte SeatTypeId { get; set; }

        [Column("type_name")]
        public string TypeName { get; set; } = "";

        [Column("description")]
        public string? Description { get; set; }

        [Column("price_modifier")]
        public decimal PriceModifier { get; set; }
    }

    [Table("day_types")]
    public class CinemaDayType
    {
        [Key]
        [Column("day_type_id")]
        public byte DayTypeId { get; set; }

        [Column("type_name")]
        public string TypeName { get; set; } = "";

        [Column("description")]
        public string? Description { get; set; }
    }

    [Table("genres")]
    public class CinemaGenre
    {
        [Key]
        [Column("genre_id")]
        public int GenreId { get; set; }

        [Column("genre_name")]
        public string GenreName { get; set; } = "";
    }

    [Table("countries")]
    public class CinemaCountry
    {
        [Key]
        [Column("country_id")]
        public int CountryId { get; set; }

        [Column("country_name")]
        public string CountryName { get; set; } = "";

        [Column("country_code")]
        public string? CountryCode { get; set; }
    }

    [Table("payment_methods")]
    public class CinemaPaymentMethod
    {
        [Key]
        [Column("method_id")]
        public byte MethodId { get; set; }

        [Column("method_name")]
        public string MethodName { get; set; } = "";

        [Column("provider")]
        public string? Provider { get; set; }

        [Column("logo_url")]
        public string? LogoUrl { get; set; }

        [Column("is_active")]
        public bool IsActive { get; set; } = true;
    }
}
