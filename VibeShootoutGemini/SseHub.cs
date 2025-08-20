using System.Collections.Concurrent;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Http;

namespace VibeShootoutGemini;

public class SseHub
{
    private readonly ConcurrentDictionary<Guid, HttpResponse> _clients = new();

    public async Task AddClientAsync(HttpResponse response, CancellationToken ct)
    {
        response.Headers.Append("Cache-Control", "no-cache");
        response.Headers.Append("Content-Type", "text/event-stream");
        response.Headers.Append("X-Accel-Buffering", "no");
        var id = Guid.NewGuid();
        _clients[id] = response;
        try
        {
            // send initial comment to open connection
            await response.Body.FlushAsync(ct);
            await Task.Delay(Timeout.Infinite, ct);
        }
        catch (OperationCanceledException) { }
        finally
        {
            _clients.TryRemove(id, out _);
        }
    }

    public async Task BroadcastAsync(string eventName, object payload, CancellationToken ct = default)
    {
        var json = JsonSerializer.Serialize(payload);
        var data = $"event: {eventName}\n" +
                   $"data: {json}\n\n";
        var bytes = Encoding.UTF8.GetBytes(data);
        foreach (var kvp in _clients.ToArray())
        {
            try
            {
                await kvp.Value.Body.WriteAsync(bytes, ct);
                await kvp.Value.Body.FlushAsync(ct);
            }
            catch
            {
                _clients.TryRemove(kvp.Key, out _);
            }
        }
    }
}
