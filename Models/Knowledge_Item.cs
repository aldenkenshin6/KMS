using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace KMS_Project.Models
{
    public class Knowledge_Item
    {
        [Key]
        public int knowledge_id { get; set; }

        [Required]
        public int user_id { get; set; }

        [ForeignKey(nameof(user_id))]
        public User? Users { get; set; }

        [MaxLength(50)]
        public string? title { get; set; }

        [MaxLength(255)]
        public string? description { get; set; }

        [MaxLength(50)]
        public string? content_type { get; set; }

        [MaxLength(250)]
        public string? file_path { get; set; }

        [MaxLength(20)]
        public string? status { get; set; }

        [Column(TypeName = "date")]
        public DateTime created_at { get; set; }

        [Required]
        public int category_id { get; set; }

        [ForeignKey(nameof(category_id))]
        public Category? Category { get; set; }
        
    }
}
