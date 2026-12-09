using System.Text;
using Microsoft.AspNetCore.Http;
using TestProject.Options;
using TestProject.Services;

namespace TestProject.Tests
{
    public class FileServiceTests : IDisposable
    {
        private readonly string _root;
        private readonly FileService _service;

        public FileServiceTests()
        {
            _root = Path.Combine(Path.GetTempPath(), "FileServiceTests", Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_root);
            _service = CreateService(maxUploadBytes: 1024, pageSize: 3);
        }

        public void Dispose()
        {
            if (Directory.Exists(_root))
                Directory.Delete(_root, recursive: true);
        }

        private FileService CreateService(long maxUploadBytes, int pageSize)
        {
            var options = Microsoft.Extensions.Options.Options.Create(new FileBrowserOptions
            {
                RootPath = _root,
                MaxUploadBytes = maxUploadBytes,
                MaxSearchResults = pageSize
            });
            return new FileService(options, new PathResolver(options));
        }

        private static IFormFile MakeFile(string name, string content)
        {
            var bytes = Encoding.UTF8.GetBytes(content);
            return new FormFile(new MemoryStream(bytes), 0, bytes.Length, "file", name);
        }

        // ---------- CreateDirectory ----------

        [Fact]
        public void CreateDirectory_Valid_CreatesFolder()
        {
            var result = _service.CreateDirectory("", "docs");

            Assert.True(result.Success);
            Assert.True(Directory.Exists(Path.Combine(_root, "docs")));
            Assert.Equal("docs", result.Path);
        }

        [Fact]
        public void CreateDirectory_AlreadyExists_Throws()
        {
            Directory.CreateDirectory(Path.Combine(_root, "docs"));
            Assert.Throws<InvalidOperationException>(() => _service.CreateDirectory("", "docs"));
        }

        [Fact]
        public void CreateDirectory_ParentMissing_Throws()
        {
            Assert.Throws<DirectoryNotFoundException>(() => _service.CreateDirectory("missing", "docs"));
        }

        [Theory]
        [InlineData("")]
        [InlineData("   ")]
        [InlineData(null)]
        [InlineData(".")]
        [InlineData("..")]
        [InlineData("a/b")]
        [InlineData("a|b")]
        public void CreateDirectory_InvalidName_Throws(string? name)
        {
            Assert.Throws<ArgumentException>(() => _service.CreateDirectory("", name!));
        }

        [Fact]
        public void CreateDirectory_NameTooLong_Throws()
        {
            Assert.Throws<ArgumentException>(() => _service.CreateDirectory("", new string('a', 101)));
        }

        [Fact]
        public void CreateDirectory_TraversalInPath_Throws()
        {
            Assert.Throws<UnauthorizedAccessException>(() => _service.CreateDirectory("..", "x"));
        }

        // ---------- DeleteDirectory ----------

        [Fact]
        public void DeleteDirectory_Empty_Deletes()
        {
            Directory.CreateDirectory(Path.Combine(_root, "docs"));

            var result = _service.DeleteDirectory("", "docs");

            Assert.True(result.Success);
            Assert.False(Directory.Exists(Path.Combine(_root, "docs")));
        }

        [Fact]
        public void DeleteDirectory_NotEmpty_Throws()
        {
            var dir = Directory.CreateDirectory(Path.Combine(_root, "docs"));
            File.WriteAllText(Path.Combine(dir.FullName, "a.txt"), "x");

            Assert.Throws<InvalidOperationException>(() => _service.DeleteDirectory("", "docs"));
            Assert.True(Directory.Exists(dir.FullName));
        }

        [Fact]
        public void DeleteDirectory_Missing_Throws()
        {
            Assert.Throws<DirectoryNotFoundException>(() => _service.DeleteDirectory("", "nope"));
        }

        [Fact]
        public void DeleteDirectory_ParentMissing_Throws()
        {
            Assert.Throws<DirectoryNotFoundException>(() => _service.DeleteDirectory("missing", "docs"));
        }

        [Fact]
        public void DeleteDirectory_DotDot_Throws()
        {
            Assert.Throws<ArgumentException>(() => _service.DeleteDirectory("", ".."));
            Assert.True(Directory.Exists(_root));
        }

        // ---------- DeleteFile ----------

