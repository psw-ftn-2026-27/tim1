using Games.Domain.Images;

namespace Games.Application.Images;

public interface IImageRepository
{
    Task<Image?> GetByIdAsync(Guid id);
    void Add(Image image);
}
