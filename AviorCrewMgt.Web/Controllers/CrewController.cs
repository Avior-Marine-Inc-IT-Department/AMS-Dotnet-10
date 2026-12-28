using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.AspNetCore.DataProtection;
using System.Security.Claims;
using AviorCrewMgt.Web.Crewing;
using AviorCrewMgt.Application.Crewing;
using AviorCrewMgt.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AviorCrewMgt.Web.Controllers;

[Authorize]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class CrewController(CrewListService crewList, CrewProfileService profiles,
    IDataProtectionProvider protection, CrewDocumentService documentService, CrewContractService contractService) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Profile(int id, string? state, bool documents, bool contracts, CancellationToken ct)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId)) return Forbid();
        var sectionOnly = Request.Headers["X-Profile-Section"] == "1";
        if (documents && contracts) return BadRequest();
        var periods = contracts ? await contractService.GetForUserAsync(userId, id, ct) : null;
        if (contracts && periods is null) return NotFound();
        if (sectionOnly && periods is not null) return PartialView("_Contracts", periods);

        var records = documents ? await documentService.GetForUserAsync(userId, id, ct) : null;
        if (documents && records is null) return NotFound();
        if (sectionOnly && records is not null) return PartialView("_Documents", records);

        var profile = await profiles.GetForUserAsync(userId, id, ct);
        if (profile is null) return NotFound();

        ViewData["ListState"] = state;
        var model = new CrewProfileViewModel(profile, DateOnly.FromDateTime(DateTime.Today))
        {
            Documents = records,
            Contracts = periods
        };
        return sectionOnly ? PartialView("_ProfileContent", model) : View(model);
    }

    [HttpGet]
    public async Task<IActionResult> DocumentAudits(int id, CancellationToken ct)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId)) return Forbid();
        var records = await documentService.GetAuditsForUserAsync(userId, id, ct);
        if (records is null) return NotFound();
        return Json(records.Select(a => new
        {
            a.CategoryId,
            a.Actor,
            Date = a.Accessed.ToString("dd MMM yyyy, HH:mm", System.Globalization.CultureInfo.InvariantCulture)
        }));
    }

    [HttpGet]
    public async Task<IActionResult> ContractAttachment(int id, int contractId, int fileId, bool download, CancellationToken ct)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId)) return Forbid();

        var found = await contractService.ReadFileForUserAsync(userId, id, contractId, fileId,
            (file, stream, token) => DocumentResponse.WriteAsync(Response, file, stream, download, token), ct);
        return found ? new EmptyResult() : NotFound();
    }

    [HttpGet]
    public async Task<IActionResult> Attachment(int id, int documentId, int fileId, bool download, CancellationToken ct)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId)) return Forbid();

        var found = await documentService.ReadFileForUserAsync(userId, id, documentId, fileId,
            (file, stream, token) => DocumentResponse.WriteAsync(Response, file, stream, download, token), ct);
        return found ? new EmptyResult() : NotFound();
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> RevealNumber(int id, [FromForm] string field, CancellationToken ct)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId)) return Forbid();

        var profile = await profiles.GetForUserAsync(userId, id, ct);
        var numbers = profile?.GovernmentNumbers;
        if (numbers is null) return NotFound();

        var value = field switch
        {
            nameof(numbers.Sss) => numbers.Sss,
            nameof(numbers.PhilHealth) => numbers.PhilHealth,
            nameof(numbers.PagIbig) => numbers.PagIbig,
            nameof(numbers.Tin) => numbers.Tin,
            _ => null
        };
        return string.IsNullOrWhiteSpace(value) ? NotFound() : Json(value);
    }

    [HttpGet]
    public async Task<IActionResult> Photo(int id, CancellationToken ct)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId)) return Forbid();
        var photo = await profiles.GetPhotoForUserAsync(userId, id, ct);
        if (photo is null) return NotFound();

        Response.Headers.XContentTypeOptions = "nosniff";
        return photo.Content switch
        {
            [0xff, 0xd8, 0xff, ..] => File(photo.Content, "image/jpeg"),
            [137, 80, 78, 71, 13, 10, 26, 10, ..] => File(photo.Content, "image/png"),
            _ => NotFound()
        };
    }

    // Protect search terms on the return link. Scope is resolved afresh on every read.
    private ITimeLimitedDataProtector ListState(string userId) =>
        protection.CreateProtector("Crew.List.v1", userId).ToTimeLimitedDataProtector();

    [HttpPost, ValidateAntiForgeryToken]
    public IActionResult Search([FromForm] CrewListQuery query)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId)) return Forbid();
        if (!ModelState.IsValid || query.Search?.Length > 120 ||
            query.Status?.Length > 100 || query.Employment?.Length > 100) return BadRequest();

        var state = ListState(userId).Protect(JsonSerializer.Serialize(query.Normalize()), TimeSpan.FromMinutes(30));
        return RedirectToAction(nameof(Index), new { state });
    }

    [HttpGet]
    public async Task<IActionResult> Index(string? state, CancellationToken cancellationToken)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId)) return Forbid();

        var query = new CrewListQuery();
        if (!string.IsNullOrEmpty(state))
        {
            try
            {
                query = JsonSerializer.Deserialize<CrewListQuery>(ListState(userId).Unprotect(state)) ?? new();
                ViewData["ListState"] = state;
            }
            catch (Exception ex) when (ex is CryptographicException or FormatException)
            {
                return RedirectToAction(nameof(Index));
            }
        }
        var model = await crewList.GetForUserAsync(userId, query, cancellationToken);

        if (model is null)
        {
            return Forbid();
        }

        return View(model);
    }
}
