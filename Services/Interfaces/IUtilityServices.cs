namespace UniLMS.API.Services.Interfaces;

public interface IEmailService
{
    Task SendOtpAsync(string email, string otpCode);
    Task SendNotificationAsync(string email, string subject, string body);
}

public interface IFileStorageService
{
    Task<(string url, string hash)> UploadAsync(IFormFile file, string bucket, string folder);
    Task DeleteAsync(string filePath, string bucket);
}
