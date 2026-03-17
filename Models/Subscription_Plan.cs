using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace KMS_Project.Models
{
    public class Subscription_Plan
    {
        [Key]
        public int plan_id { get; set; }

        [MaxLength(100)]
        public string? plan_name { get; set; }

        [Column(TypeName = "decimal(10,2)")]
        public decimal price { get; set; }

        [MaxLength(50)]
        public string? duration { get; set; }

        [MaxLength(255)]
        public string? description { get; set; }
    }
}
