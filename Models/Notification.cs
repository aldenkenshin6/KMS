using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace KMS_Project.Models
{
    public class Notification
    {
        [Key]
        public int notification_id { get; set; }

        [Required]
        public int user_id { get; set; }

        [ForeignKey(nameof(user_id))]
        public User? User { get; set; }

        [Required]
        [MaxLength(200)]
        public string? title { get; set; }

        [MaxLength(500)]
        public string? message { get; set; }

        [MaxLength(50)]
        public string? type { get; set; } // "Archive", "Update", "Delete", etc.

        [MaxLength(100)]
        public string? related_item_type { get; set; } // "Lesson_Learned", "Best_Practice", etc.

        public int? related_item_id { get; set; }

        public bool is_read { get; set; } = false;

        public DateTime created_at { get; set; }
    }
}
