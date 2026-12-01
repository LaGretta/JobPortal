using JobPortal.Application.Interfaces.Infrastructure;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace JobPortal.Infrastructure.Storage;

public class LocalFileStorage : IFileStorage
{
    private readonly string _root;
    private readonly ILogger<LocalFileStorage> _logger;

    public LocalFileStorage(IOptions<LocalStorageSettings> options, ILogger<LocalFileStorage> logger)
    {
        _logger = logger;

        var configured = options.Value.RootPath;

        var root = string.IsNullOrWhiteSpace(configured)
            ? Path.Combine(AppContext.BaseDirectory, "App_Data", "resumes")
            : configured;


        _root = Path.IsPathRooted(root) ? root : Path.Combine(AppContext.BaseDirectory, root);

        Directory.CreateDirectory(_root);
    }

    public async Task UploadAsync(Stream content, string blobPath, string contentType, CancellationToken ct)
    {
        var path = Resolve(blobPath);

        Directory.CreateDirectory(Path.GetDirectoryName(path)!);

        await using var file = new FileStream(path, FileMode.Create, FileAccess.Write, FileShare.None);
        await content.CopyToAsync(file, ct);
    }

    public Task<Stream?> DownloadAsync(string blobPath, CancellationToken ct)
    {
        var path = Resolve(blobPath);

        if (!File.Exists(path))
            return Task.FromResult<Stream?>(null);   // у базі шлях є, файлу нема — це 404, не 500

        Stream stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
        return Task.FromResult<Stream?>(stream);
    }

    public Task TryDeleteAsync(string blobPath)
    {
        try
        {
            var path = Resolve(blobPath);
            if (File.Exists(path)) File.Delete(path);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Не вдалось видалити файл {BlobPath}", blobPath);
        }

        return Task.CompletedTask;
    }

    public Task CopyAsync(string sourceBlobPath, string targetBlobPath, CancellationToken ct)
    {
        var source = Resolve(sourceBlobPath);
        var target = Resolve(targetBlobPath);

        if (!File.Exists(source))
            throw new FileNotFoundException(sourceBlobPath);

        Directory.CreateDirectory(Path.GetDirectoryName(target)!);

        File.Copy(source, target, overwrite: true);

        return Task.CompletedTask;
    }

    private string Resolve(string blobPath)
    {

        var full = Path.GetFullPath(Path.Combine(_root, blobPath.Replace('/', Path.DirectorySeparatorChar)));

        if (!full.StartsWith(_root, StringComparison.OrdinalIgnoreCase))
            throw new UnauthorizedAccessException($"Шлях виходить за межі сховища: {blobPath}");

        return full;
    }
}