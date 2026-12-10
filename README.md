# RF Frequency Meter – Đồ án Kỹ thuật lập trình nâng cao

Ứng dụng C# .NET MAUI cho Windows và Android, kèm firmware thử nghiệm ESP32 và dữ liệu Gerber của đồ án bộ đếm tần số RF. Ứng dụng hỗ trợ chạy Demo trên máy và đọc frame HTTP từ ESP32. Phần cứng cần được xác minh và hiệu chuẩn trước khi dùng số liệu như kết quả đo thực.

## 1. Mở project
- Clone repository hoặc tải **Code → Download ZIP**, rồi mở thư mục dự án đã giải nén.
- Trên Windows, dùng Visual Studio 2026 có SDK .NET 10 và workload **.NET Multi-platform App UI development**. Cài bằng **Visual Studio Installer → Modify**. Cài Android SDK/OpenJDK và tùy chọn emulator để chạy Android. Chọn Windows SDK trong workload để chạy Windows.
- Mở `RF_Frequency_Meter.sln` từ thư mục đã giải nén. Nếu cần, nhấp phải **FrequencyMonitor → Set as Startup Project**. Chờ NuGet restore. Chọn **Windows Machine** để chạy trực tiếp trên Windows, hoặc chọn thiết bị Android/emulator. Nhấn **F5**. Trong Dashboard, bấm **Bắt đầu đo** để thử Demo mà không cần ESP32. Nếu muốn cài trên Android thật bật Developer options / USB debugging, cắm cáp dữ liệu, chấp nhận RSA, chọn thiết bị và F5.
- Tab Cài đặt: chọn Demo hoặc ESP32 Wi-Fi HTTP. Tab Dashboard > Bắt đầu đo. Dừng đo rồi đổi nguồn. Tab Lịch sử > Xuất CSV / lưu / chia sẻ, gửi email CSV (cần ứng dụng email hỗ trợ). Lịch sử tối đa 2000 mẫu, mỗi bản ghi có source. Mỗi phiên thống kê tối đa 2000 mẫu. Trend 60 mẫu, không phải dạng sóng RF. Nhập tần số chuẩn bằng dấu chấm thập phân, Hz.
- .NET MAUI không phải WPF: nếu rubric bắt buộc WPF/UWP/Unity, xin xác nhận giảng viên. Không có iOS target trong bản này.

## 2. PCB / mua linh kiện
`hardware/Gerber_original.zip`: tải trực tiếp lên https://gerber-viewer.easyeda.com/ . PCB 80 x 65 mm, 2 lớp đồng. Không chứa schematic editable. Cần project EasyEDA Pro gốc và BOM có MPN/LCSC ID/value. Trong EasyEDA Pro, mở schematic > Export > Bill of Material (BOM); xuất project Pro để import lại.
`hardware/BOM_review.csv`: 41 vị trí, một dòng cho mỗi ref. Tên thương mại ở mức ứng viên, KHÔNG phải BOM chốt đặt hàng. Tụ C4-C17 (14), điện trở R1-R12 (12), D5 (1), LED1-2 (2), H1/J1/J2/USB1 (4), SW1-2 (2), U1-6 (6). Tổng 41. `Pin_netlist.csv` là danh sách pad gốc gồm pad trùng (không tính là linh kiện mới). `PCB_placement.png` là bản đồ vị trí, không phải ảnh PCB thật hay đường đồng.

