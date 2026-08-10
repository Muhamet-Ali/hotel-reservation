namespace RezervEsnaf.Services;

public class RoomImageStorage : IRoomImageStorage
{
    private static readonly HashSet<string> AllowedExtensions =
        new(StringComparer.OrdinalIgnoreCase) { ".jpg", ".jpeg", ".png", ".webp" };

    private readonly string _imageDirectory;

    public RoomImageStorage(IWebHostEnvironment environment)
    {
        _imageDirectory = Path.Combine(environment.WebRootPath, "Images");
    }

    public async Task<IReadOnlyList<string>> SaveAsync(
        IReadOnlyList<IFormFile> images,
        CancellationToken cancellationToken = default)
    {
        Directory.CreateDirectory(_imageDirectory);
        var savedNames = new List<string>();

        try
        {
            foreach (var image in images)
            {
                var extension = Path.GetExtension(image.FileName);
                var imageName = $"{Guid.NewGuid():N}{extension.ToLowerInvariant()}";
                var fullPath = Path.Combine(_imageDirectory, imageName);

                await using var stream = new FileStream(
                    fullPath,
                    FileMode.CreateNew,
                    FileAccess.Write,
                    FileShare.None,
                    81920,
                    useAsync: true);

                await image.CopyToAsync(stream, cancellationToken);
                savedNames.Add(imageName);
            }

            return savedNames;
        }
        catch
        {
            await DeleteAsync(savedNames, CancellationToken.None);
            throw;
        }
    }

    public Task DeleteAsync(
        IReadOnlyList<string> imageNames,
        CancellationToken cancellationToken = default)
    {
        foreach (var imageName in imageNames)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var safeName = Path.GetFileName(imageName);
            var fullPath = Path.Combine(_imageDirectory, safeName);

            if (File.Exists(fullPath))
            {
                File.Delete(fullPath);
            }
        }

        return Task.CompletedTask;
    }

    public static bool HasAllowedExtension(IFormFile image)
    {
        return AllowedExtensions.Contains(Path.GetExtension(image.FileName));
    }
}
