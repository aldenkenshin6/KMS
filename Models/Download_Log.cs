using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace KMS_Project.Models
{
    public class Download_Log
    {
        [Key]
        public int download_id { get; set; }

        [Required]
        public int user_id { get; set; }

        [ForeignKey(nameof(user_id))]
        public User? User { get; set; }

        [Required]
        public int knowledge_id { get; set; }

        [ForeignKey(nameof(knowledge_id))]
        public Knowledge_Item? Knowledge_Item { get; set; }

        [Column(TypeName = "date")]
        public DateTime download_date { get; set; }
    }
}
