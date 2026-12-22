using System.Collections.Concurrent;
using System.Net;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace ReceiptFish.LiveUploadHarness;

internal sealed class OfflineObjectStore : IAsyncDisposable
{
    private const string Version = "offline-test-version";
    private readonly WebApplication app;
    private readonly ConcurrentDictionary<string, (byte[] Bytes, string ContentType)> objects = new();

    private OfflineObjectStore(WebApplication app) => this.app = app;

    public string ServiceUrl { get; private set; } = string.Empty;

    public static async Task<OfflineObjectStore> StartAsync()
    {
        var builder = WebApplication.CreateSlimBuilder();
        builder.Logging.ClearProviders();
        builder.WebHost.ConfigureKestrel(server => server.Listen(IPAddress.Loopback, 0, listen => listen.UseHttps()));
        var app = builder.Build();
        var store = new OfflineObjectStore(app);
        app.Run(store.HandleAsync);
        await app.StartAsync();
        var address = app.Services.GetRequiredService<IServer>().Features.Get<IServerAddressesFeature>()!.Addresses.Single();
        store.ServiceUrl = $"https://localhost:{new Uri(address).Port}";
        return store;
    }

    public bool Matches(string path, byte[] bytes) =>
        objects.TryGetValue(path, out var item) && item.Bytes.SequenceEqual(bytes) && item.ContentType == "image/png";

    private async Task HandleAsync(HttpContext context)
    {
        var path = context.Request.Path.Value ?? string.Empty;
        if (!path.StartsWith("/offline-test/accounts/", StringComparison.Ordinal))
        {
            context.Response.StatusCode = StatusCodes.Status404NotFound;
            return;
        }

        context.Response.Headers.AccessControlAllowOrigin = "https://localhost:7285";
        context.Response.Headers.AccessControlAllowMethods = "PUT, OPTIONS";
        context.Response.Headers.AccessControlAllowHeaders = "content-type";
        if (HttpMethods.IsOptions(context.Request.Method)) return;

        if (HttpMethods.IsPut(context.Request.Method))
        {
            using var buffer = new MemoryStream();
            await context.Request.Body.CopyToAsync(buffer);
            objects[path] = (buffer.ToArray(), context.Request.ContentType ?? string.Empty);
            context.Response.Headers.ETag = "\"offline-etag\"";
            context.Response.Headers["x-amz-version-id"] = Version;
            return;
        }

        if (HttpMethods.IsHead(context.Request.Method) && objects.TryGetValue(path, out var item))
        {
            context.Response.ContentLength = item.Bytes.Length;
            context.Response.ContentType = item.ContentType;
            context.Response.Headers["x-amz-version-id"] = Version;
            return;
        }

        context.Response.StatusCode = StatusCodes.Status404NotFound;
    }

    public async ValueTask DisposeAsync() => await app.DisposeAsync();
}
