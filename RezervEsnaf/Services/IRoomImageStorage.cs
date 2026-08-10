namespace RezervEsnaf.Services;

public interface IRoomImageStorage
{
    Task<IReadOnlyList<string>> SaveAsync(
        IReadOnlyList<IFormFile> images,
        CancellationToken cancellationToken = default);

    Task DeleteAsync(
        IReadOnlyList<string> imageNames,
        CancellationToken cancellationToken = default);
}
