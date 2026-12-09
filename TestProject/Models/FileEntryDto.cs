namespace TestProject.Models
{
    public record FileEntryDto
    {
        public string Name { get; init; }
        public string Path { get; init; }
        public bool IsDirectory { get; init; }
        public long Size { get; init; }
        public DateTime Modified { get; init; }
    }
}
