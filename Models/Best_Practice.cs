using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace KMS_Project.Models
{
    public class Best_Practice
    {
        [Key]
        public int practice_id { get; set; }

        [Required]
        public int created_by_id { get; set; }

        [ForeignKey(nameof(created_by_id))]
        public User? CreatedBy { get; set; }

        [Required]
        public int bookmark_id { get; set; }

        [ForeignKey(nameof(bookmark_id))]
        public Bookmark? Bookmark { get; set; }

        [MaxLength(200)]
        public string? title { get; set; }

        [MaxLength(500)]
        public string? description { get; set; }

        [MaxLength(50)]
        public string? applicability_level { get; set; }

        [MaxLength(20)]
        public string? status { get; set; }
    }
}
