using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BaseCore.Entities
{
    [Table("concession_categories")]
    public class CinemaConcessionCategory
    {
        [Key]
        [Column("cat_id")]
        public byte CatId { get; set; }

        [Column("cat_name")]
        public string CatName { get; set; } = "";
    }

    [Table("concession_items")]
    public class CinemaConcessionItem
    {
        [Key]
        [Column("item_id")]
        public int ItemId { get; set; }

        [Column("cat_id")]
        public byte CatId { get; set; }

        [Column("item_name")]
        public string ItemName { get; set; } = "";

        [Column("description")]
        public string? Description { get; set; }

        [Column("price")]
        public decimal Price { get; set; }

        [Column("image_url")]
        public string? ImageUrl { get; set; }

        [Column("is_available")]
        public bool IsAvailable { get; set; } = true;
    }
}
