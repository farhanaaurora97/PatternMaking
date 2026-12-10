using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Pattern.Core.Model;
using PatternPro.Core.IServices;
using Pattern.Web.Model;

namespace Pattern.Web.Controllers;

[Authorize]
public class SampleController(
    ISampleService sampleService,
    IPatternService patternService) : Controller
{
    public IActionResult Index(int? patternId, int? editId)
    {
        var patterns = patternService.GetAll();
        var pmap = patterns.ToDictionary(p => p.Id);

        IEnumerable<SampleRequest> rows = patternId is int pid && pid > 0
            ? sampleService.GetByPattern(pid)
            : sampleService.GetAll();

        var items = rows.Select(s => ToItem(s, pmap)).ToList();

        var attachments = new Dictionary<int, IReadOnlyList<SampleAttachment>>();
        foreach (var item in items)
            attachments[item.Id] = sampleService.GetAttachments(item.Id);

        var role = AppRoles.ResolvePrimaryRole(User);
        var editSampleId = editId is int eid && items.Any(i => i.Id == eid) ? eid : (int?)null;

        var model = new SamplePageViewModel
        {
            Items = items,
            PatternOptions = patterns
                .OrderBy(p => p.Code)
                .Select(p => (p.Id, p.Code, p.Name))
                .ToList(),
            OpenCount = sampleService.CountOpen(),
            FactoryQueueCount = sampleService.CountFactoryQueue(),
            ListWindowMonths = sampleService.SampleListWindowMonths,
            EditSampleId = editSampleId,
            AttachmentsBySampleId = attachments,
            CanEditAttachments = SampleWorkflow.CanUpdateSampleDetails(role),
        };

        ViewData["Layout"] = new LayoutViewModel
        {
            ActiveController = "Sample",
            PageTitle = "Sample management",
            CurrentPatternId = patternId,
        };

        ViewData["FilterPatternId"] = patternId;
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize]
    public IActionResult SetListWindow(int months, int? patternId)
    {
        if (!sampleService.TrySetListWindowMonths(months, out var err))
        {
            TempData["ToastError"] = err ?? "Could not save list window.";
        }
        else
        {
            TempData["Toast"] = months == 0
                ? "Showing all samples (saved for all users)."
                : $"Showing last {months} months (saved for all users).";
        }

        return RedirectToAction(nameof(Index), patternId is int pid && pid > 0 ? new { patternId = pid } : null);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Policy = AuthSetup.CanSampleCreatePolicy)]
    public IActionResult Create(
        int patternId,
        string sampleType,
        string size,
        string? color,
        DateTime? dueAt,
        string? assignedTo,
        string? requestNotes)
    {
        var user = User.Identity?.Name ?? "user";
        try
        {
            sampleService.Create(patternId, sampleType, size, color, user, dueAt, assignedTo, requestNotes);
            TempData["Toast"] = "Sample request created.";
        }
        catch (InvalidOperationException ex)
        {
            TempData["ToastError"] = ex.Message;
        }

        return RedirectToAction(nameof(Index), patternId > 0 ? new { patternId } : null);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = $"{AppRoles.Admin},{AppRoles.Designer},{AppRoles.SampleRoom},{AppRoles.Reviewer}")]
    public IActionResult SetStatus(int id, string status, int? patternId)
    {
        try
        {
            if (sampleService.UpdateStatus(id, status, User.Identity?.Name) is null)
                TempData["ToastError"] = "Could not update status.";
            else
                TempData["Toast"] = "Status updated.";
        }
        catch (InvalidOperationException ex)
        {
            TempData["ToastError"] = ex.Message;
        }

        return RedirectToAction(nameof(Index), patternId is int pid && pid > 0 ? new { patternId = pid } : null);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Policy = AuthSetup.CanSampleReviewPolicy)]
    public IActionResult RecordFit(int id, bool approved, string? notes, int? patternId)
    {
        var user = User.Identity?.Name ?? "user";
        try
        {
            if (sampleService.RecordFit(id, approved, user, notes) is null)
                TempData["ToastError"] = "Could not record fit.";
            else
                TempData["Toast"] = approved ? "Fit passed." : "Fit failed.";
        }
        catch (InvalidOperationException ex)
        {
            TempData["ToastError"] = ex.Message;
        }

        return RedirectToAction(nameof(Index), patternId is int pid && pid > 0 ? new { patternId = pid } : null);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Policy = AuthSetup.CanSampleReviewPolicy)]
    public IActionResult RecordDecision(int id, bool approved, int? patternId)
    {
        var user = User.Identity?.Name ?? "user";
        try
        {
            if (sampleService.RecordFinalDecision(id, approved, user, null) is null)
                TempData["ToastError"] = "Could not record decision.";
            else
                TempData["Toast"] = approved ? "Sample approved." : "Sample rejected.";
        }
        catch (InvalidOperationException ex)
        {
            TempData["ToastError"] = ex.Message;
        }

        return RedirectToAction(nameof(Index), patternId is int pid && pid > 0 ? new { patternId = pid } : null);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = $"{AppRoles.Admin},{AppRoles.Designer},{AppRoles.SampleRoom},{AppRoles.Reviewer}")]
    public IActionResult Advance(int id, int? patternId)
    {
        var user = User.Identity?.Name ?? "user";
        try
        {
            if (sampleService.AdvanceLinearStep(id, user) is null)
                TempData["ToastError"] = "Could not advance.";
            else
                TempData["Toast"] = "Moved to next step.";
        }
        catch (InvalidOperationException ex)
        {
            TempData["ToastError"] = ex.Message;
        }

        return RedirectToAction(nameof(Index), patternId is int pid && pid > 0 ? new { patternId = pid } : null);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Policy = AuthSetup.CanSampleCreatePolicy)]
    public IActionResult Duplicate(int id, int? patternId)
    {
        var user = User.Identity?.Name ?? "user";
        try
        {
            if (sampleService.Duplicate(id, user) is null)
                TempData["ToastError"] = "Could not duplicate.";
            else
                TempData["Toast"] = "Duplicate request created.";
        }
        catch (InvalidOperationException ex)
        {
            TempData["ToastError"] = ex.Message;
        }

        return RedirectToAction(nameof(Index), patternId is int pid && pid > 0 ? new { patternId = pid } : null);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = $"{AppRoles.Admin},{AppRoles.Designer},{AppRoles.SampleRoom},{AppRoles.Reviewer}")]
    public IActionResult UpdateDetails(int id, string? assignedTo, DateTime? dueAt, string? notes, int? patternId)
    {
        try
        {
            if (sampleService.UpdateDetails(id, assignedTo, dueAt, notes, User.Identity?.Name) is null)
                TempData["ToastError"] = "Could not save details.";
            else
                TempData["Toast"] = "Details saved.";
        }
        catch (InvalidOperationException ex)
        {
            TempData["ToastError"] = ex.Message;
        }

        return RedirectToSampleIndex(patternId, id);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Policy = AuthSetup.CanSampleFactoryPolicy)]
    public IActionResult Remake(int id, int? patternId)
    {
        var user = User.Identity?.Name ?? "user";
        try
        {
            if (sampleService.RequestRemake(id, user, "Remake from web") is null)
                TempData["ToastError"] = "Could not start remake.";
            else
                TempData["Toast"] = "Remake started (In Development).";
        }
        catch (InvalidOperationException ex)
        {
            TempData["ToastError"] = ex.Message;
        }

        return RedirectToAction(nameof(Index), patternId is int pid && pid > 0 ? new { patternId = pid } : null);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Policy = AuthSetup.CanSampleAdminPolicy)]
    public IActionResult Delete(int id, int? patternId)
    {
        if (!sampleService.Delete(id))
            TempData["ToastError"] = "Could not delete sample.";
        else
            TempData["Toast"] = "Sample deleted.";

        return RedirectToSampleIndex(patternId);
    }

    [HttpGet]
    public IActionResult DownloadAttachment(int id)
    {
        var data = sampleService.ReadAttachment(id);
        if (data is null)
            return NotFound();
        return File(data.Value.Bytes, data.Value.ContentType, data.Value.FileName);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = $"{AppRoles.Admin},{AppRoles.Designer},{AppRoles.SampleRoom},{AppRoles.Reviewer}")]
    [RequestSizeLimit(8 * 1024 * 1024)]
    [RequestFormLimits(MultipartBodyLengthLimit = 8 * 1024 * 1024)]
    public async Task<IActionResult> UploadAttachment(int id, IFormFile? file, int? patternId)
    {
        if (file is null || file.Length == 0)
        {
            TempData["ToastError"] = "Choose a file to upload.";
            return RedirectToSampleIndex(patternId, id);
        }

        var user = User.Identity?.Name ?? "user";
        try
        {
            await using var stream = file.OpenReadStream();
            if (await sampleService.AddAttachmentAsync(id, file.FileName, file.ContentType, stream, user) is null)
                TempData["ToastError"] = "Could not save file.";
            else
                TempData["Toast"] = "File uploaded.";
        }
        catch (InvalidOperationException ex)
        {
            TempData["ToastError"] = ex.Message;
        }

        return RedirectToSampleIndex(patternId, id);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = $"{AppRoles.Admin},{AppRoles.Designer},{AppRoles.SampleRoom},{AppRoles.Reviewer}")]
    public IActionResult DeleteAttachment(int attachmentId, int sampleId, int? patternId)
    {
        if (!sampleService.DeleteAttachment(attachmentId, User.Identity?.Name))
            TempData["ToastError"] = "Could not remove file.";
        else
            TempData["Toast"] = "File removed.";

        return RedirectToSampleIndex(patternId, sampleId);
    }

    private IActionResult RedirectToSampleIndex(int? patternId, int? editId = null)
    {
        if (patternId is int pid && pid > 0)
        {
            if (editId is int eid)
                return RedirectToAction(nameof(Index), new { patternId = pid, editId = eid });
            return RedirectToAction(nameof(Index), new { patternId = pid });
        }

        if (editId is int eidOnly)
            return RedirectToAction(nameof(Index), new { editId = eidOnly });
        return RedirectToAction(nameof(Index));
    }

    private static SampleListItemViewModel ToItem(SampleRequest s, Dictionary<int, Pattern.Core.Model.Pattern> pmap)
    {
        pmap.TryGetValue(s.PatternId, out var p);
        return new SampleListItemViewModel
        {
            Id = s.Id,
            PatternId = s.PatternId,
            StyleCode = p?.Code ?? "—",
            StyleName = p?.Name ?? "",
            Revision = p?.Revision ?? "",
            LifecycleStatus = p?.LifecycleStatus ?? "",
            SampleType = s.RequestType,
            Status = s.Status,
            Size = s.Size,
            Color = s.Color,
            RequestedAt = s.RequestedAt,
            DueAt = s.DueAt,
            RequestedBy = s.RequestedBy,
            AssignedTo = s.AssignedTo,
            FitApproved = s.FitApproved,
            FitNotes = s.FitNotes,
        };
    }
}