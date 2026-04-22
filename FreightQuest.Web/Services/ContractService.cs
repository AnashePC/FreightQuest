using FreightQuest.Web.Data;
using FreightQuest.Web.Models;
using Microsoft.EntityFrameworkCore;

namespace FreightQuest.Web.Services
{
    // ── Observer Pattern: Subject ────────────────────────────────────────────
    // ContractService maintains a list of IContractObserver instances.
    // When ChangeStatus() is called, it saves to the DB and then
    // calls NotifyAll() so every observer reacts automatically.
    // Controllers never call observers directly — they only call this service.

    public interface IContractService
    {
        Task<List<Contract>> GetAllAsync();
        Task<List<Contract>> SearchAsync(DateTime? startDate, DateTime? endDate, ContractStatus? status);
        Task<Contract?> GetByIdAsync(int id);
        Task CreateAsync(Contract contract);
        Task ChangeStatusAsync(int contractId, ContractStatus newStatus);
        Task UpdateAsync(Contract contract);
        Task DeleteAsync(int id);
        void Attach(IContractObserver observer);
    }

    public class ContractService : IContractService
    {
        private readonly AppDbContext _db;
        private readonly List<IContractObserver> _observers = new();

        public ContractService(AppDbContext db)
        {
            _db = db;
        }

        // Attach an observer (called at startup via DI or manually in tests)
        public void Attach(IContractObserver observer)
        {
            _observers.Add(observer);
        }

        // Notify all registered observers of a status change
        private void NotifyAll(int contractId, ContractStatus newStatus)
        {
            foreach (var observer in _observers)
            {
                observer.Update(contractId, newStatus);
            }
        }

        public async Task<List<Contract>> GetAllAsync()
        {
            return await _db.Contracts
                .Include(c => c.Client)
                .OrderByDescending(c => c.StartDate)
                .ToListAsync();
        }

        // LINQ Search/Filter — required by spec
        public async Task<List<Contract>> SearchAsync(
            DateTime? startDate, DateTime? endDate, ContractStatus? status)
        {
            var query = _db.Contracts.Include(c => c.Client).AsQueryable();

            if (startDate.HasValue)
                query = query.Where(c => c.StartDate >= startDate.Value);

            if (endDate.HasValue)
                query = query.Where(c => c.EndDate <= endDate.Value);

            if (status.HasValue)
                query = query.Where(c => c.Status == status.Value);

            return await query.OrderByDescending(c => c.StartDate).ToListAsync();
        }

        public async Task<Contract?> GetByIdAsync(int id)
        {
            return await _db.Contracts
                .Include(c => c.Client)
                .Include(c => c.ServiceRequests)
                .FirstOrDefaultAsync(c => c.Id == id);
        }

        public async Task CreateAsync(Contract contract)
        {
            _db.Contracts.Add(contract);
            await _db.SaveChangesAsync();
        }

        // Status change goes through the service — never directly via controller
        public async Task ChangeStatusAsync(int contractId, ContractStatus newStatus)
        {
            var contract = await _db.Contracts.FindAsync(contractId);
            if (contract == null) return;

            contract.Status = newStatus;
            await _db.SaveChangesAsync();

            // Observer pattern: broadcast the change to all listeners
            NotifyAll(contractId, newStatus);
        }

        public async Task UpdateAsync(Contract contract)
        {
            _db.Contracts.Update(contract);
            await _db.SaveChangesAsync();
        }

        public async Task DeleteAsync(int id)
        {
            var contract = await _db.Contracts.FindAsync(id);
            if (contract != null)
            {
                _db.Contracts.Remove(contract);
                await _db.SaveChangesAsync();
            }
        }
    }
}
