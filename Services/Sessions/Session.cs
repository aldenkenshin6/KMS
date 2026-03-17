namespace KMS_Project.Services.Sessions
{
    public class Session
    {
        private readonly IHttpContextAccessor _httpContextAccessor;
        private ISession HttpSession => _httpContextAccessor.HttpContext.Session;

        public Session(IHttpContextAccessor httpContextAccessor)
        {
            _httpContextAccessor = httpContextAccessor;
        }
        public int? UserId 
        {
            get => HttpSession.GetInt32(nameof(UserId)); 
            set => HttpSession.SetInt32(nameof(UserId), value ?? 0);
        }
        public string? FullName 
        { 
            get => HttpSession.GetString(nameof(FullName));
            set => HttpSession.SetString(nameof(FullName), value ?? "");
        }
        public string? Email 
        {
            get => HttpSession.GetString(nameof(Email));
            set => HttpSession.SetString(nameof(Email), value ?? "");
        }
        public string? Role 
        {
            get => HttpSession.GetString(nameof(Role));
            set => HttpSession.SetString(nameof(Role), value ?? "");
        }
        public bool IsLogin => !string.IsNullOrEmpty(Role);

        public void Set(string? fullname, string? email, int? userid, string? role)
        {
            FullName = fullname;
            Email = email;
            UserId = userid;
            Role = role;
        }

        public void Logout()
        {
            HttpSession.Clear();
        }
        
    }
}
