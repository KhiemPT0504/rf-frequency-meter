# API đo tần số

Ứng dụng dùng HTTP nội bộ để đọc một frame đo từ ESP32. Firmware trong repository mặc định phát dữ liệu Demo.

## Yêu cầu và dữ liệu phản hồi

Gửi `GET /api/measurement`. ESP32 ở cấu hình Wi-Fi mặc định dùng địa chỉ `http://192.168.4.1/api/measurement`. HTTP 200 trả JSON như ví dụ.

```json
{
  "sequence": 1,
  "gate_us": 1000000,
  "pcnt": 62500,
  "remainder": 3,
  "divider": 16,
  "source": "demo"
}
```

| Trường | Ý nghĩa và giới hạn trong ứng dụng |
|---|---|
| `sequence` | Số thứ tự không âm, thay đổi khi thiết bị tạo frame mới |
| `gate_us` | Thời gian cửa đo, từ 1 tới 60.000.000 µs |
| `pcnt` | Số đếm khối PCNT, từ 0 tới 2.147.483.647 |
| `remainder` | Phần dư bộ đếm 4 bit, từ 0 tới 15 |
| `divider` | Hệ số chia cố định 16 |
| `source` | `demo` hoặc `hardware`, được giữ trong lịch sử và CSV |

Ứng dụng tính số xung bằng `pcnt × divider + remainder`. Tần số tính theo Hz bằng số xung nhân 1.000.000 rồi chia cho `gate_us`. Ví dụ trên cho 1.000.003 Hz. Khi số xung là 0, ứng dụng không tính chu kỳ.

## Thử trên máy tính

1. Chạy `python tests/test_server.py` ở thư mục gốc repository.
2. Trong ứng dụng, mở **Cài đặt** và chọn nguồn **ESP32 (Wi-Fi HTTP)**. Nhập `http://127.0.0.1:8080/api/measurement` trên cùng máy hoặc `http://10.0.2.2:8080/api/measurement` trên Android Emulator chuẩn.
3. Mở **Dashboard → Bắt đầu đo**. Kết quả phải có nhãn **DEMO** và tần số 1.000.003 Hz.
4. Để kiểm tra lỗi, dừng server và chạy lại với `python tests/test_server.py --invalid`. Ứng dụng báo lỗi khi nhận JSON sai định dạng.
