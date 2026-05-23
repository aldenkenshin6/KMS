using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace KMS_Project.Models
{
    public class Activity_Log
    {
        [Key]
        public int log_id { get; set; }

        [Required]
        public int user_id { get; set; }

        [ForeignKey(nameof(user_id))]
        public User? User { get; set; }

        [MaxLength(255)]
        public string? action { get; set; }

        [MaxLength(205)]
        public string? description { get; set; }

        [Column(TypeName = "datetime2")]
        public DateTime log_date { get; set; }
    }
}
