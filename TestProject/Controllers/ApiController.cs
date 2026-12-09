using Microsoft.AspNetCore.Mvc;
using TestProject.Models;
using TestProject.Services;

namespace TestProject.Controllers
{
    [ApiController]
    [Route("api")]
    public class ApiController : ControllerBase
    {

        private readonly ILogger<ApiController> _logger;
        private readonly IFileService _fileService;

        public ApiController(ILogger<ApiController> logger, IFileService fileService)
        {
            _logger = logger;
            _fileService = fileService;
        }

        [HttpGet("browse")]
        public ActionResult<DirectoryListingDto> Browse([FromQuery] string? path, [FromQuery] int page = 0, [FromQuery] string searchPattern = "*") =>
            Ok(_fileService.GetFolderContents(path ?? string.Empty, page, searchPattern));

        [HttpPost("create-directory")]
        public ActionResult<CreateDirectoryResultDto> CreateDirectory([FromQuery] string? path, [FromQuery] string folderName) =>
            Ok(_fileService.CreateDirectory(path ?? string.Empty, folderName));

        [HttpDelete("delete-directory")]
        public ActionResult<DeleteDirectoryResultDto> DeleteDirectory([FromQuery] string? path, [FromQuery] string folderName) =>
            Ok(_fileService.DeleteDirectory(path ?? string.Empty, folderName));

        [HttpDelete("delete-file")]
        public ActionResult<DeleteFileResultDto> DeleteFile([FromQuery] string? path, [FromQuery] string fileName) =>
            Ok(_fileService.DeleteFile(path ?? string.Empty, fileName));

        [HttpGet("download")]
        public ActionResult Download([FromQuery] string path)
        {
            var fileDownloadDto = _fileService.OpenFile(path);
            return File(fileDownloadDto.Stream, fileDownloadDto.ContentType, fileDownloadDto.Name, enableRangeProcessing: true);
        }

        [HttpPost("upload")]
        public async Task<IActionResult> Upload([FromQuery] string? path, IFormFile file, CancellationToken ct) => 
            Ok(await _fileService.UploadAsync(path ?? string.Empty, file, ct));
    }
}