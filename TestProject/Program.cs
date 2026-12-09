using Microsoft.AspNetCore.Http.Features;
using TestProject.Middleware;
using TestProject.Options;
using TestProject.Services;

namespace TestProject {
    public class Program {
        public static void Main(string[] args) {
            var builder = WebApplication.CreateBuilder(args);

            // Add services to the container.

            builder.Services.AddControllers();

            builder.Services.AddSingleton<IPathResolver, PathResolver>();
            builder.Services.AddSingleton<IFileService, FileService>();

            builder.Services.AddOptions<FileBrowserOptions>()
                .Bind(builder.Configuration.GetSection("FileBrowser"))
                .Validate(q => !string.IsNullOrWhiteSpace(q.RootPath), "FileBrowser:RootPath is required.")
                .Validate(q => Directory.Exists(q.RootPath), "FileBrowser:RootPath must exist")
                .Validate(q => q.MaxUploadBytes > 0, "FileBrowser:MaxUploadBytes must be greater than zero.")
                .ValidateOnStart();

            var maxUploadBytes = builder.Configuration.GetValue<long>("FileBrowser:MaxUploadBytes");
            var maxRequestBytes = maxUploadBytes + 1024 * 1024;
            builder.WebHost.ConfigureKestrel(q => q.Limits.MaxRequestBodySize = maxRequestBytes);
            builder.Services.Configure<FormOptions>(q => q.MultipartBodyLengthLimit = maxUploadBytes);

            var app = builder.Build();

            // Configure the HTTP request pipeline.

            app.UseMiddleware<ExceptionHandlingMiddleware>();

            app.UseDefaultFiles();

            app.UseHttpsRedirection();

            app.UseStaticFiles();

            app.MapControllers();

            app.Run();
        }
    }
}