### Các lưu ý trước khi hàn và cấp nguồn
- U1 chưa xác định mã: pin 1/6=3V3_RF, 2=GND, 3=input, 4=output, 5=GATE_EN. Không tự thay bằng cổng có VCC ở pin 5. D5 chưa xác nhận mã. C4/R1-R5 quyết định ghép/kẹp/bias đầu vào; R7/R8 có thể 5.1 kΩ CC pull-down; R10/R11 có thể pull-up 10 kΩ, nhưng không xác nhận được từ Gerber.
- U2/U3 pinout phù hợp dual D flip-flop 74LVC74A SOIC-14; mỗi D nối /Q, 4 tầng chia 16; U4 pinout phù hợp AMS1117-3.3 SOT-223; U6 pinout phù hợp ESP32-WROOM-32. Các mã này chỉ là ứng viên. So footprint thật, điện áp, tần số tối đa, antenna clearance, datasheet tụ LDO, và DRC/ERC trước khi mua hoặc cấp nguồn.
- USB1 có cấu trúc nguồn, không có đường USB data nối ESP32. H1 UART 3.3 V: 1=3V3_MCU, 2=GND, 3=UART_TX, 4=UART_RX. Không đưa 5 V vào GPIO/H1-1. Dùng nguồn USB-C 5 V phù hợp, USB-UART logic 3.3 V nối chéo TX/RX và GND, tránh cấp nguồn kép.
- Không đưa tín hiệu RF công suất cao, điện lưới, hoặc tín hiệu ngoài giới hạn U1/D5 vào J1. Đo nguồn 3.3 V, kiểm tra ngắn mạch, giới hạn dòng và xác định giới hạn đầu vào từ schematic/datasheet trước khi dùng máy phát.

## 3. Firmware (giao thức đề xuất mới)
`firmware/RfCounter/RfCounter.ino`: Arduino IDE 2.x, Boards Manager > esp32 by Espressif Systems 3.x, board ESP32 Dev Module nếu xác nhận U6 đúng họ ESP32 cổ điển. Mặc định HARDWARE_VERIFIED=false: chỉ tạo demo từ ESP32, không lái gate hoặc counter. Có thể thử ngay trên ESP32 DevKit riêng. Mã chưa được biên dịch/nạp trong môi trường này. Kết nối UART, giữ BOOT khi reset EN để vào bootloader nếu cần, upload; Serial Monitor 115200. Kết nối Wi-Fi `RF-Meter-Lab`, mật khẩu mặc định trong sketch, đổi trước khi dùng. Điện thoại có thể báo mạng không Internet, giữ kết nối. Mở `http://192.168.4.1/api/measurement` trên trình duyệt để kiểm tra JSON. Trong app chọn ESP32 HTTP và URL đó. HTTP nội bộ, không dùng Internet công cộng, không có BLE. Firmware gốc chưa được cung cấp; không đảm bảo tương thích giao thức cũ. Để bật đo thật, cần xác minh U1 gate, U2/U3, U6 GPIO và timing, sau đó mới sửa HARDWARE_VERIFIED=true.

| Net | Pad U6 | GPIO dự kiến |
|---|---:|---:|
| Q0 | 6 | 34 |
| Q1 | 7 | 35 |
| Q2 | 8 | 32 |
| Q3 | 9 | 33 |
| PCNT_IN | 10 | 25 |
| GATE_EN | 11 | 26 |
| CNT_CLR_N | 12 | 27 |
| LED_STAT | 26 | 2 |

Công thức đề xuất nếu mạch đếm nhị phân tăng đúng và PCNT đếm cạnh lên /Q3: N=16*PCNT+remainder, remainder=Q0+2Q1+4Q2+8Q3; f=N/(gate_us/1e6); T=1/f. Ví dụ PCNT=62500, remainder=0, gate_us=1000000 => 1 MHz. Firmware thử nghiệm dùng gate ~100 ms; sai số gate phần mềm, cạnh gate, ripple delay, clock và giới hạn PCNT cần hiệu chuẩn. Không xác nhận dải tần tối đa, biên độ hay duty cycle từ Gerber. Không hiển thị waveform RF trực tiếp vì PCB chưa có cơ sở chứng minh lấy mẫu analog.

## 4. Kiểm thử và minh chứng

