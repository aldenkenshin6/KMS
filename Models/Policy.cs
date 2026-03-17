using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace KMS_Project.Models
{
    public class Policy
    {
        [Key]
        public int policy_id { get; set; }

        [Required]
        public int created_by_id { get; set; }

        [ForeignKey(nameof(created_by_id))]
        public User? CreatedBy { get; set; }

        [Required]
        public int approved_by_id { get; set; }

        [ForeignKey(nameof(approved_by_id))]
        public User? ApprovedBy { get; set; }

        [MaxLength(200)]
        public string? title { get; set; }

        [MaxLength(1000)]
        public string? content { get; set; }

        [MaxLength(20)]
        public string? version { get; set; }

        [MaxLength(20)]
        public string? status { get; set; }
    }
}
