using TestProject.Options;
using TestProject.Services;

namespace TestProject.Tests
{
    public class PathResolverTests
    {
        private readonly string _root;
        private readonly PathResolver _resolver;

        public PathResolverTests()
        {
            _root = Path.Combine(Path.GetTempPath(), "FileBrowserTests", "Root");
            _resolver = new PathResolver(Microsoft.Extensions.Options.Options.Create(new FileBrowserOptions { RootPath = _root }));
        }

        private static PathResolver CreateResolver(string root) => new(Microsoft.Extensions.Options.Options.Create(new FileBrowserOptions { RootPath = root }));

        [Theory]
        [InlineData("")]
        [InlineData(null)]
        [InlineData(".")]
        public void Resolve_EmptyOrDot_ReturnsRoot(string? input)
        {
            Assert.Equal(_root, _resolver.Resolve(input));
        }

        [Theory]
        [InlineData("docs")]
        [InlineData("docs/reports")]
        [InlineData(@"docs\reports")]
        [InlineData("docs/../docs/reports")]   // goes up, but stays inside
        public void Resolve_PathInsideRoot_ReturnsFullPath(string input)
        {
            var result = _resolver.Resolve(input);
            Assert.StartsWith(_root, result);
        }

        [Theory]
        [InlineData("..")]
        [InlineData("../..")]
        [InlineData(@"..\..\Windows")]
        [InlineData("docs/../../outside")]
        [InlineData("../Root2/file.txt")]      // sibling whose name starts with "Root"
        public void Resolve_TraversalOutsideRoot_Throws(string input)
        {
            Assert.Throws<UnauthorizedAccessException>(() => _resolver.Resolve(input));
        }

        [Fact]
        public void Resolve_AbsolutePath_Throws()
        {
            var absolute = Path.GetFullPath(Path.Combine(_root, "..", "elsewhere"));
            Assert.Throws<UnauthorizedAccessException>(() => _resolver.Resolve(absolute));
        }

        [Fact]
        public void ToRelative_RootItself_ReturnsDot()
        {
            Assert.Equal(".", _resolver.ToRelative(_root));
        }

        [Fact]
        public void Resolve_RelativeRoot_StillResolvesInside()
        {
            var resolver = CreateResolver(@".\Root");
            Assert.Equal(Path.Combine(Path.GetFullPath("Root"), "docs"), resolver.Resolve("docs"));
        }

        [Fact]
        public void Resolve_RootWithForwardSlashes_Works()
        {
            var resolver = CreateResolver(_root.Replace('\\', '/'));
            Assert.Equal(Path.Combine(_root, "docs"), resolver.Resolve("docs"));
        }

        [Fact]
        public void Resolve_RootWithTrailingSeparator_Works()
        {
            var resolver = CreateResolver(_root + Path.DirectorySeparatorChar);
            Assert.Equal(_root, resolver.Resolve(""));
            Assert.Equal(Path.Combine(_root, "docs"), resolver.Resolve("docs"));
        }

        [Theory]
        [InlineData("/docs")]                 // leading slash from a client
        [InlineData(@"\Windows")]
        [InlineData(@"C:\Windows")]
        [InlineData(@"D:\data")]
        [InlineData(@"\\server\share\x")]     // UNC
        [InlineData(@"\\?\C:\Windows")]       // device path
        public void Resolve_RootedPaths_Throw(string input)
        {
            Assert.Throws<UnauthorizedAccessException>(() => _resolver.Resolve(input));
        }

        [Fact]
        public void Resolve_AbsolutePathInsideRoot_IsAccepted()
        {
            var inside = Path.Combine(_root, "docs");
            Assert.Equal(inside, _resolver.Resolve(inside));
        }

        [Theory]
        [InlineData("Root2")]         // starts with the root's name
        [InlineData("Root")]          // same name as the root folder
        [InlineData("..backup")]      // starts with dots, but isn't ".."
        [InlineData("a..b")]
        public void Resolve_LegitimateNames_AreAccepted(string input)
        {
            Assert.Equal(Path.Combine(_root, input), _resolver.Resolve(input));
        }

        [Theory]
        [InlineData("docs//reports")]
        [InlineData("docs/./reports")]
        [InlineData("docs/reports/")]
        public void Resolve_OddSeparators_NormalizeInsideRoot(string input)
        {
            Assert.Equal(Path.Combine(_root, "docs", "reports"), _resolver.Resolve(input));
        }

        [Fact]
        public void Resolve_NullCharacter_Throws()
        {
            Assert.Throws<ArgumentException>(() => _resolver.Resolve("docs\0x"));
        }

        [Fact]
        public void Resolve_ErrorMessage_DoesNotLeakRootPath()
        {
            var ex = Assert.Throws<UnauthorizedAccessException>(() => _resolver.Resolve("../x"));
            Assert.DoesNotContain(_root, ex.Message);
        }

        [Fact]
        public void ToRelative_NestedPath_ReturnsRelativePart()
        {
            var full = Path.Combine(_root, "docs", "reports");
            Assert.Equal(Path.Combine("docs", "reports"), _resolver.ToRelative(full));
        }
    }
}