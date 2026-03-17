using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace KMS_Project.Models
{
    public class Bookmark
    {
        [Key]
        public int bookmark_id { get; set; }

        [Required]
        public int user_id { get; set; }

        [ForeignKey(nameof(user_id))]
        public User? User { get; set; }

        [Required]
        public int knowledge_id { get; set; }

        [ForeignKey(nameof(knowledge_id))]
        public Knowledge_Item? Knowledge_Item { get; set; }
    }
}
