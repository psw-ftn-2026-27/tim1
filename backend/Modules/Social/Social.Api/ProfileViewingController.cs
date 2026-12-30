using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shared.Api;
using Social.Application.ProfileViewing;

namespace Social.Api;

[ApiController]
[Route("api/social/profiles")]
[Authorize]
public sealed class ProfileViewingController : ControllerBase
{
    private readonly ProfileViewingQueries _viewingQueries;

    public ProfileViewingController(ProfileViewingQueries viewingQueries)
    {
        _viewingQueries = viewingQueries;
    }

    [HttpGet("{userId:guid}")]
    public async Task<ActionResult<ProfileDto>> GetProfile(Guid userId)
    {
        return await _viewingQueries.GetProfileAsync(User.GetUserId(), userId);
    }

    // Returns the image file itself (image/webp), not a JSON DTO, or 204 when there is no picture.
    [HttpGet("{userId:guid}/picture")]
    public async Task<ActionResult> GetPicture(Guid userId)
    {
        var picture = await _viewingQueries.GetPictureAsync(userId);
        return picture is null ? NoContent() : File(picture.Content, picture.ContentType);
    }
}
