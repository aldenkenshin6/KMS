namespace KMS_Project.Models.Data_Binding
{
    public class AdminDashboardViewModel
    {
        public int TotalUsers { get; set; }
        public int TotalKnowledgeItems { get; set; }
        public int TotalCategories { get; set; }
        public int TotalActiveSubscriptions { get; set; }
        public int TotalDownloads { get; set; }
        public int TotalBookmarks { get; set; }
        public int TotalLessonsLearned { get; set; }
        public int TotalBestPractices { get; set; }
        public decimal TotalPayments { get; set; }
        public List<Activity_Log> RecentActivities { get; set; } = new List<Activity_Log>();
        
        // Analytics Data
        public List<MonthlyUserData> UserGrowthData { get; set; } = new List<MonthlyUserData>();
        public List<CategoryData> CategoryDistribution { get; set; } = new List<CategoryData>();
        public List<WeeklyActivityData> WeeklyActivity { get; set; } = new List<WeeklyActivityData>();
        public List<WeeklyRevenueData> WeeklyRevenue { get; set; } = new List<WeeklyRevenueData>();
    }

    public class MonthlyUserData
    {
        public string Month { get; set; } = string.Empty;
        public int UserCount { get; set; }
    }

    public class CategoryData
    {
        public string CategoryName { get; set; } = string.Empty;
        public int ItemCount { get; set; }
    }

    public class WeeklyActivityData
    {
        public string Day { get; set; } = string.Empty;
        public int Downloads { get; set; }
        public int Bookmarks { get; set; }
        public int Views { get; set; }
    }

    public class WeeklyRevenueData
    {
        public string Week { get; set; } = string.Empty;
        public decimal Revenue { get; set; }
    }
}
