using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace KMS_Project.Models
{
    public class User
    {
        [Key]
        public int user_id { get; set; }
        
        [Required]
        public int role_id { get; set; }

        [ForeignKey(nameof(role_id))]
        public Role? Roles { get; set; }

        [MaxLength(50)]
        public string? AuthProvider { get; set; }

        [MaxLength(150)]
        public string? ExternalId { get; set; }

        [MaxLength(50)]
        public string? email { get; set; }

        [MaxLength(100)]
        public string? password { get; set; } // confirm password

        [MaxLength(50)]
        public string? full_name { get; set; }

        [MaxLength(50)]
        public string? status { get; set; }

        [MaxLength(20)]
        public string? phone_number { get; set; }

        public bool mfa_enabled { get; set; } = false;

        [Column(TypeName = "date")]
        public DateTime created_at { get; set; }

        [MaxLength(255)]
        public string? ResetToken { get; set; }

        public DateTime? ResetTokenExpiration { get; set; }

    }
}
