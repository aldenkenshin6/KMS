using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace KMS_Project.Models
{
    public class Subscription
    {
        [Key]
        public int subscription_id { get; set; }

        [Required]
        public int user_id { get; set; }

        [ForeignKey(nameof(user_id))]
        public User? User { get; set; }

        [Required]
        public int plan_id { get; set; }

        [ForeignKey(nameof(plan_id))]
        public Subscription_Plan? Subscription_Plan { get; set; }

        [Column(TypeName = "date")]
        public DateTime start_date { get; set; }

        [Column(TypeName = "date")]
        public DateTime end_date { get; set; }

        [MaxLength(20)]
        public string? status { get; set; }
    }
}
