using FreightQuest.Web.Models;

namespace FreightQuest.Web.Services
{
    // ── Observer Pattern ─────────────────────────────────────────────────────
    // IContractObserver: every listener must implement this interface.
    // Contract (Subject) calls Update() on all registered observers
    // when its status changes. New listeners can be added without
    // touching the Contract class or ContractService.

    public interface IContractObserver
    {
        void Update(int contractId, ContractStatus newStatus);
    }

    // Logs status changes to the console (simulates an audit log)
    public class ComplianceLogger : IContractObserver
    {
        private readonly ILogger<ComplianceLogger> _logger;

        public ComplianceLogger(ILogger<ComplianceLogger> logger)
        {
            _logger = logger;
        }

        public void Update(int contractId, ContractStatus newStatus)
        {
            _logger.LogInformation(
                "[AUDIT] Contract {ContractId} status changed to {Status} at {Time}",
                contractId, newStatus, DateTime.UtcNow);
        }
    }

    // Simulates sending an email notification when status changes
    public class NotificationService : IContractObserver
    {
        private readonly ILogger<NotificationService> _logger;

        public NotificationService(ILogger<NotificationService> logger)
        {
            _logger = logger;
        }

        public void Update(int contractId, ContractStatus newStatus)
        {
            _logger.LogInformation(
                "[NOTIFY] Notification sent: Contract {ContractId} is now {Status}",
                contractId, newStatus);

            // In a real system, this would send an email via SMTP or a mail service.
        }
    }
}
