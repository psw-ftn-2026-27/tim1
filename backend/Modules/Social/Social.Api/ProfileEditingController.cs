using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Shared.Api;
using Social.Application.ProfileEditing;

namespace Social.Api;

[ApiController]
[Route("api/social/profiles")]
[Authorize(Roles = "explorer")]
public sealed class ProfileEditingController : ControllerBase
{
    private readonly ProfileEditingService _editingService;

    public ProfileEditingController(ProfileEditingService editingService)
    {
        _editingService = editingService;
    }

    [HttpPost("mine/pictures")]
    public async Task<ActionResult<Guid>> UploadPicture(IFormFile file)
    {
        await using var content = file.OpenReadStream();
        return await _editingService.UploadPictureAsync(User.GetUserId(), content);
    }

    [HttpPut("mine")]
    public async Task<ActionResult> Edit(EditProfileDto dto)
    {
        await _editingService.EditProfileAsync(User.GetUserId(), dto);
        return NoContent();
    }
}
