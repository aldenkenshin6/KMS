using System.ComponentModel.DataAnnotations;

namespace KMS_Project.Models
{
    public class Category
    {
        [Key]
        public int category_id { get; set; }

        [MaxLength(50)]
        public string? category_name { get; set; }

        [MaxLength(20)]
        public string? status { get; set; } = "Active";
    }
}
