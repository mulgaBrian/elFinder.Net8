using elFinder.Net.AspNetCore.Extensions;
using elFinder.Net.AspNetCore.Helper;
using elFinder.Net.Core;
using elFinder.Net.Core.Http;
using elFinder.Net.Core.Models.Command;
using elFinder.Net.Drivers.FileSystem.Helpers;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Primitives;

namespace elFinder.Net.Demo.Controllers
{
    [Route("/api/files")]
    public class FilesController : Controller
    {
        private readonly IConnector _connector;
        private readonly IDriver _driver;
        private readonly IWebHostEnvironment _env;
        private readonly string _thumbFolder = ".thumb";
        public static string TempPath { get; set; } = string.Empty;  // Path.GetTempPath();

        public FilesController(IConnector connector, IDriver driver, IWebHostEnvironment env)
        {
            _env = env;
            _connector = connector;
            _driver = driver;
            TempPath = Path.Join(env.ContentRootPath, "temp");
        }

        [Route("connector")]
        public async Task<IActionResult> Connector()
        {
            try
            {
                await SetupConnectorAsync();
                Core.Models.Command.ConnectorCommand cmd = ConnectorHelper.ParseCommand(Request);
                CancellationTokenSource ccTokenSource = ConnectorHelper.RegisterCcTokenSource(HttpContext);

                // Replace spaces in uploaded file name.
                if (cmd.Cmd == ConnectorCommand.Cmd_Upload)
                {
                    // Case 1: for chunking upload
                    if (cmd.Args.TryGetValue(ConnectorCommand.Param_Chunk, out StringValues chunk) && chunk.ToString().Length > 0)
                    {
                        var isChunkMerge = !cmd.Args.TryGetValue(ConnectorCommand.Param_Cid, out StringValues cid) || cid.ToString().Length == 0;
                        if (isChunkMerge)
                        {
                            string fileName = cmd.Form["upload[]"]!.ToString().Replace(" ", "-");
                            //fileName = fileName.Replace(" ", "-");
                            var overrideForm = new Dictionary<string, StringValues>(cmd.Form)
                            {
                                [ConnectorCommand.Param_Upload] = fileName
                            };
                            cmd.Form = overrideForm;
                        }
                    }
                    else
                    {
                        // Case 2: for non-chunking upload
                        cmd.Files = cmd.Files?.Select(f =>
                            new FormFileWrapper(f.OpenReadStream(), f.Length, f.Name, f.FileName.Replace(" ", "-")))!;
                    }
                }

                Core.Models.Result.ConnectorResult conResult = await _connector.ProcessAsync(cmd, ccTokenSource);
                IActionResult actionResult = conResult.ToActionResult(HttpContext);
                return actionResult;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"FileSystem.Connector {ex.Message}");
                return Json(new { error = ex.Message });
            }
        }

        [Route("thumb/{target}")]
        public async Task<IActionResult> Thumb(string target)
        {
            try
            {
                await SetupConnectorAsync();
                Core.Services.Drawing.ImageWithMimeType thumb = await _connector.GetThumbAsync(target, HttpContext.RequestAborted);
                IActionResult actionResult = ConnectorHelper.GetThumbResult(thumb);
                return actionResult;
            }
            catch (Exception ex)
            {
                //var msg = ex.Message;
                Console.WriteLine(ex.Message + Environment.NewLine);
                throw;
            }
        }

        private async Task SetupConnectorAsync()
        {
            CancellationToken cancellationToken = HttpContext.RequestAborted;
            var volume = new Volume(_driver,
                PathHelper.GetFullPath(Path.Join(_env.WebRootPath, "images")), //Startup.MapPath("images"),
                TempPath,
                $"",
                $"/api/files/thumb/",
                thumbnailDirectory: PathHelper.GetFullPath(Path.Join(_env.WebRootPath, ".thumb", "images")))
            {
                StartDirectory = PathHelper.GetFullPath(Path.Join(_env.WebRootPath, "images")),
                Name = "Images",
                MaxUploadConnections = 3,
                VolumeId = "v1_"
            };

            _connector.AddVolume(volume);
            await volume.Driver.SetupVolumeAsync(volume);

            var volume2 = new Volume(_driver,
                PathHelper.GetFullPath(Path.Join(_env.WebRootPath, "downloads")),
                TempPath,
                "/downloads",
                "/api/files/thumb/",
                thumbnailDirectory: PathHelper.GetFullPath(Path.Join(_env.WebRootPath, ".thumb", "downloads")))
            {
                Name = "Downloads",
                StartDirectory = PathHelper.GetFullPath(Path.Join(_env.WebRootPath, "downloads")),
                MaxUploadConnections = 3,
                VolumeId = "v2_"
            };

            _connector.AddVolume(volume2);
            await volume2.Driver.SetupVolumeAsync(volume2, cancellationToken);

            var volume3 = new Volume(_driver,
                PathHelper.GetFullPath(Path.Join(_env.WebRootPath, "help")),
                TempPath,
                "/help",
                "/api/files/thumb/",
                thumbnailDirectory: PathHelper.GetFullPath(Path.Join(_env.WebRootPath, ".thumb", "help")))
            {
                Name = "Help",
                StartDirectory = PathHelper.GetFullPath(Path.Join(_env.WebRootPath, "help")),
                MaxUploadConnections = 3,
                VolumeId = "v3_"
            };

            _connector.AddVolume(volume3);

            // Events
            _driver.OnBeforeMove.Add((fileSystem, newDest, isOverwrite) =>
      {
          Console.WriteLine("Move: " + fileSystem.FullName);
          Console.WriteLine("To: " + newDest);
          return Task.CompletedTask;
      });
        }
    }
}
