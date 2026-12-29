using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using WorkflowAutomationSystem.Authorization;
using WorkflowAutomationSystem.Interfaces;
using WorkflowAutomationSystem.Models;

namespace WorkflowAutomationSystem.Controllers;

[Authorize]
public class FilesController : Controller
{
    private readonly IRequestService _requests;
    private readonly IFileStorageService _fileStorage;
    private readonly UserManager<ApplicationUser> _userManager;

    public FilesController(
        IRequestService requests,
        IFileStorageService fileStorage,
        UserManager<ApplicationUser> userManager)
    {
        _requests = requests;
        _fileStorage = fileStorage;
        _userManager = userManager;
    }

    public async Task<IActionResult> Download(int id)
    {
        var user = await _userManager.GetUserAsync(User);
        if (user is null)
            return Challenge();

        var isAdmin = User.IsInRole(Roles.Administrator);
        var attachment = await _requests.GetAttachmentForDownloadAsync(id, user.Id, isAdmin);

        if (attachment is null)
            return NotFound();

        var physicalPath = _fileStorage.ResolvePath(attachment.StoredFileName);
        if (physicalPath is null)
            return NotFound();

        return PhysicalFile(
            physicalPath,
            string.IsNullOrWhiteSpace(attachment.ContentType) ? "application/octet-stream" : attachment.ContentType,
            attachment.OriginalFileName);
    }
}