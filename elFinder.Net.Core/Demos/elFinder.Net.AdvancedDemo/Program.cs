using elFinder.Net.AdvancedDemo.Models;
using elFinder.NetCore.Ffmpeg;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using System;

namespace elFinder.Net.AdvancedDemo
{
    public class Program
    {
        public static void Main(string[] args)
        {
            var host = CreateHostBuilder(args).Build();

            using (var scope = host.Services.CreateScope())
            {
                using (var dbContext = scope.ServiceProvider.GetRequiredService<DataContext>())
                {
                    dbContext.AddRange(new AppUser
                    {
                        Id = 1,
                        UserName = "mrdavid",
                        VolumePath = "mrdavid",
                        QuotaInBytes = 500 * (long)Math.Pow(1024, 2),
                    }, new AppUser
                    {
                        Id = 2,
                        UserName = "msdiana",
                        VolumePath = "msdiana",
                        QuotaInBytes = (long)Math.Pow(1024, 3),
                    });

                    dbContext.SaveChanges();
                }

                // Video thumbnails need ffmpeg and ffprobe. A prebuilt copy is downloaded into ./ffmpeg
                // only when neither is already installed. That folder is gitignored. The download is GPL-licensed.
                var ffmpegLogger = host.Services.GetService<ILogger<Program>>();
                try
                {
                    FfmpegBootstrap.EnsureAsync(
                        new FfmpegBootstrapOptions
                        {
                            PreferLinuxSystemDirectory = true,
                            SearchWellKnownLocations = true,
                            SearchApplicationDirectories = true,
                            DownloadDirectory = Path.Combine(Startup.ContentRootPath, "ffmpeg"),
                            DownloadIfMissing = true,
                            RequireFfprobe = true
                        },
                        ffmpegLogger).Wait();
                }
                catch (Exception ex)
                {
                    ffmpegLogger.LogWarning(ex, "FFmpeg setup failed. Video thumbnails are disabled.");
                }
            }
            host.Run();
        }

        public static IHostBuilder CreateHostBuilder(string[] args) =>
            Host.CreateDefaultBuilder(args)
                .ConfigureWebHostDefaults(webBuilder =>
                {
                    webBuilder.UseStartup<Startup>();
                });
    }
}
