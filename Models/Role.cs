using System.ComponentModel.DataAnnotations;

namespace KMS_Project.Models
{
    public class Role
    {
        [Key]
        public int role_id { get; set; }

        [MaxLength(50)]
        public string? role_name { get; set; }

    }
}
