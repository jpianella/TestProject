using Microsoft.AspNetCore.StaticFiles;
using Microsoft.Extensions.Options;
using TestProject.Models;
using TestProject.Options;

namespace TestProject.Services
{
    public class FileService : IFileService
    {
        private readonly long _maxUploadBytes;        
        private readonly int _pageSize;
        private readonly IPathResolver _pathResolver;
        private readonly string _rootPath;        

        public FileService(IOptions<FileBrowserOptions> options, IPathResolver pathResolver)
        {
            _maxUploadBytes = options.Value.MaxUploadBytes;            
            _pageSize = options.Value.MaxSearchResults;
            _rootPath = Path.GetFullPath(options.Value.RootPath);
            _pathResolver = pathResolver;
        }

        public CreateDirectoryResultDto CreateDirectory(string path, string folderName)
        {
            var parent = _pathResolver.Resolve(path ?? string.Empty);
            if (!Directory.Exists(parent))
            {
                throw new DirectoryNotFoundException("Parent directory not found.");
            }

            var validatedFolderName = ValidateEntryName(folderName, "folder");
            var target = _pathResolver.Resolve(Path.Combine(path ?? string.Empty, validatedFolderName));

            if (Directory.Exists(target) || File.Exists(target))
            {
                throw new InvalidOperationException($"'{validatedFolderName}' already exists.");
            }

            Directory.CreateDirectory(target);

            return new CreateDirectoryResultDto { Success = true, Path = _pathResolver.ToRelative(target) };
        }

        public DeleteDirectoryResultDto DeleteDirectory(string path, string folderName)
        {
            var parent = _pathResolver.Resolve(path ?? string.Empty);
            if (!Directory.Exists(parent))
            {
                throw new DirectoryNotFoundException("Parent directory not found.");
            }

            var validatedFolderName = ValidateEntryName(folderName, "folder");

            var target = _pathResolver.Resolve(Path.Combine(path ?? string.Empty, validatedFolderName));

            // never delete the root itself
            if (string.Equals(target.TrimEnd(Path.DirectorySeparatorChar), _rootPath.TrimEnd(Path.DirectorySeparatorChar),
                    StringComparison.OrdinalIgnoreCase))
            {
                throw new UnauthorizedAccessException("The root directory cannot be deleted.");
            }

            var info = new DirectoryInfo(target);
            if (!info.Exists)
            {
                throw new DirectoryNotFoundException("Directory not found.");
            }

            if (info.EnumerateFileSystemInfos().Any())
            {
                throw new InvalidOperationException("The directory is not empty.");
            }

            try
            {
                info.Delete(recursive: false);
            }
            catch (IOException)
            {
                throw new InvalidOperationException("The directory is in use and can't be deleted right now.");   // 409
            }
            catch (UnauthorizedAccessException)
            {
                throw new UnauthorizedAccessException("Access denied. The directory may be read-only.");   // 403, safe message
            }

            return new DeleteDirectoryResultDto { Success = true };
        }

        public DeleteFileResultDto DeleteFile(string path, string fileName)
        {
            var parent = _pathResolver.Resolve(path ?? string.Empty);
            if (!Directory.Exists(parent))
            {
                throw new DirectoryNotFoundException($"Directory not found: {path}");
            }

            var validatedFileName = ValidateEntryName(fileName, "file");

            var target = _pathResolver.Resolve(Path.Combine(path ?? string.Empty, validatedFileName));

            if (Directory.Exists(target))
                throw new ArgumentException($"That is a directory, not a file: {fileName}");

            if (!File.Exists(target))
                throw new FileNotFoundException($"File not found: {fileName}");

            try
            {
                File.Delete(target);
            }
            catch (IOException)
            {
                throw new InvalidOperationException("The file is in use and can't be deleted right now.");
            }
            catch (UnauthorizedAccessException)
            {
                throw new UnauthorizedAccessException("Access denied. The file may be read-only.");
            }

            return new DeleteFileResultDto { Success = true };
        }

