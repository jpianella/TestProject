namespace TestProject.Models
{
    public record DirectoryListingDto
    {
        public string Path { get; init; }
        public List<FileEntryDto> Entries { get; init; } = [];
        public int FolderCount { get; init; }
        public int FileCount { get; init; }
        public long TotalFileSize { get; init; }
        public int Page { get; init; }
        public int TotalPages { get; init; }
        public int PageSize { get; init; }
    }
}
