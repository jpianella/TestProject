namespace TestProject.Services
{
    public interface IPathResolver
    {
        string Resolve(string? relativePath);
        string ToRelative(string fullPath);
    }
}
