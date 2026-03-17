using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace KMS_Project.Models
{
    public class Payment
    {
        [Key]
        public int payment_id { get; set; }

        [Required]
        public int subscription_id { get; set; }

        [ForeignKey(nameof(subscription_id))]
        public Subscription? Subscription { get; set; }

        [Column(TypeName = "decimal(10,2)")]
        public decimal amount { get; set; }

        [MaxLength(50)]
        public string? payment_method { get; set; }

        [Column(TypeName = "date")]
        public DateTime payment_date { get; set; }

        [MaxLength(20)]
        public string? payment_status { get; set; }
    }
}
