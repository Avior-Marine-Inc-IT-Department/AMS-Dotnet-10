using AviorCrewMgt.Web.Authorization;
using AviorCrewMgt.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Diagnostics;

namespace AviorCrewMgt.Web.Controllers
{
    public class HomeController : Controller
    {
        [Authorize]
        public IActionResult Index()
        {
            return View();
        }
        [Authorize(Policy = SuperAdminRequirement.PolicyName)]
        public IActionResult Privacy()
        {
            return View();
        }

        [Authorize, HttpGet]
        public IActionResult Tutorials() => View();

        [Authorize, HttpGet]
        public IActionResult Manuals() => View();

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
