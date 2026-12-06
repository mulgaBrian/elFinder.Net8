using elFinder.Net.AspNetCore.Extensions;
using elFinder.Net.Drivers.FileSystem.Extensions;
using elFinder.Net.Drivers.FileSystem.Services;
using elFinder.NetCore.Ffmpeg;
using Microsoft.AspNetCore.ResponseCompression;
using Microsoft.AspNetCore.StaticFiles;
using System.Text.Json.Serialization;

var builder = WebApplication.CreateBuilder(args);
IConfigurationRoot config = new ConfigurationBuilder()
  .SetBasePath(System.IO.Directory.GetCurrentDirectory())
  .AddJsonFile("appsettings.json", false)
  .AddJsonFile($"appsettings.{builder.Environment.EnvironmentName}.json", true, true)
  .Build();
builder.Configuration.AddConfiguration(config);

#region elFinder
builder.Services.AddElFinderAspNetCore()
    .AddFileSystemDriver(tempFileCleanerConfig: (opt) =>
    {
        opt.ScanFolders.Add(Path.Join(builder.Environment.ContentRootPath, "\\temp"), TempFileCleanerOptions.DefaultUnmanagedLifeTime);
    });
#endregion

builder.Services.AddResponseCompression(options =>
{
    options.EnableForHttps = true;
    options.Providers.Add<GzipCompressionProvider>();
});

builder.Services.Configure<GzipCompressionProviderOptions>(options => options.Level = System.IO.Compression.CompressionLevel.Fastest);

builder.Services.AddRazorPages();
builder.Services.AddControllersWithViews()
  .AddJsonOptions(options =>
  {
      options.JsonSerializerOptions.WriteIndented = true;
      options.JsonSerializerOptions.PropertyNamingPolicy = null;
      options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
      options.JsonSerializerOptions.DictionaryKeyPolicy = null;
  });

var app = builder.Build();


// Video thumbnails need ffmpeg and ffprobe. A prebuilt copy is downloaded into ./ffmpeg
// only when neither is already installed. That folder is gitignored. The download is GPL-licensed.
var ffmpegLogger = app.Services.GetService<ILogger<Program>>();
try
{
    await FfmpegBootstrap.EnsureAsync(
        new FfmpegBootstrapOptions
        {
            PreferLinuxSystemDirectory = true,
            SearchWellKnownLocations = true,
            SearchApplicationDirectories = true,
            DownloadDirectory = Path.Combine(app.Environment.ContentRootPath, "ffmpeg"),
            DownloadIfMissing = true,
            RequireFfprobe = true
        },
        ffmpegLogger);
}
catch (Exception ex)
{
    ffmpegLogger.LogWarning(ex, "FFmpeg setup failed. Video thumbnails are disabled.");
}

var provider = new FileExtensionContentTypeProvider();
provider.Mappings.Add(".mkv", "video/x-matroska");

app.UseStaticFiles(new StaticFileOptions
{
    ContentTypeProvider = provider
});

app.UseRouting();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Files}/{action=Index}");
app.MapRazorPages();

app.Run();
