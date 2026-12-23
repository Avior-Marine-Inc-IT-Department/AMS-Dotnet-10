using System.Security.Claims;
using AviorCrewMgt.Application.Administration;
using AviorCrewMgt.Web.Authorization;
using AviorCrewMgt.Application.Crewing;
using AviorCrewMgt.Web.Crewing;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;

namespace AviorCrewMgt.Web.Controllers;

[Authorize(Policy = SuperAdminRequirement.PolicyName)]
[AutoValidateAntiforgeryToken]
public sealed class AccessController(IAccessDirectoryReader directoryReader, IMembershipWriter memberships,
    IPrincipalScopeWriter scopes, CrewListService crews,
    ILogger<AccessController> log) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(string section = "users", string? id = null, CancellationToken ct = default)
    {
        if (section is not ("users" or "groups" or "roles")) return BadRequest();
        var directory = await directoryReader.ReadAsync(section, id, ct);
        if (id != null && directory.Selected == null) return NotFound();
        if (section == "users" && id != null)
        {
            ViewBag.Principals = await directoryReader.PrincipalsAsync(ct);
            ViewBag.Selection = await directoryReader.PrincipalSelectionAsync(id, ct);
        }
        if (section == "groups" && int.TryParse(id, out int groupId))
        {
            ViewBag.GroupScopesAvailable = await directoryReader.GroupScopesAvailableAsync(ct);
            if (ViewBag.GroupScopesAvailable is true)
            {
                ViewBag.Principals = await directoryReader.PrincipalsAsync(ct);
                ViewBag.Selection = await directoryReader.GroupPrincipalSelectionAsync(groupId, null, ct);
            }
        }
        return View(directory);
    }

    [AcceptVerbs("GET", "POST")]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> Preview(string id, [FromForm] CrewListQuery query, CancellationToken ct)
    {
        if (!ModelState.IsValid || query.Search?.Length > 120) return BadRequest();
        var directory = await directoryReader.ReadAsync("users", id, ct);
        if (directory.Selected == null) return NotFound();
        var rows = await crews.GetForUserAsync(id, query, ct);
        ViewData["PreviewId"] = id;
        ViewData["PreviewUser"] = directory.Selected.Name;
        ViewData["Denied"] = rows == null;
        return View("~/Views/Crew/Index.cshtml", rows ?? new CrewListPage(new(), [], [], 0));
    }

    [HttpPost]
    public async Task<IActionResult> Save(string section, string? id, string operation, string target,
        string? related, bool assign, CancellationToken ct)
    {
        if (!ModelState.IsValid || string.IsNullOrWhiteSpace(target) || target.Length > 128 ||
            related?.Length > 128 || operation is not ("user-group" or "group-role" or "user-role" or "create-group" or "create-role"))
            return BadRequest();
        try
        {
            var actor = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
            await memberships.ChangeAsync(actor, operation, target.Trim(), related ?? "", assign, ct);
            log.LogInformation("Access changed by {Actor}: {Operation} {Target} {Related} assigned={Assigned}", actor, operation, target, related, assign);
            TempData["Notice"] = "Saved. Crew access is evaluated on the next request.";
        }
        catch (SqlException ex) when (ex.Number is >= 50001 and <= 50010 || ex.Number is 547 or 2627 or 2601)
        {
            TempData["Notice"] = ex.Number >= 50001 ? ex.Message : "The selection is no longer available. Refresh and try again.";
        }
        return RedirectToAction(nameof(Index), new { section, id });
    }

    [HttpPost]
    public async Task<IActionResult> Principals(string id, string mode, int[] principalIds, string revision, CancellationToken ct)
    {
        if (!ModelState.IsValid || mode is not ("restricted" or "inherit")) return BadRequest();
        try
        {
            var actor = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
            await scopes.SetPrincipalsAsync(actor, id, mode == "restricted", principalIds, revision, ct);
            log.LogInformation("Principal scope changed by {Actor} for {Target}, mode {Mode}, IDs {Ids}", actor, id, mode, string.Join(",", principalIds));
            TempData["Notice"] = "Principal scope saved.";
        }
        catch (SqlException ex) when (ex.Number is >= 50001 and <= 50010) { TempData["Notice"] = ex.Message; }
        return RedirectToAction(nameof(Index), new { section = "users", id });
    }

    [HttpPost]
    public async Task<IActionResult> GroupPrincipals(int id, int[] principalIds, string revision, CancellationToken ct)
    {
        if (!ModelState.IsValid || !await directoryReader.GroupScopesAvailableAsync(ct)) return BadRequest();
        try
        {
            var actor = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
            await scopes.SaveGroupPrincipalsAsync(actor, id, principalIds, revision, ct);
            log.LogInformation("Group principal access saved by {Actor} for group {GroupId}", actor, id);
            TempData["Notice"] = "Group principal access saved.";
        }
        catch (ArgumentException ex) { TempData["Notice"] = ex.Message; }
        catch (SqlException ex) when (ex.Number is 50001 or 50006 or 547)
        {
            TempData["Notice"] = ex.Number == 547 ? "The group no longer exists." : ex.Message;
        }
        return RedirectToAction(nameof(Index), new { section = "groups", id });
    }
}
