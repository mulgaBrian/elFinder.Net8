using elFinder.Net.AspNetCore.Extensions;
using elFinder.Net.Core;
using elFinder.Net.Drivers.FileSystem.Extensions;
using elFinder.Net.Drivers.FileSystem.Helpers;
using elFinder.Net.Drivers.FileSystem.Services;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.ResponseCompression;
using Microsoft.AspNetCore.StaticFiles;
using Microsoft.Extensions.Hosting;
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

var provider = new FileExtensionContentTypeProvider();
provider.Mappings.Add(".mkv", "video/x-matroska");

app.UseStaticFiles(new StaticFileOptions
{
    ContentTypeProvider = provider
});

app.UseRouting();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Files}/{action=Index}/{id?}");
app.MapRazorPages();

app.Run();

//namespace elFinder.Net.Demo8
//{
//    public class Program
//    {
//        public static void Main(string[] args)
//        {
//            CreateHostBuilder(args).Build().Run();
//        }

//        public static IHostBuilder CreateHostBuilder(string[] args) =>
//            Host.CreateDefaultBuilder(args)
//                .ConfigureWebHostDefaults(webBuilder =>
//                {
//                    webBuilder.UseStartup<Startup>();
//                });
//    }
//}
