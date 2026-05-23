namespace KMS_Project.Services
{
    public interface ISmsService
    {
        Task SendSmsAsync(string number, string message);
    }
}
