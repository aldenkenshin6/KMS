using Microsoft.EntityFrameworkCore;
using KMS_Project.Models;


namespace KMS_Project.Services
{
    // INherits
    public class KMS_Context : DbContext
    {
        public KMS_Context(DbContextOptions<KMS_Context> options)
            : base(options)
        {

        }
       
        public DbSet<User> Users { get; set; }
        public DbSet<Role> Roles { get; set; }
        public DbSet<Activity_Log> Activity_Logs { get; set; }
        public DbSet<Best_Practice> Best_Practices { get; set; }
        public DbSet<Bookmark> Bookmarks { get; set; }
        public DbSet<Category> Categories { get; set; }
        public DbSet<Download_Log> Download_Logs { get; set; }
        public DbSet<Knowledge_Item> Knowledge_Items { get; set; }
        public DbSet<Lesson_Learned> Lesson_Learneds { get; set; }
        public DbSet<Notification> Notifications { get; set; }
        public DbSet<Payment> Payments { get; set; }
        public DbSet<Policy> Policies { get; set; }
        public DbSet<Subscription> Subscriptions { get; set; }
        public DbSet<Subscription_Plan> Subscription_Plans { get; set; }

    }
}
