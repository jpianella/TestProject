using TestProject.Models;

namespace TestProject.Services
{
    public interface IFileService
    {
        CreateDirectoryResultDto CreateDirectory(string path, string folderName);
        DeleteDirectoryResultDto DeleteDirectory(string path, string folderName);
        DeleteFileResultDto DeleteFile(string path, string fileName);
        DirectoryListingDto GetFolderContents(string path, int page = 0, string searchPattern = "*");
        FileDownloadDto OpenFile(string path);
        Task<FileUploadResultDto> UploadAsync(string path, IFormFile file, CancellationToken ct);        
    }
}