Bản đã sửa được build từ solution ở cấu hình **Android Debug x64** bằng .NET SDK 10.0.405, Android SDK 36 và OpenJDK 21. Kết quả **0 lỗi, 0 cảnh báo**. APK ký debug qua kiểm tra chữ ký Android. Các phép thử C# chạy với server kiểm thử đã xác nhận nguồn Demo, đọc frame HTTP hợp lệ, tính tần số 1.000.003 Hz, hủy đọc và báo lỗi JSON không hợp lệ. Hai bài test Python cũng đạt. Ảnh trên máy Windows của người dùng xác nhận ứng dụng mở được tới màn hình Cài đặt. APK chưa được cài trên thiết bị trong lần kiểm tra này. Kết nối PCB ESP32 thật chưa được xác minh.

- Demo cục bộ: số gần 1 MHz, nhãn DEMO, trend thay đổi, Q 4 bit, Start/Stop, nhập chuẩn 1000000 Hz, CSV, mở lại app xem lịch sử.
- Test frame bằng `tests/test_server.py` chạy `python tests/test_server.py` trên PC; Trong Cài đặt chọn ESP32 HTTP. Trên Windows nhập `http://127.0.0.1:8080/api/measurement`. Android Emulator chuẩn dùng `http://10.0.2.2:8080/api/measurement`. Android thật dùng IP LAN của PC, cùng mạng và cho phép cổng 8080 trên mạng riêng nếu cần. Có chế độ `--invalid` trả JSON không hợp lệ; app phải báo lỗi và dừng. Test số học `python tests/test_math.py`.
- Mạch thật: sau xác nhận thiết kế, nối máy phát mức an toàn, so tần số 1 kHz, 10 kHz, 100 kHz hoặc mức được xác nhận hỗ trợ, ghi tần số máy phát và giá trị app. Chụp màn hình Gerber, schematic gốc, PCB thật, setup máy phát, Serial JSON, Dashboard thật, CSV, GitHub commit. Không dùng dữ liệu demo thay cho đo thật.

## 5. Cấu trúc repository

| Mục | Nội dung |
|---|---|
| [RF_Frequency_Meter.sln](RF_Frequency_Meter.sln) | Solution mở bằng Visual Studio 2026 |
| [app/FrequencyMonitor](app/FrequencyMonitor) | Ứng dụng .NET MAUI, giao diện, tính tần số, lưu lịch sử và xuất CSV |
| [firmware/RfCounter](firmware/RfCounter) | Sketch ESP32, chế độ demo và endpoint HTTP |
| [hardware](hardware) | Gerber gốc, vị trí linh kiện, bảng netlist và BOM rà soát |
| [tests](tests) | Kiểm tra số học và server HTTP giả lập |
| [docs/HTTP_API.md](docs/HTTP_API.md) | Cấu trúc frame và cách kiểm tra kết nối |

## 6. Cấu trúc code
`Models/Measurement.cs`: validation và công thức; `Services/DataSource.cs`: interface, abstract, demo/HTTP, đa hình; `ViewModels/MonitorViewModel.cs`: trạng thái INotifyPropertyChanged, lưu và xuất lịch sử; `Views/MainPage.cs`: giao diện C# MAUI, controls, ngoại lệ, kết nối; `Views/TrendDrawable.cs`: biểu đồ. View binding trạng thái, còn layout và event được xây bằng C# code-behind, chưa phải MVVM thuần. Code nguồn mới được tạo với AI hỗ trợ, cần review trước khi nộp.

## Tài liệu
- https://prodocs.easyeda.com/en/pcb/export-pcb-fabrication-file-gerber/
- https://prodocs.easyeda.com/en/schematic/export-order-parts/index.html
- https://learn.microsoft.com/en-us/dotnet/maui/get-started/installation
- https://docs.espressif.com/projects/esp-idf/en/latest/esp32/api-reference/peripherals/pcnt.html
- https://docs.github.com/en/desktop/adding-and-cloning-repositories/adding-a-repository-from-your-local-computer-to-github-desktop
