using System.Text.Json;
using FrequencyMonitor.Models;
namespace FrequencyMonitor.Services;
public interface IDataSource : IDisposable { string Name { get; } Task<Measurement> ReadAsync(CancellationToken ct); }
public abstract class DeviceBase : IDataSource
{
    public abstract string Name { get; }
    public abstract Task<Measurement> ReadAsync(CancellationToken ct);
    public virtual void Dispose() { }
}
public sealed class DemoSource : DeviceBase
{
    private long _sequence;
    public override string Name => "Mô phỏng cục bộ";
    public override async Task<Measurement> ReadAsync(CancellationToken ct)
    {
        await Task.Delay(500, ct);
        long pulses = 1_000_000 + Random.Shared.Next(-1500,1501);
        return new Measurement { Sequence=++_sequence, GateUs=1_000_000, Pcnt=pulses/16, Remainder=(int)(pulses%16), Divider=16, Source="demo" };
    }
}
public sealed class HttpSource : DeviceBase
{
    private readonly HttpClient _http;
    private readonly Uri _endpoint;
    public override string Name => "ESP32 qua Wi-Fi";
    public HttpSource(string address)
    {
        if (!Uri.TryCreate(address,UriKind.Absolute,out var uri) || uri.Scheme != "http" || !System.Net.IPAddress.TryParse(uri.Host,out var ip) || ip.AddressFamily != System.Net.Sockets.AddressFamily.InterNetwork || !IsLocalAddress(ip))
            throw new ArgumentException("Nhập địa chỉ HTTP IPv4 nội bộ, ví dụ http://192.168.4.1/api/measurement");
        _endpoint = uri;
        _http = new HttpClient(new HttpClientHandler { AllowAutoRedirect = false, UseProxy = false })
        {
            Timeout = TimeSpan.FromSeconds(5)
        };
    }
    private static bool IsLocalAddress(System.Net.IPAddress ip)
    {
        var bytes = ip.GetAddressBytes();
        return System.Net.IPAddress.IsLoopback(ip) ||
               bytes[0] == 10 ||
               (bytes[0] == 172 && bytes[1] >= 16 && bytes[1] <= 31) ||
               (bytes[0] == 192 && bytes[1] == 168);
    }
    public override async Task<Measurement> ReadAsync(CancellationToken ct)
    {
        var json=await _http.GetStringAsync(_endpoint,ct);
        var m=JsonSerializer.Deserialize<Measurement>(json) ?? throw new InvalidDataException("JSON rỗng.");
        m.Validate(); return m;
    }
    public override void Dispose() => _http.Dispose();
}
