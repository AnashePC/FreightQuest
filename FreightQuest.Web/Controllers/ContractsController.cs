using FreightQuest.Web.Data;
using FreightQuest.Web.Models;
using FreightQuest.Web.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace FreightQuest.Web.Controllers
{
    public class ContractsController : Controller
    {
        private readonly IContractService _contractService;
        private readonly IFileService _fileService;
        private readonly AppDbContext _db;

        public ContractsController(
            IContractService contractService,
            IFileService fileService,
            AppDbContext db)
        {
            _contractService = contractService;
            _fileService = fileService;
            _db = db;
        }

        // GET: Contracts — with optional search/filter via LINQ
        public async Task<IActionResult> Index(
            DateTime? startDate, DateTime? endDate, ContractStatus? status)
        {
            var contracts = await _contractService.SearchAsync(startDate, endDate, status);
            ViewBag.StartDate = startDate?.ToString("yyyy-MM-dd");
            ViewBag.EndDate   = endDate?.ToString("yyyy-MM-dd");
            ViewBag.Status    = status;
            return View(contracts);
        }

        public async Task<IActionResult> Details(int id)
        {
            var contract = await _contractService.GetByIdAsync(id);
            if (contract == null) return NotFound();
            return View(contract);
        }

        public async Task<IActionResult> Create()
        {
            ViewBag.Clients = new SelectList(await _db.Clients.ToListAsync(), "Id", "Name");
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Contract contract, IFormFile? signedAgreement)
        {
            // Remove navigation properties from validation
            ModelState.Remove("Client");
            ModelState.Remove("ServiceRequests");
            ModelState.Remove("SignedAgreementPath");

            if (!ModelState.IsValid)
            {
                ViewBag.Clients = new SelectList(await _db.Clients.ToListAsync(), "Id", "Name");
                return View(contract);
            }

            // Handle optional PDF upload
            if (signedAgreement != null && signedAgreement.Length > 0)
            {
                if (!_fileService.IsValidPdf(signedAgreement))
                {
                    ModelState.AddModelError("SignedAgreement", "Only PDF files are allowed.");
                    ViewBag.Clients = new SelectList(await _db.Clients.ToListAsync(), "Id", "Name");
                    return View(contract);
                }
                contract.SignedAgreementPath = await _fileService.SaveAgreementAsync(signedAgreement);
            }

            await _contractService.CreateAsync(contract);
            TempData["Success"] = "Contract created successfully.";
            return RedirectToAction(nameof(Index));
        }

        public async Task<IActionResult> Edit(int id)
        {
            var contract = await _contractService.GetByIdAsync(id);
            if (contract == null) return NotFound();
            ViewBag.Clients = new SelectList(await _db.Clients.ToListAsync(), "Id", "Name", contract.ClientId);
            return View(contract);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, Contract contract, IFormFile? signedAgreement)
        {
            if (id != contract.Id) return BadRequest();

            ModelState.Remove("Client");
            ModelState.Remove("ServiceRequests");
            ModelState.Remove("SignedAgreementPath");

            if (!ModelState.IsValid)
            {
                ViewBag.Clients = new SelectList(await _db.Clients.ToListAsync(), "Id", "Name");
                return View(contract);
            }

            // Handle new PDF upload
            if (signedAgreement != null && signedAgreement.Length > 0)
            {
                if (!_fileService.IsValidPdf(signedAgreement))
                {
                    ModelState.AddModelError("SignedAgreement", "Only PDF files are allowed.");
                    ViewBag.Clients = new SelectList(await _db.Clients.ToListAsync(), "Id", "Name");
                    return View(contract);
                }
                contract.SignedAgreementPath = await _fileService.SaveAgreementAsync(signedAgreement);
            }
            else
            {
                // Preserve existing path if no new file uploaded
                var existing = await _db.Contracts.AsNoTracking().FirstOrDefaultAsync(c => c.Id == id);
                contract.SignedAgreementPath = existing?.SignedAgreementPath;
            }

            await _contractService.UpdateAsync(contract);
            TempData["Success"] = "Contract updated.";
            return RedirectToAction(nameof(Index));
        }

        // POST: Change status via Observer pattern
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ChangeStatus(int id, ContractStatus newStatus)
        {
            await _contractService.ChangeStatusAsync(id, newStatus);
            TempData["Success"] = $"Contract status changed to {newStatus}.";
            return RedirectToAction(nameof(Details), new { id });
        }

        public async Task<IActionResult> Delete(int id)
        {
            var contract = await _contractService.GetByIdAsync(id);
            if (contract == null) return NotFound();
            return View(contract);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            await _contractService.DeleteAsync(id);
            TempData["Success"] = "Contract deleted.";
            return RedirectToAction(nameof(Index));
        }

        // Download the signed agreement PDF
        public IActionResult DownloadAgreement(int id)
        {
            var contract = _db.Contracts.Find(id);
            if (contract?.SignedAgreementPath == null) return NotFound();

            var fullPath = Path.Combine(
                Directory.GetCurrentDirectory(), "wwwroot",
                contract.SignedAgreementPath.TrimStart('/').Replace('/', Path.DirectorySeparatorChar));

            if (!System.IO.File.Exists(fullPath)) return NotFound();

            return PhysicalFile(fullPath, "application/pdf",
                Path.GetFileName(contract.SignedAgreementPath));
        }
    }
}
