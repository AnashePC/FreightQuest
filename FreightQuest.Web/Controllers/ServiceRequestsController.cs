using FreightQuest.Web.Models;
using FreightQuest.Web.Services;
using Microsoft.AspNetCore.Mvc;

namespace FreightQuest.Web.Controllers
{
    public class ServiceRequestsController : Controller
    {
        private readonly IServiceRequestFactory _factory;
        private readonly IServiceRequestService _service;
        private readonly ICurrencyService _currencyService;

        public ServiceRequestsController(
            IServiceRequestFactory factory,
            IServiceRequestService service,
            ICurrencyService currencyService)
        {
            _factory = factory;
            _service = service;
            _currencyService = currencyService;
        }

        public async Task<IActionResult> Index(int contractId)
        {
            var requests = await _service.GetByContractAsync(contractId);
            ViewBag.ContractId = contractId;
            return View(requests);
        }

        public async Task<IActionResult> Details(int id)
        {
            var sr = await _service.GetByIdAsync(id);
            if (sr == null) return NotFound();
            return View(sr);
        }

        public async Task<IActionResult> Create(int contractId)
        {
            // Fetch live rate so the view can show it to the user
            ViewBag.ContractId   = contractId;
            ViewBag.CurrentRate  = await _currencyService.GetRateAsync();
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(int contractId, string description, decimal costUsd)
        {
            try
            {
                // Factory Method handles validation + ZAR conversion
                await _factory.CreateAsync(contractId, description, costUsd, _currencyService);
                TempData["Success"] = "Service request created successfully.";
                return RedirectToAction("Details", "Contracts", new { id = contractId });
            }
            catch (InvalidOperationException ex)
            {
                // Workflow violation (Expired/OnHold contract) shown to user
                TempData["Error"] = ex.Message;
                ViewBag.ContractId  = contractId;
                ViewBag.CurrentRate = await _currencyService.GetRateAsync();
                return View();
            }
        }

        public async Task<IActionResult> Delete(int id)
        {
            var sr = await _service.GetByIdAsync(id);
            if (sr == null) return NotFound();
            return View(sr);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var sr = await _service.GetByIdAsync(id);
            var contractId = sr?.ContractId ?? 0;
            await _service.DeleteAsync(id);
            TempData["Success"] = "Service request deleted.";
            return RedirectToAction("Details", "Contracts", new { id = contractId });
        }
    }
}
