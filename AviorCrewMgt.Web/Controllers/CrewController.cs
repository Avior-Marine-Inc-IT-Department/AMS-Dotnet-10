using System.Security.Claims;
using AviorCrewMgt.Web.Crewing;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AviorCrewMgt.Web.Controllers;

[Authorize]
public sealed class CrewController(CrewListService crewList) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (string.IsNullOrWhiteSpace(userId))
        {
            return Forbid();
        }

        var model = await crewList.GetForUserAsync(userId, cancellationToken);

        if (model is null)
        {
            return Forbid();
        }

        return View(model);
    }
}