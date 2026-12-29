using System.Security.Claims;
using AviorCrewMgt.Application.Crewing.Writes;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using F = AviorCrewMgt.Application.Crewing.Writes.CrewChangedField;

namespace AviorCrewMgt.Web.Controllers;

[Authorize, AutoValidateAntiforgeryToken]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
[Route("Crew/{id:int:min(1)}/Personal/[action]")]
public sealed class PersonalDetailsController(PersonalDetailsService service, IConfiguration configuration) : Controller
{
    private string Actor => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "";

    // Device hints enforce presentation policy only. All writes recheck the actor and target.
    private bool Desktop
    {
        get
        {
            var ua = Request.Headers.UserAgent.ToString();
            return Request.Headers["Sec-CH-UA-Mobile"] != "?1" &&
                !new[] { "Android", "Mobile", "iPhone", "iPad", "iPod" }.Any(x => ua.Contains(x, StringComparison.OrdinalIgnoreCase))
                && Request.Headers["X-Crew-Layout"] == "desktop";
        }
    }

    private bool Configured => Convert.TryFromBase64String(configuration["CrewWrites:ReceiptKey"] ?? "",
        stackalloc byte[32], out var count) && count == 32;

    [HttpGet]
    public async Task<IActionResult> Access([FromRoute] int id, CancellationToken ct)
    {
        var access = await service.CapabilitiesAsync(Actor, id, Desktop && Configured, ct);
        return Json(new { access.Reveal, access.Edit });
    }

    [HttpPost]
    public async Task<IActionResult> Reveal([FromRoute] int id, [FromForm] string field, CancellationToken ct)
    {
        if (!Named(field, out F key) || !PersonalRules.Government(key)) return BadRequest();
        var number = await service.RevealAsync(Actor, id, key, ct);
        return string.IsNullOrWhiteSpace(number) ? NotFound() : Json(number);
    }

    [HttpGet]
    public async Task<IActionResult> Open([FromRoute] int id, CancellationToken ct)
    {
        if (!Desktop || !Configured) return StatusCode(403);
        var view = await service.OpenAsync(Actor, id, ct);
        if (view == null) return NotFound();
        return Json(new
        {
            version = view.Version.Token,
            view.PictureId,
            view.Digest,
            allowed = view.Allowed.Select(f => f.ToString()),
            values = view.Values.ToDictionary(p => p.Key.ToString(), p => p.Value)
        });
    }

    [HttpGet]
    public async Task<IActionResult> Choices([FromRoute] int id, [FromQuery] string field, CancellationToken ct)
    {
        if (!Desktop || !Configured || !Named(field, out F key)) return StatusCode(403);
        var choices = await service.ChoicesAsync(Actor, id, key, ct);
        return choices == null ? NotFound() : Json(choices);
    }

    private static bool Named<T>(string? value, out T parsed) where T : struct, Enum =>
        Enum.TryParse(value, out parsed) && Enum.GetName(parsed) == value;

    [HttpPost, RequestSizeLimit(6 * 1024 * 1024)]
    public async Task<IActionResult> Save([FromRoute] int id, CancellationToken ct)
    {
        if (!Desktop || !Configured) return StatusCode(403);
        if (!Request.HasFormContentType || Request.Query.Count != 0) return BadRequest();
        var form = await Request.ReadFormAsync(ct);
        if (form.Any(x => x.Value.Count != 1) || !Guid.TryParse(form["request"], out var request)
            || !Named(form["operation"], out CrewOperation op)) return BadRequest();
        var fields = new Dictionary<F, string?>();
        foreach (var (name, value) in form)
        {
            if (name is "__RequestVerificationToken" or "request" or "version" or "operation") continue;
            if (op == CrewOperation.Photo && name is "pictureId" or "digest") continue;
            if (op == CrewOperation.Remark && name is "kind" or "license") continue;
            if (!Named(name, out F field) || PersonalRules.Group(field) != op || field == F.Photo) return BadRequest();
            fields.Add(field, string.IsNullOrWhiteSpace(value) ? null : value.ToString());
        }
        if (form.Files.Count != (op == CrewOperation.Photo ? 1 : 0)) return BadRequest();
        ProfilePhoto? photo = null;
        if (op == CrewOperation.Photo)
        {
            var file = form.Files[0];
            if (file.Name != "photo" || file.Length is <= 0 or > 5242880) return BadRequest();
            using var bytes = new MemoryStream();
            await file.CopyToAsync(bytes, ct);
            photo = new(int.TryParse(form["pictureId"], out var picture) ? picture : null, form["digest"], bytes.ToArray());
        }
        var result = await service.SaveAsync(Actor, new(new(request, id, form["version"].ToString()), op, fields,
            form["kind"], int.TryParse(form["license"], out var license) ? license : null, photo), ct);
        Response.StatusCode = result.Outcome switch
        {
            CrewWriteOutcome.Applied or CrewWriteOutcome.Unchanged => 200,
            CrewWriteOutcome.Invalid => 400,
            CrewWriteOutcome.Conflict => 409,
            CrewWriteOutcome.Forbidden => 403,
            CrewWriteOutcome.Unavailable => 404,
            _ => 500
        };
        return Json(new { outcome = result.Outcome.ToString(), warnings = result.Warnings.ToString() });
    }
}
