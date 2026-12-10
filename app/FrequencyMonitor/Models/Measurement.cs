using System.Text.Json.Serialization;
namespace FrequencyMonitor.Models;
public sealed class Measurement
{
    [JsonPropertyName("sequence")] public long Sequence { get; set; } = -1;
    [JsonPropertyName("gate_us")] public long GateUs { get; set; }
    [JsonPropertyName("pcnt")] public long Pcnt { get; set; } = -1;
    [JsonPropertyName("remainder")] public int Remainder { get; set; } = -1;
    [JsonPropertyName("divider")] public int Divider { get; set; }
    [JsonPropertyName("source")] public string Source { get; set; } = "";
    [JsonIgnore] public DateTimeOffset Timestamp { get; set; } = DateTimeOffset.Now;
    [JsonIgnore] public long Pulses => checked(Pcnt * Divider + Remainder);
    [JsonIgnore] public double FrequencyHz => Pulses * 1_000_000d / GateUs;
    [JsonIgnore] public double? PeriodNs => FrequencyHz > 0 ? 1e9 / FrequencyHz : null;
    [JsonIgnore] public string Bits => Convert.ToString(Remainder, 2).PadLeft(4, '0');
    public void Validate()
    {
        if (Sequence < 0 || GateUs <= 0 || GateUs > 60_000_000 || Pcnt < 0 || Pcnt > int.MaxValue || Divider != 16 || Remainder < 0 || Remainder >= Divider || (Source != "demo" && Source != "hardware"))
            throw new InvalidDataException("Frame thiếu trường hoặc sai giới hạn (divider phải là 16).");
    }
}
