using Social.Domain.Blogs;

namespace Social.Application.Blogs;

public sealed record BlogDto(
    Guid Id,
    Guid AuthorId,
    string? AuthorName,
    string Title,
    string Description,
    DateTime CreatedAt,
    DateTime LastModifiedAt,
    List<Guid> Images,
    BlogStatus Status,
    List<CommentDto> Comments,
    int Score);
