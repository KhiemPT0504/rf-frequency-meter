using Microsoft.Maui.ApplicationModel;
using Microsoft.Maui.ApplicationModel.Communication;
using Microsoft.Maui.ApplicationModel.DataTransfer;
using Microsoft.Maui.Storage;
using Microsoft.Maui.Graphics;
using System.Globalization;
using FrequencyMonitor.Models;
using FrequencyMonitor.Services;
using FrequencyMonitor.ViewModels;
namespace FrequencyMonitor.Views;
public sealed class MainPage : ContentPage
{
    static readonly Color Blue=Color.FromArgb("#0868E9"), Dark=Color.FromArgb("#132B46"), Muted=Color.FromArgb("#60738A"), Green=Color.FromArgb("#13804A");
    readonly MonitorViewModel vm=new(); readonly TrendDrawable trend=new();
    readonly Label status=Text("Chưa kết nối",13), source=Text("CHƯA CÓ DỮ LIỆU",13), frequency=Text("—",36), period=Text("—",22), count=Text("—",22), bits=Text("—",22), gate=Text("—",14), stats=Text("—",14), alert=Text("Chọn nguồn dữ liệu để bắt đầu.",14), history=Text("Chưa có bản ghi",13), error=Text("—",14);
    readonly Entry endpoint=new(){Text="http://192.168.4.1/api/measurement",Keyboard=Keyboard.Url,TextColor=Dark,BackgroundColor=Colors.White};
    readonly Entry reference=new(){Placeholder="Tần số chuẩn (Hz), tùy chọn",Keyboard=Keyboard.Numeric,TextColor=Dark,BackgroundColor=Colors.White};
    readonly Picker mode=new(){Title="Nguồn dữ liệu",ItemsSource=new[]{"Demo (giả lập)","ESP32 (Wi-Fi HTTP)"},SelectedIndex=0,TextColor=Dark,BackgroundColor=Colors.White};
    readonly GraphicsView graph; readonly Button start=Btn("Bắt đầu đo"),stop=Btn("Dừng đo"),clear=Btn("Xóa lịch sử");
    CancellationTokenSource? run; Measurement? last;
    public MainPage()
    {
        Title="RF Frequency Monitor"; BackgroundColor=Color.FromArgb("#EDF3FA"); BindingContext=vm;
        graph=new GraphicsView{Drawable=trend,HeightRequest=168,BackgroundColor=Colors.White};
        frequency.TextColor=Green;frequency.FontAttributes=FontAttributes.Bold;source.FontAttributes=FontAttributes.Bold;alert.TextColor=Color.FromArgb("#A45A11");
        status.SetBinding(Label.TextProperty,nameof(MonitorViewModel.Status));stop.IsEnabled=false;
        start.Clicked+=async(_,_)=>await RunAsync();stop.Clicked+=(_,_)=>run?.Cancel();
        var export = Btn("Xuất CSV / lưu / chia sẻ");
        var email = Btn("Gửi email CSV");
        var tab1 = Btn("Dashboard");
        var tab2 = Btn("Lịch sử");
        var tab3 = Btn("Cài đặt");
        export.Clicked+=async(_,_)=>await Safe(async()=>{var path=await vm.ExportAsync();await Share.Default.RequestAsync(new ShareFileRequest{Title="Kết quả đo RF",File=new ShareFile(path)});});
        email.Clicked += async (_, _) => await Safe(async () =>
        {
            if (!Email.Default.IsComposeSupported)
            {
                await DisplayAlertAsync("Gửi email", "Thiết bị chưa hỗ trợ soạn email. Bạn có thể chia sẻ file bằng nút Xuất CSV.", "OK");
                return;
            }

            var path = await vm.ExportAsync();
            var message = new EmailMessage
            {
                Subject = "Kết quả đo RF",
                Body = "Đính kèm CSV. Xem cột source để phân biệt dữ liệu thật và demo.",
                Attachments = new List<EmailAttachment> { new(path) }
            };
            await Email.Default.ComposeAsync(message);
        });
        clear.Clicked+=async(_,_)=>await Safe(async()=>{if(await DisplayAlertAsync("Xóa lịch sử","Xóa tất cả bản ghi lưu trên máy?","Xóa","Hủy")){vm.Clear();last=null;ResetDisplay();RefreshHistory();}});
        reference.TextChanged+=(_,_)=>UpdateError();
        var dash=new VerticalStackLayout{Spacing=10,Children={Card("Tần số đầu vào",frequency,source),Pair(Card("Chu kỳ",period),Card("Tổng số xung",count)),Card("Bộ đếm Q3 Q2 Q1 Q0",bits,gate),Card("Xu hướng tần số (không phải dạng sóng RF)",graph,stats),Card("Kiểm tra kết quả",error,alert),Pair(start,stop)}};
        var hist=new VerticalStackLayout{Spacing=10,IsVisible=false,Children={Card("20 bản ghi gần nhất (lưu tối đa 2000)",history),export,email,clear}};
        var settings=new VerticalStackLayout{Spacing=10,IsVisible=false,Children={Card("Nguồn dữ liệu",mode,Text("URL nội bộ ESP32",13),endpoint,Text("Giá trị máy phát chuẩn",13),reference,Text("Demo không phải kết quả đo thật. HTTP chỉ dùng trong mạng phòng lab.",13))}};
        void Tab(VerticalStackLayout selected){dash.IsVisible=selected==dash;hist.IsVisible=selected==hist;settings.IsVisible=selected==settings;}
        tab1.Clicked+=(_,_)=>Tab(dash);tab2.Clicked+=(_,_)=>{RefreshHistory();Tab(hist);};tab3.Clicked+=(_,_)=>Tab(settings);
        var tabs=new Grid{ColumnDefinitions={new ColumnDefinition(GridLength.Star),new ColumnDefinition(GridLength.Star),new ColumnDefinition(GridLength.Star)},ColumnSpacing=6};tabs.Add(tab1,0);tabs.Add(tab2,1);tabs.Add(tab3,2);
        Content=new ScrollView{Content=new VerticalStackLayout{Padding=14,Spacing=12,Children={new Label{Text="RF Frequency Monitor",FontSize=25,FontAttributes=FontAttributes.Bold,TextColor=Blue},Card("Trạng thái thiết bị",status),tabs,dash,hist,settings,Text("Đồ án học thuật • cần hiệu chuẩn trước khi sử dụng kết quả",12)}}};
        try{vm.Load();RefreshHistory();}catch(Exception ex){vm.Status="Không đọc được lịch sử: "+ex.Message;}
    }
    static Label Text(string t,double size)=>new(){Text=t,FontSize=size,TextColor=Dark,LineBreakMode=LineBreakMode.WordWrap};
    static Button Btn(string t)=>new(){Text=t,BackgroundColor=Blue,TextColor=Colors.White,CornerRadius=9,FontSize=13,MinimumHeightRequest=44};
    static Border Card(string title,params View[] views){var stack=new VerticalStackLayout{Spacing=6};stack.Children.Add(new Label{Text=title,TextColor=Muted,FontSize=13,FontAttributes=FontAttributes.Bold});foreach(var v in views)stack.Children.Add(v);return new Border{Stroke=Color.FromArgb("#DBE5F0"),StrokeThickness=1,StrokeShape=new Microsoft.Maui.Controls.Shapes.RoundRectangle{CornerRadius=12},BackgroundColor=Colors.White,Padding=13,Content=stack};}
    static Grid Pair(View a,View b){var g=new Grid{ColumnDefinitions={new ColumnDefinition(GridLength.Star),new ColumnDefinition(GridLength.Star)},ColumnSpacing=8};g.Add(a,0);g.Add(b,1);return g;}
    async Task Safe(Func<Task> task){try{await task();}catch(Exception e){await DisplayAlertAsync("Lỗi",e.Message,"OK");}}
    async Task RunAsync()
    {
        if(run!=null)return; using var cts=new CancellationTokenSource();run=cts;start.IsEnabled=false;stop.IsEnabled=true;clear.IsEnabled=false;mode.IsEnabled=false;endpoint.IsEnabled=false;vm.NewSession();last=null;ResetDisplay();
        try{
            using IDataSource device=mode.SelectedIndex==1?new HttpSource(endpoint.Text??""):new DemoSource();
            vm.Status="Đang chờ dữ liệu: "+device.Name;long previous=-1;string previousSource="";int duplicates=0;
            while(!cts.IsCancellationRequested){var m=await device.ReadAsync(cts.Token);m.Validate();
                if(m.Source!=previousSource){vm.NewSession();previous=-1;previousSource=m.Source;}
                if(m.Sequence!=previous){previous=m.Sequence;duplicates=0;vm.Add(m);vm.Save();last=m;Show(m);vm.Status=m.Source=="hardware"?"ESP32 • frame phần cứng (chưa hiệu chuẩn)":"Đang chạy • DỮ LIỆU DEMO";}
                else if(++duplicates>=10)throw new TimeoutException("Thiết bị không cập nhật sequence.");
                if(device is HttpSource)await Task.Delay(500,cts.Token);
            }
        }catch(OperationCanceledException) when(cts.IsCancellationRequested){vm.Status="Đã dừng đo";}
        catch(Exception e){vm.Status="Lỗi / mất kết nối";alert.Text=e.Message;}
        finally{run=null;start.IsEnabled=true;stop.IsEnabled=false;clear.IsEnabled=true;mode.IsEnabled=true;endpoint.IsEnabled=true;RefreshHistory();}
    }
    void ResetDisplay(){frequency.Text=period.Text=count.Text=bits.Text=gate.Text=stats.Text=error.Text="—";source.Text="CHƯA CÓ DỮ LIỆU";alert.Text="Chưa nhận frame mới.";trend.Values=Array.Empty<double>();graph.Invalidate();}
    void Show(Measurement m){source.Text=m.Source=="demo"?"DEMO • KHÔNG PHẢI KẾT QUẢ ĐO THẬT":"HARDWARE • CHƯA HIỆU CHUẨN";frequency.Text=$"{m.FrequencyHz:N0} Hz";period.Text=m.PeriodNs is double p?$"{p:N2} ns":"—";count.Text=$"{m.Pulses:N0}";bits.Text=m.Bits;gate.Text=$"PCNT: {m.Pcnt:N0}  |  chia {m.Divider}  |  gate: {m.GateUs/1000d:N3} ms";var a=vm.Session.Select(x=>x.FrequencyHz).ToArray();stats.Text=$"Min {a.Min():N0} • Max {a.Max():N0} • TB {a.Average():N0} Hz";trend.Values=a.TakeLast(60).ToArray();graph.Invalidate();alert.Text=m.Pulses==0?"Không thấy xung: kiểm tra nguồn phát/gate.":"Frame hợp lệ; chưa xác nhận độ chính xác của mạch.";UpdateError();}
    void UpdateError(){if(last is null||!double.TryParse(reference.Text,NumberStyles.Float,CultureInfo.InvariantCulture,out double r)||!double.IsFinite(r)||r<=0){error.Text="Nhập tần số chuẩn (Hz) ở Cài đặt để tính sai số.";return;}double d=last.FrequencyHz-r;error.Text=$"Δf = {d:N3} Hz | Sai số tuyệt đối = {Math.Abs(d/r)*100:N4}%";}
    void RefreshHistory(){history.Text=vm.History.Count==0?"Chưa có bản ghi":string.Join("\n\n",vm.History.Reverse().Take(20).Select(x=>$"{x.Timestamp:dd/MM HH:mm:ss}  •  {x.Source.ToUpperInvariant()}\n{x.FrequencyHz:N0} Hz | Q={x.Bits} | N={x.Pulses:N0}"));}
    protected override void OnDisappearing(){run?.Cancel();base.OnDisappearing();}
}