        public DirectoryListingDto GetFolderContents(string path, int page = 0, string searchPattern = "*")
        {
            var fullPath = _pathResolver.Resolve(path ?? string.Empty);

            if (!Directory.Exists(fullPath))
            {
                throw new DirectoryNotFoundException($"Directory not found: {path}");
            }

            var directoryInfo = new DirectoryInfo(fullPath);
            var enumOptions = new EnumerationOptions { IgnoreInaccessible = true };

            var entries = new List<FileEntryDto>();
            var folderPath = _pathResolver.ToRelative(fullPath);
            int folderCount = 0;
            int fileCount = 0;
            long totalSize = 0;

            foreach (var fileSystemInfo in directoryInfo.EnumerateFileSystemInfos(searchPattern, enumOptions))
            {
                var isDirectory = fileSystemInfo is DirectoryInfo;
                var size = fileSystemInfo is FileInfo file ? file.Length : 0;

                entries.Add(new FileEntryDto
                {
                    Name = fileSystemInfo.Name,
                    Path = string.IsNullOrEmpty(folderPath) ? fileSystemInfo.Name : $"{folderPath}/{fileSystemInfo.Name}",
                    IsDirectory = isDirectory,
                    Size = size,
                    Modified = fileSystemInfo.LastWriteTimeUtc
                });

                if (isDirectory) folderCount++;
                else fileCount++;

                totalSize += size;
            }

            entries.Sort((a, b) =>
            {
                var byType = b.IsDirectory.CompareTo(a.IsDirectory);
                return byType != 0 ? byType : string.Compare(a.Name, b.Name, StringComparison.OrdinalIgnoreCase);
            });

            var pagedEntries = entries.Skip(page * _pageSize).Take(_pageSize).ToList();

            return new DirectoryListingDto
            {
                Path = folderPath,
                Entries = pagedEntries,
                FolderCount = folderCount,
                FileCount = fileCount,
                TotalFileSize = totalSize,
                Page = page,
                PageSize = _pageSize,
                TotalPages = (int)Math.Ceiling((double)(fileCount + folderCount) / _pageSize)
            };
        }

        public FileDownloadDto OpenFile(string path)
        {
            if (string.IsNullOrWhiteSpace(path))
                throw new ArgumentException("A file path is required.");

            var fullPath = _pathResolver.Resolve(path);

            if (!File.Exists(fullPath))
                throw new FileNotFoundException("File not found.");

            var stream = new FileStream(
                fullPath,
                FileMode.Open,
                FileAccess.Read,
                FileShare.Read,
                bufferSize: 64 * 1024,
                FileOptions.Asynchronous | FileOptions.SequentialScan);

            var name = Path.GetFileName(fullPath);

            return new FileDownloadDto { 
                Stream = stream, 
                Name = name, 
                ContentType = GetContentType(name) 
            };
        }

        public async Task<FileUploadResultDto> UploadAsync(string path, IFormFile file, CancellationToken ct)
        {
            ArgumentNullException.ThrowIfNull(file);

            var folder = _pathResolver.Resolve(path ?? string.Empty);
            if (!Directory.Exists(folder))
            {
                throw new DirectoryNotFoundException("Directory not found.");
            }

            if (file.Length == 0)
            {
                throw new ArgumentException("File is empty.");
            }

            if(file.Length > _maxUploadBytes)
            {
                throw new ArgumentException($"File exceeds the maximum allowed size of {_maxUploadBytes} bytes.");
            }

            var sanitizedFileName = SanitizeFileName(file.FileName);
            var (target, stream) = CreateUniqueFile(folder, sanitizedFileName);

            try
            {
                await using (stream)
                {
                    await file.CopyToAsync(stream, ct);
                }
            }
            catch 
            { 
                File.Delete(target);
                throw;
            }
            
            return new FileUploadResultDto { Success = true };
        }



        #region Private Helpers

        private static (string Path, FileStream Stream) CreateUniqueFile(string folder, string name)
        {
            var baseName = Path.GetFileNameWithoutExtension(name);
            var extension = Path.GetExtension(name);

            for (var i = 0; ; i++)
            {
                var candidate = Path.Combine(folder, i == 0 ? name : $"{baseName} ({i}){extension}");
                try
                {
                    // CreateNew fails if the file exists, so the check and create are one atomic step
                    var stream = new FileStream(candidate, FileMode.CreateNew, FileAccess.Write,
                        FileShare.None, 64 * 1024, useAsync: true);
                    return (candidate, stream);
                }
                catch (IOException) when (File.Exists(candidate))
                {
                    // name taken, try the next suffix
                }
            }
        }

        private static readonly FileExtensionContentTypeProvider ContentTypes = new();
        private static string GetContentType(string fileName) => ContentTypes.TryGetContentType(fileName, out var type) ? type : "application/octet-stream";

        private static string SanitizeFileName(string clientName)
        {
            // keep only the last segment, whatever separator the client used
            var name = Path.GetFileName(clientName.Replace('\\', '/'));

            foreach (var c in Path.GetInvalidFileNameChars())
            {
                name = name.Replace(c, '_');
            }

            name = name.Trim().TrimEnd('.');   // Windows ignores trailing dots and spaces

            if (string.IsNullOrWhiteSpace(name))
            {
                throw new ArgumentException("Invalid file name.");
            }

            return name;
        }     

        private const int _maxNameLength = 100;
        private static string ValidateEntryName(string? name, string kind)
        {
            var trimmed = name?.Trim();            

            if (string.IsNullOrWhiteSpace(trimmed)
                || trimmed is "." or ".."
                || trimmed.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
            {
                throw new ArgumentException($"Invalid {kind} name.");
            }

            if (trimmed.Length > _maxNameLength)
            {
                throw new ArgumentException($"The {kind} name can't be longer than {_maxNameLength} characters.");
            }

            return trimmed;
        }

        #endregion
    }
}
