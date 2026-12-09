namespace TestProject.Options
{
    public class FileBrowserOptions
    {        
        public int MaxSearchResults { get; set; } = 20;
        public long MaxUploadBytes { get; set; } = 100 * 1024 * 1024; // 100 MB
        public string RootPath { get; set; } = string.Empty;
    }
}
