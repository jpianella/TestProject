namespace TestProject.Models
{
    public record FileDownloadDto
    {
        public required Stream Stream { get; init; }
        public required string Name { get; init; }
        public required string ContentType { get; init; }
    }
}
