using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using System.Runtime.Versioning;
using System.Windows.Forms;
using System.Threading;
using System.Threading.Tasks;
using System.Text.Json;

namespace VibeShootoutGemini
{
    internal class Program
    {


        static string GetTomorrow()
        {
            var tomorrow = DateTime.UtcNow.AddDays(1);
            return tomorrow.ToString("yyyy-MM-dd");
        }

        [STAThread]
        [SupportedOSPlatform("windows")]
        static void Main(string[] args)
        {
            var config = AppConfig.Load();
            var sseHub = new SseHub();
            using var http = new HttpClient();
            var ollama = new OllamaClient(http);
            var openai = new OpenAIClient(http);

            var startTime = DateTime.UtcNow;
            Console.WriteLine($"VibeShootoutGemini started at {startTime:O}");


            //var x = new List<string>();
            //x.Add("1");
            //x.Add("2");
            //x.Add("3");

            //Console.WriteLine(string.Join(", ", x) + GetTomorrow());







            // shared watcher state
            var watcherLock = new object();
            RepoWatcher? watcher = null;

            // function to (re)build the repo watcher when config changes
            void RebuildWatcher()
            {
                lock (watcherLock)
                {
                    watcher?.Dispose();
                    watcher = null;

                    var path = config.RepoPath;
                    if (!string.IsNullOrWhiteSpace(path) && Directory.Exists(path))
                    {
                        watcher = new RepoWatcher(path, () =>
                        {
                            _ = Task.Run(async () =>
                            {
                                try
                                {
                                    var diff = GitHelper.GetWorkingDiff(path);
                                    if (string.IsNullOrWhiteSpace(diff)) return;

                                    var provider = (config.Provider ?? "ollama").ToLowerInvariant();
                                    var which = provider == "openai" ? "OpenAI" : "Ollama";
                                    await sseHub.BroadcastAsync("status", new { kind = "started", text = $"Sending diff to {which} ({config.LLMModel})...", provider = which, model = config.LLMModel, repo = path, timestamp = DateTimeOffset.UtcNow });

                                    string review;
                                    if (provider == "openai")
                                    {
                                        review = await openai.GenerateAsync(config.OpenAIUrl, config.LLMModel, config.CodeReviewPrompt, diff, CancellationToken.None);
                                    }
                                    else
                                    {
                                        review = await ollama.GenerateAsync(config.OllamaUrl, config.LLMModel, config.CodeReviewPrompt, diff, CancellationToken.None);
                                    }

                                    await sseHub.BroadcastAsync("review", new { text = review, provider = which, model = config.LLMModel, repo = path, timestamp = DateTimeOffset.UtcNow });
                                }
                                catch (Exception ex)
                                {
                                    await sseHub.BroadcastAsync("status", new { kind = "error", text = ex.Message, timestamp = DateTimeOffset.UtcNow });
                                }
                            });
                        });
                    }
                }
            }

            // Start the web server on a dedicated background thread (MTA)
            var serverThread = new Thread(() =>
            {
                var builder = WebApplication.CreateBuilder(args);
                builder.WebHost.UseUrls("http://localhost:5632");
                builder.Services.AddRouting();
                builder.Services.ConfigureHttpJsonOptions(o =>
                {
                    o.SerializerOptions.PropertyNamingPolicy = null;
                    o.SerializerOptions.PropertyNameCaseInsensitive = true;
                });
                builder.Services.AddSingleton(sseHub);

                var app = builder.Build();

                var webRoot = Path.Combine(AppContext.BaseDirectory, "wwwroot");
                Directory.CreateDirectory(webRoot);

                app.UseDefaultFiles(new DefaultFilesOptions
                {
                    DefaultFileNames = new List<string> { "index.html" }
                });
                app.UseStaticFiles(new StaticFileOptions
                {
                    FileProvider = new PhysicalFileProvider(webRoot)
                });

                var jsonOptions = new JsonSerializerOptions
                {
                    PropertyNamingPolicy = null,
                    PropertyNameCaseInsensitive = true
                };

                app.MapGet("/api/config/load", () => Results.Json(config, jsonOptions));
                app.MapPost("/api/config/save", async (HttpRequest req) =>
                {
                    var cfg = await req.ReadFromJsonAsync<AppConfig>();
                    if (cfg is null) return Results.BadRequest();
                    try
                    {
                        cfg.Save();
                        // swap current config and rebuild watcher to use new settings
                        config = cfg;
                        RebuildWatcher();
                        return Results.Ok();
                    }
                    catch (Exception ex)
                    {
                        return Results.Problem(ex.Message);
                    }
                });

                app.MapGet("/api/stream", async (HttpContext ctx, SseHub hub) =>
                {
                    var cts = CancellationTokenSource.CreateLinkedTokenSource(ctx.RequestAborted);
                    await hub.AddClientAsync(ctx.Response, cts.Token);
                });

                app.Run(); // block this MTA thread
            })
            {
                IsBackground = true,
                Name = "WebServerThread",
                Priority = ThreadPriority.Normal
            };
            serverThread.SetApartmentState(ApartmentState.MTA);
            serverThread.Start();

            // build initial watcher from loaded config
            RebuildWatcher();

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            // Create form and defer WebView2 initialization to Form.Load (UI thread is STA)
            var form = new MainForm("http://localhost:5632/");

            Application.Run(form);

            // cleanup
            lock (watcherLock)
            {
                watcher?.Dispose();
                watcher = null;
            }
        }
    }
}
