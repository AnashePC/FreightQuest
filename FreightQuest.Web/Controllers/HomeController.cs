using FreightQuest.Web.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FreightQuest.Web.Controllers
{
    public class HomeController : Controller
    {
        private readonly AppDbContext _db;

        public HomeController(AppDbContext db)
        {
            _db = db;
        }

        public async Task<IActionResult> Index()
        {
            ViewBag.ClientCount  = await _db.Clients.CountAsync();
            ViewBag.ContractCount = await _db.Contracts.CountAsync();
            ViewBag.RequestCount  = await _db.ServiceRequests.CountAsync();
            ViewBag.ActiveCount   = await _db.Contracts
                .CountAsync(c => c.Status == Models.ContractStatus.Active);
            return View();
        }
    }
}
