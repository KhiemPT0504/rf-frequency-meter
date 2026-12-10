using Microsoft.Maui.Storage;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Globalization;
using System.Text;
using System.Text.Json;
using FrequencyMonitor.Models;
using FrequencyMonitor.Services;
namespace FrequencyMonitor.ViewModels;
public sealed class MonitorViewModel : INotifyPropertyChanged
{
    private readonly List<Measurement> _history = new();
    private readonly List<Measurement> _session = new();
    private readonly string _path=Path.Combine(FileSystem.AppDataDirectory,"history.json");
    private string _status="Chưa kết nối";
    public string Status { get => _status; set { _status=value; Changed(); } }
    public IReadOnlyList<Measurement> History => _history;
    public IReadOnlyList<Measurement> Session => _session;
    public event PropertyChangedEventHandler? PropertyChanged;
    private void Changed([CallerMemberName]string? name=null) => PropertyChanged?.Invoke(this,new(name));
    public void Load()
    {
        if (!File.Exists(_path)) return;
        var records=JsonSerializer.Deserialize<List<SavedFrame>>(File.ReadAllText(_path)) ?? new();
        foreach(var r in records.TakeLast(2000)) { r.Frame.Validate(); r.Frame.Timestamp=r.Time; _history.Add(r.Frame); }
    }
    public void NewSession() => _session.Clear();
    public void Add(Measurement m)
    {
        m.Validate(); _history.Add(m); _session.Add(m);
        if(_history.Count>2000) _history.RemoveAt(0);
        if(_session.Count>2000) _session.RemoveAt(0);
    }
    public void Save()
    {
        var tmp=_path+".tmp";
        File.WriteAllText(tmp,JsonSerializer.Serialize(_history.Select(m=>new SavedFrame(m,m.Timestamp))));
        File.Move(tmp,_path,true);
    }
    public void Clear() { _history.Clear(); _session.Clear(); Save(); }
    public async Task<string> ExportAsync()
    {
        var file=Path.Combine(FileSystem.CacheDirectory,$"rf_measurements_{DateTime.Now:yyyyMMdd_HHmmss}.csv");
        var sb=new StringBuilder("timestamp,source,sequence,gate_us,pcnt,remainder,divider,pulses,frequency_hz,period_ns\n");
        foreach(var m in _history) sb.AppendLine(FormattableString.Invariant($"{m.Timestamp:O},{m.Source},{m.Sequence},{m.GateUs},{m.Pcnt},{m.Remainder},{m.Divider},{m.Pulses},{m.FrequencyHz:F6},{m.PeriodNs:F6}"));
        await File.WriteAllTextAsync(file,sb.ToString(),new UTF8Encoding(true)); return file;
    }
    public sealed record SavedFrame(Measurement Frame,DateTimeOffset Time);
}