        [Fact]
        public void DeleteFile_Existing_Deletes()
        {
            var file = Path.Combine(_root, "a.txt");
            File.WriteAllText(file, "x");

            var result = _service.DeleteFile("", "a.txt");

            Assert.True(result.Success);
            Assert.False(File.Exists(file));
        }

        [Fact]
        public void DeleteFile_Missing_Throws()
        {
            Assert.Throws<FileNotFoundException>(() => _service.DeleteFile("", "nope.txt"));
        }

        [Fact]
        public void DeleteFile_TargetIsDirectory_Throws()
        {
            Directory.CreateDirectory(Path.Combine(_root, "docs"));
            Assert.Throws<ArgumentException>(() => _service.DeleteFile("", "docs"));
        }

        [Fact]
        public void DeleteFile_ParentMissing_Throws()
        {
            Assert.Throws<DirectoryNotFoundException>(() => _service.DeleteFile("missing", "a.txt"));
        }

        [Fact]
        public void DeleteFile_LockedFile_ThrowsInvalidOperation()
        {
            var file = Path.Combine(_root, "locked.txt");
            File.WriteAllText(file, "x");
            using var lockStream = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.None);

            Assert.Throws<InvalidOperationException>(() => _service.DeleteFile("", "locked.txt"));
        }

        // ---------- GetFolderContents ----------

        [Fact]
        public void GetFolderContents_EmptyRoot_ReturnsEmptyListing()
        {
            var result = _service.GetFolderContents("");

            Assert.Empty(result.Entries);
            Assert.Equal(0, result.FolderCount);
            Assert.Equal(0, result.FileCount);
            Assert.Equal(0, result.TotalPages);
        }

        [Fact]
        public void GetFolderContents_SortsFoldersFirstThenByName()
        {
            File.WriteAllText(Path.Combine(_root, "b.txt"), "x");
            File.WriteAllText(Path.Combine(_root, "a.txt"), "x");
            Directory.CreateDirectory(Path.Combine(_root, "zeta"));
            Directory.CreateDirectory(Path.Combine(_root, "alpha"));

            var result = _service.GetFolderContents("");

            // page size is 3, so only the first 3 entries come back
            Assert.Equal(new[] { "alpha", "zeta", "a.txt" }, result.Entries.Select(e => e.Name));
            Assert.Equal(2, result.FolderCount);
            Assert.Equal(2, result.FileCount);
        }

        [Fact]
        public void GetFolderContents_Paging_ReturnsRemainingOnLastPage()
        {
            for (var i = 0; i < 5; i++)
                File.WriteAllText(Path.Combine(_root, $"f{i}.txt"), "x");

            var page1 = _service.GetFolderContents("", page: 1);

            Assert.Equal(2, page1.Entries.Count);
            Assert.Equal(2, page1.TotalPages);
            Assert.Equal(1, page1.Page);
        }

        [Fact]
        public void GetFolderContents_SumsFileSizes()
        {
            File.WriteAllText(Path.Combine(_root, "a.txt"), "12345");
            File.WriteAllText(Path.Combine(_root, "b.txt"), "123");

            var result = _service.GetFolderContents("");

            Assert.Equal(8, result.TotalFileSize);
        }

        [Fact]
        public void GetFolderContents_SearchPattern_Filters()
        {
            File.WriteAllText(Path.Combine(_root, "a.txt"), "x");
            File.WriteAllText(Path.Combine(_root, "b.log"), "x");

            var result = _service.GetFolderContents("", searchPattern: "*.txt");

            Assert.Single(result.Entries);
            Assert.Equal("a.txt", result.Entries[0].Name);
        }

        [Fact]
        public void GetFolderContents_Missing_Throws()
        {
            Assert.Throws<DirectoryNotFoundException>(() => _service.GetFolderContents("nope"));
        }

        [Theory]
        [InlineData("..")]
        [InlineData("../..")]
        public void GetFolderContents_Traversal_Throws(string path)
        {
            Assert.Throws<UnauthorizedAccessException>(() => _service.GetFolderContents(path));
        }

        // ---------- OpenFile ----------

