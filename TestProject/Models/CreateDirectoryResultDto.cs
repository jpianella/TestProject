namespace TestProject.Models
{
    public record CreateDirectoryResultDto
    {
        public bool Success { get; init; }
        public required string Path { get; init; }
    }
}
