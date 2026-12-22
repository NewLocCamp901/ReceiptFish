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

public static class SignedLengthTransportCheck
{
    public static async Task<int> RunAsync()
    {
        const string runId = "0123456789abcdef0123456789abcdef";
        var lengths = new ConcurrentDictionary<string, long>();
        var builder = WebApplication.CreateSlimBuilder();
        builder.Configuration.Sources.Clear();
        builder.Logging.ClearProviders();
        builder.WebHost.ConfigureKestrel(server => server.Listen(IPAddress.Loopback, 0, listen => listen.UseHttps()));
        await using var app = builder.Build();
        app.Run(async context =>
        {
            var path = context.Request.Path.Value ?? string.Empty;
            lengths[path] = context.Request.ContentLength ?? -1;
            if (path == "/reject")
            {
                context.Response.StatusCode = StatusCodes.Status403Forbidden;
                context.Response.ContentType = "application/xml";
                await context.Response.WriteAsync("<Error><Code>SignatureDoesNotMatch</Code></Error>");
            }
            else if (path == "/abort")
            {
                context.Abort();
            }
            else context.Response.StatusCode = StatusCodes.Status404NotFound;
        });
        try
        {
            await app.StartAsync();
            var address = app.Services.GetRequiredService<IServer>().Features.Get<IServerAddressesFeature>()!.Addresses.Single();
            var serviceUrl = $"https://localhost:{new Uri(address).Port}";
            using var client = new HttpClient(new HttpClientHandler { AllowAutoRedirect = false, UseCookies = false })
            {
                Timeout = TimeSpan.FromSeconds(15)
            };
            var item = SignedLengthProbe.CreateObjects(runId)[2];
            var rejectObserved = false;
            var abortObserved = false;
            foreach (var path in new[] { "/reject", "/abort" })
            {
                var url = $"{serviceUrl}{path}?X-Amz-SignedHeaders=content-length%3Bhost";
                try
                {
                    var response = await SignedLengthProbe.UploadMismatchedAsync(client, url, runId, item);
                    Console.WriteLine($"Loopback {path[1..]}: {SignedLengthProbe.DescribeOutcome(response)}.");
                    if (path == "/reject" && response.Status == 403 && response.Code == "SignatureDoesNotMatch") rejectObserved = true;
                }
                catch (HttpRequestException ex)
                {
                    Console.WriteLine($"Loopback {path[1..]}: HttpRequestException, {ex.HttpRequestError}.");
                    if (path == "/reject") rejectObserved = true;
                    else abortObserved = true;
                }
            }
            if (!rejectObserved || !abortObserved || lengths.Count != 2 || lengths.Values.Any(length => length != item.Size))
                throw new InvalidOperationException("The loopback transport check did not observe the expected test requests.");
            Console.WriteLine("Loopback transport check completed; it does not identify the live provider failure.");
            return 0;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Loopback transport check failed ({ex.GetType().Name}); no external storage was contacted.");
            return 1;
        }
    }
}
