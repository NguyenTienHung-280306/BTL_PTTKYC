using System.Threading.Tasks;

namespace QuanLyBangCapChungChi.Services.Interfaces
{
    public interface IEmailService
    {
        Task<(bool Success, string Message)> SendEmailAsync(string toEmail, string toName, string subject, string bodyText, string? bodyHtml = null);
    }
}
