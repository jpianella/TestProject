using Microsoft.Extensions.Options;
using TestProject.Options;

namespace TestProject.Services
{
    public class PathResolver : IPathResolver
    {
        private readonly string _rootPath;

        public PathResolver(IOptions<FileBrowserOptions> options)
        {
            _rootPath = options.Value.RootPath;
        }

        public string Resolve(string? relativePath)
        {
            var fullPath = Path.GetFullPath(Path.Combine(_rootPath, relativePath ?? string.Empty));

            // nomralize: drop trailing separator unless the path is a filesystem root
            var trimmed= Path.TrimEndingDirectorySeparator(fullPath);
            var root = Path.TrimEndingDirectorySeparator(Path.GetFullPath(_rootPath));

            // must be the root itself, or inside it
            var rootWithSeparator = root + Path.DirectorySeparatorChar;

            if (!trimmed.StartsWith(rootWithSeparator, StringComparison.OrdinalIgnoreCase)
                && !string.Equals(trimmed, root, StringComparison.OrdinalIgnoreCase))
            {
                throw new UnauthorizedAccessException("Path is outside the root.");
            }

            return trimmed;
        }

        public string ToRelative(string fullPath)
        {
            return Path.GetRelativePath(_rootPath, fullPath);
        }
    }
}
