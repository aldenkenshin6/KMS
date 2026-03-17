using KMS_Project.Models;

namespace KMS_Project.Models.Data_Binding
{
    public class StudentDashboardViewModel
    {
        public int BookmarkCount { get; set; }
        public int DownloadCount { get; set; }
        public int ActivityCount { get; set; }
        public List<Knowledge_Item> RecentKnowledgeItems { get; set; } = new List<Knowledge_Item>();
        public List<Activity_Log> RecentActivities { get; set; } = new List<Activity_Log>();
        public List<Best_Practice> BestPractices { get; set; } = new List<Best_Practice>();
        public List<Lesson_Learned> LessonsLearned { get; set; } = new List<Lesson_Learned>();
    }
}
