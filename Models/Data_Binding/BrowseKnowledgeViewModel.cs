using KMS_Project.Models;

namespace KMS_Project.Models.Data_Binding
{
    public class BrowseKnowledgeViewModel
    {
        public List<Knowledge_Item> KnowledgeItems { get; set; } = new List<Knowledge_Item>();
        public List<Best_Practice> BestPractices { get; set; } = new List<Best_Practice>();
        public List<Lesson_Learned> LessonsLearned { get; set; } = new List<Lesson_Learned>();
        public bool HasActiveSubscription { get; set; }
        public int DownloadCount { get; set; }
    }
}
