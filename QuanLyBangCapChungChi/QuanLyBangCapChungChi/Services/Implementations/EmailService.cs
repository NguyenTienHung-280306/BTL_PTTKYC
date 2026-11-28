using System.Net;
using System.Net.Mail;
using System.Text;
using QuanLyBangCapChungChi.Services.Interfaces;

namespace QuanLyBangCapChungChi.Services.Implementations
{
    public class EmailService : IEmailService
    {
        private readonly IConfiguration _config;
        private readonly ILogger<EmailService> _logger;

        public EmailService(IConfiguration config, ILogger<EmailService> logger)
        {
            _config = config;
            _logger = logger;
        }

        public async Task<(bool Success, string Message)> SendEmailAsync(string toEmail, string toName, string subject, string bodyText, string? bodyHtml = null)
        {
            if (string.IsNullOrWhiteSpace(toEmail))
                return (false, "Địa chỉ email người nhận trống.");

            var host = _config["EmailSettings:SmtpHost"] ?? "smtp.gmail.com";
            var portStr = _config["EmailSettings:SmtpPort"] ?? "587";
            int.TryParse(portStr, out int port);
            if (port <= 0) port = 587;

            var senderEmail = _config["EmailSettings:SenderEmail"] ?? "khaothi.quanlychungchi@gmail.com";
            var senderName = _config["EmailSettings:SenderName"] ?? "Hội Đồng Khảo Thí & Đảm Bảo Chất Lượng";
            var username = _config["EmailSettings:Username"] ?? "";
            var password = _config["EmailSettings:Password"] ?? "";
            var enableSsl = bool.TryParse(_config["EmailSettings:EnableSsl"], out var ssl) ? ssl : true;

            // Luôn lưu bản sao email gửi đi vào thư mục wwwroot/sent-emails để kiểm tra và đối soát
            try
            {
                var emailDir = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "sent-emails");
                Directory.CreateDirectory(emailDir);
                var safeEmail = toEmail.Replace("@", "_").Replace(".", "_");
                var filename = $"{DateTime.Now:yyyyMMdd_HHmmss}_{safeEmail}.txt";
                var logContent = $"TO: {toName} <{toEmail}>\nDATE: {DateTime.Now:dd/MM/yyyy HH:mm:ss}\nSUBJECT: {subject}\n\n{bodyText}";
                await File.WriteAllTextAsync(Path.Combine(emailDir, filename), logContent, Encoding.UTF8);
            }
            catch { }

            // Nếu người dùng chưa điền Username/Password trong appsettings.json
            if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password))
            {
                _logger.LogWarning($"[EmailService] Chưa điền Username/Password SMTP trong appsettings.json. Đã lưu nội dung email vào cơ sở dữ liệu và thư mục đối soát.");
                return (false, "Chưa điền Mật khẩu ứng dụng (App Password) trong file appsettings.json. Nội dung email hẹn ngày lấy bằng đã được lưu trên hệ thống để cán bộ đối soát.");
            }

            try
            {
                using var mail = new MailMessage();
                mail.From = new MailAddress(senderEmail, senderName, Encoding.UTF8);
                mail.To.Add(new MailAddress(toEmail.Trim(), toName?.Trim() ?? toEmail, Encoding.UTF8));
                mail.Subject = subject;
                mail.SubjectEncoding = Encoding.UTF8;

                if (!string.IsNullOrWhiteSpace(bodyHtml))
                {
                    mail.Body = bodyHtml;
                    mail.IsBodyHtml = true;
                }
                else
                {
                    mail.Body = bodyText;
                    mail.IsBodyHtml = false;
                }
                mail.BodyEncoding = Encoding.UTF8;

                using var smtp = new SmtpClient(host, port)
                {
                    EnableSsl = enableSsl,
                    UseDefaultCredentials = false,
                    Credentials = new NetworkCredential(username.Trim(), password.Trim()),
                    DeliveryMethod = SmtpDeliveryMethod.Network,
                    Timeout = 12000
                };

                await smtp.SendMailAsync(mail);
                _logger.LogInformation($"[EmailService] Đã gửi thành công email tới {toEmail}");
                return (true, $"Email thông báo đã được gửi thành công trực tiếp đến hòm thư: {toEmail}");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"[EmailService] Gửi qua SMTP thất bại: {ex.Message}");
                return (false, $"Lỗi kết nối máy chủ gửi thư SMTP ({ex.Message}). Vui lòng kiểm tra lại tài khoản và Mật khẩu ứng dụng Gmail trong appsettings.json.");
            }
        }
    }
}
