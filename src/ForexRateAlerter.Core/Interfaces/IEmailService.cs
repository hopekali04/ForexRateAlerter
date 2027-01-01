namespace ForexRateAlerter.Core.Interfaces
{
    public interface IEmailService
    {
        Task<bool> SendAlertEmailAsync(string toEmail, string baseCurrency, string targetCurrency, 
            decimal currentRate, decimal targetRate, string condition);
        Task<bool> SendWelcomeEmailAsync(string toEmail, string firstName);
        Task<bool> SendPasswordResetEmailAsync(string toEmail, string firstName, string resetLink, TimeSpan validFor);
        Task<bool> SendTestEmailAsync(string toEmail);
    }
}
