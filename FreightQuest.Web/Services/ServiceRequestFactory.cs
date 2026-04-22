using FreightQuest.Web.Data;
using FreightQuest.Web.Models;
using Microsoft.EntityFrameworkCore;

namespace FreightQuest.Web.Services
{
    // ── Factory Method Pattern ───────────────────────────────────────────────
    // ServiceRequestFactory decides which type of ServiceRequest to create
    // based on the parent contract. It also enforces the business rule that
    // requests cannot be raised against Expired or OnHold contracts.
    // Controllers never contain this validation logic.

    public interface IServiceRequestFactory
    {
        Task<ServiceRequest> CreateAsync(int contractId, string description,
                                         decimal costUsd, ICurrencyService currencyService);
    }

    public class ServiceRequestFactory : IServiceRequestFactory
    {
        private readonly AppDbContext _db;

        public ServiceRequestFactory(AppDbContext db)
        {
            _db = db;
        }

        public async Task<ServiceRequest> CreateAsync(
            int contractId,
            string description,
            decimal costUsd,
            ICurrencyService currencyService)
        {
            // Workflow validation — enforced at factory level, not in controller
            var contract = await _db.Contracts.FindAsync(contractId)
                ?? throw new InvalidOperationException("Contract not found.");

            if (contract.Status == ContractStatus.Expired)
                throw new InvalidOperationException(
                    "A service request cannot be created for an Expired contract.");

            if (contract.Status == ContractStatus.OnHold)
                throw new InvalidOperationException(
                    "A service request cannot be created for a contract that is On Hold.");

            // Get ZAR equivalent via Strategy pattern
            var rate = await currencyService.GetRateAsync();
            var costZar = Math.Round(costUsd * rate, 2);

            var serviceRequest = new ServiceRequest
            {
                ContractId  = contractId,
                Description = description,
                CostUsd     = costUsd,
                CostZar     = costZar,
                ExchangeRateUsed = rate,
                Status      = ServiceRequestStatus.Pending,
                CreatedAt   = DateTime.UtcNow
            };

            _db.ServiceRequests.Add(serviceRequest);
            await _db.SaveChangesAsync();

            return serviceRequest;
        }
    }

    // ── Service wrapper for controller use ────────────────────────────────────
    public interface IServiceRequestService
    {
        Task<List<ServiceRequest>> GetByContractAsync(int contractId);
        Task<ServiceRequest?> GetByIdAsync(int id);
        Task DeleteAsync(int id);
    }

    public class ServiceRequestService : IServiceRequestService
    {
        private readonly AppDbContext _db;

        public ServiceRequestService(AppDbContext db)
        {
            _db = db;
        }

        public async Task<List<ServiceRequest>> GetByContractAsync(int contractId)
        {
            return await _db.ServiceRequests
                .Where(sr => sr.ContractId == contractId)
                .OrderByDescending(sr => sr.CreatedAt)
                .ToListAsync();
        }

        public async Task<ServiceRequest?> GetByIdAsync(int id)
        {
            return await _db.ServiceRequests
                .Include(sr => sr.Contract)
                .FirstOrDefaultAsync(sr => sr.Id == id);
        }

        public async Task DeleteAsync(int id)
        {
            var sr = await _db.ServiceRequests.FindAsync(id);
            if (sr != null)
            {
                _db.ServiceRequests.Remove(sr);
                await _db.SaveChangesAsync();
            }
        }
    }
}