        [Fact]
        public void OpenFile_Existing_ReturnsStreamNameAndContentType()
        {
            File.WriteAllText(Path.Combine(_root, "a.txt"), "hello");

            var dto = _service.OpenFile("a.txt");
            using (dto.Stream)
            {
                Assert.Equal("a.txt", dto.Name);
                Assert.Equal("text/plain", dto.ContentType);
                Assert.Equal(5, dto.Stream.Length);
            }
        }

        [Fact]
        public void OpenFile_UnknownExtension_FallsBackToOctetStream()
        {
            File.WriteAllText(Path.Combine(_root, "data.zzzunknown"), "x");

            var dto = _service.OpenFile("data.zzzunknown");
            using (dto.Stream)
            {
                Assert.Equal("application/octet-stream", dto.ContentType);
            }
        }

        [Theory]
        [InlineData("")]
        [InlineData("   ")]
        [InlineData(null)]
        public void OpenFile_EmptyPath_Throws(string? path)
        {
            Assert.Throws<ArgumentException>(() => _service.OpenFile(path!));
        }

        [Fact]
        public void OpenFile_Missing_Throws()
        {
            Assert.Throws<FileNotFoundException>(() => _service.OpenFile("nope.txt"));
        }

        [Fact]
        public void OpenFile_Traversal_Throws()
        {
            Assert.Throws<UnauthorizedAccessException>(() => _service.OpenFile("../secret.txt"));
        }

        // ---------- UploadAsync ----------

        [Fact]
        public async Task UploadAsync_Valid_WritesFile()
        {
            var result = await _service.UploadAsync("", MakeFile("a.txt", "hello"), CancellationToken.None);

            Assert.True(result.Success);
            Assert.Equal("hello", File.ReadAllText(Path.Combine(_root, "a.txt")));
        }

        [Fact]
        public async Task UploadAsync_DuplicateName_AddsSuffix()
        {
            await _service.UploadAsync("", MakeFile("a.txt", "one"), CancellationToken.None);
            await _service.UploadAsync("", MakeFile("a.txt", "two"), CancellationToken.None);
            await _service.UploadAsync("", MakeFile("a.txt", "three"), CancellationToken.None);

            Assert.Equal("one", File.ReadAllText(Path.Combine(_root, "a.txt")));
            Assert.Equal("two", File.ReadAllText(Path.Combine(_root, "a (1).txt")));
            Assert.Equal("three", File.ReadAllText(Path.Combine(_root, "a (2).txt")));
        }

        [Theory]
        [InlineData(@"..\..\evil.txt", "evil.txt")]
        [InlineData("../evil.txt", "evil.txt")]
        [InlineData(@"C:\temp\evil.txt", "evil.txt")]
        public async Task UploadAsync_PathInFileName_UsesLastSegmentOnly(string clientName, string expected)
        {
            await _service.UploadAsync("", MakeFile(clientName, "x"), CancellationToken.None);

            Assert.True(File.Exists(Path.Combine(_root, expected)));
        }

        [Fact]
        public async Task UploadAsync_EmptyFile_Throws()
        {
            await Assert.ThrowsAsync<ArgumentException>(() =>
                _service.UploadAsync("", MakeFile("a.txt", ""), CancellationToken.None));
        }

        [Fact]
        public async Task UploadAsync_TooLarge_Throws()
        {
            var big = new string('x', 2048);

            await Assert.ThrowsAsync<ArgumentException>(() =>
                _service.UploadAsync("", MakeFile("big.txt", big), CancellationToken.None));
            Assert.False(File.Exists(Path.Combine(_root, "big.txt")));
        }

        [Fact]
        public async Task UploadAsync_NullFile_Throws()
        {
            await Assert.ThrowsAsync<ArgumentNullException>(() =>
                _service.UploadAsync("", null!, CancellationToken.None));
        }

        [Fact]
        public async Task UploadAsync_FolderMissing_Throws()
        {
            await Assert.ThrowsAsync<DirectoryNotFoundException>(() =>
                _service.UploadAsync("missing", MakeFile("a.txt", "x"), CancellationToken.None));
        }

        [Fact]
        public async Task UploadAsync_Cancelled_DeletesPartialFile()
        {
            using var cts = new CancellationTokenSource();
            cts.Cancel();

            await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
                _service.UploadAsync("", MakeFile("a.txt", "hello"), cts.Token));

            Assert.False(File.Exists(Path.Combine(_root, "a.txt")));
        }
    }
}