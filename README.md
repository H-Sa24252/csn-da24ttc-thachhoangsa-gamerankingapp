# ỨNG DỤNG QUẢN LÝ VÀ XẾP HẠNG NGƯỜI CHƠI GAME
> **Đồ án cơ sở ngành Công nghệ Thông tin – Đại học Trà Vinh**

## 📋 THÔNG TIN TÁC GIẢ & GIẢNG VIÊN HƯỚNG DẪN
* **Họ và tên sinh viên:** Thạch Hoàng Sa
* **Mã lớp:** DA24TTC
* **Giảng viên hướng dẫn:** ThS. Lê Phong Dũ

---

## 📂 CẤU TRÚC THƯ MỤC REPOSITORY
* `/setup`: Tập tin cài đặt CSDL và dữ liệu thực nghiệm.
* `/scr`: Mã nguồn chính của ứng dụng Web C#.
* `/progress-report`: Báo cáo tiến độ hàng tuần.
* `/thesis`: Báo cáo (.doc, .pdf), slide (.pptx) và tài liệu tham khảo.

---

## GameRanking v0.2

Đồ án mô phỏng một trò chơi để quản lý người chơi, kết quả thi đấu và bảng xếp hạng. Website dùng C#, ASP.NET Core MVC, .NET 10, EF Core và SQL Server. Trang thực nghiệm so sánh Bubble, Selection, Insertion, Merge, Quick và Heap Sort trên cùng dữ liệu giả lập.

| Vai trò | Chức năng |
| --- | --- |
| Khách | Xem trang chủ, hai bảng xếp hạng và trang thực nghiệm. Có thể đăng ký tài khoản Player hoặc đăng nhập. |
| Player | Xem và sửa tên trên hồ sơ cá nhân, xem thành tích và lịch sử, mô phỏng bằng hồ sơ chính chủ và chọn một đối thủ hợp lệ, đăng xuất. |
| Admin | Vào Dashboard, xem danh sách và chi tiết tài khoản, khóa hoặc mở khóa Player, xem hồ sơ và thành tích. Xem các trang công khai và đăng xuất. Admin không có hồ sơ người chơi và bị chặn ở các chức năng riêng của Player. |

Hai bảng xếp hạng dùng Merge Sort và Dense Ranking, cập nhật định kỳ khi trang đang mở. Mô phỏng chọn ngẫu nhiên người thắng và lưu kết quả, điểm, EXP cho cả hai người chơi. Hệ thống xác định người chơi chính chủ từ phiên đăng nhập. Hồ sơ mẫu vẫn là đối thủ hợp lệ. Khóa quản trị vô hiệu phiên Player và loại hồ sơ khỏi danh sách đối thủ; hồ sơ vẫn xuất hiện trên hai bảng xếp hạng. Quản lý lịch sử toàn hệ thống, sửa hoặc hủy trận, tìm kiếm và Top-N thuộc lộ trình sau.

## Chạy website trên V02 đã chuẩn bị

Cài SDK .NET 10.0.403 theo `global.json` và SQL Server instance `.\SQLDEV`. Có thể mở `GameRanking.slnx` trong Visual Studio 2026 và chọn project `scr/GameRanking.Web`. Chạy từ gốc repository trong PowerShell mới:

```powershell
dotnet restore GameRanking.slnx
dotnet build GameRanking.slnx -c Release --no-restore
dotnet run --project scr/GameRanking.Web -c Release --no-build --no-launch-profile -- web --environment Development --urls http://127.0.0.1:5052
```

Mở [website](http://127.0.0.1:5052). V02 hiện đã áp dụng migration thứ năm AddAdministrativeAccountLock. Cấu hình mặc định trong appsettings dùng GameRankingV02 và Windows Authentication. Website kiểm tra lại đích SQL qua Shared Memory, không tự chạy migration hay provisioning. Khi bảng người chơi trống, website có thể tạo 10 hồ sơ mẫu. Với GameRankingChat12QA, dùng cổng riêng như 5053 nếu V02 đang chạy ở 5052. Lệnh trên dành cho máy phát triển cục bộ.

Để dùng QA đã chuẩn bị, đặt hai biến trong PowerShell riêng rồi dùng cùng lệnh chạy. Thoát phiên PowerShell để kết thúc các override này.

```powershell
$env:GameRanking__QaMode = 'true'
$env:ConnectionStrings__GameRanking = 'Server=.\SQLDEV;Database=GameRankingChat12QA;Integrated Security=True;Encrypt=True;TrustServerCertificate=True'
```

QA mode chỉ cho phép GameRankingChat12QA. Normal mode chỉ cho phép GameRankingV02. Cả hai yêu cầu instance cục bộ và Windows Authentication.

## Khởi tạo một lần và chuyển đổi dữ liệu cũ

Chỉ chạy trên database đã chuẩn bị và được duyệt. Trước khi chuyển đổi dữ liệu có sẵn, xác minh đích, sao lưu và áp dụng migration AddIdentityRoles theo quy trình triển khai đã duyệt. Hướng dẫn này giả định schema Identity Role đã có. Quy trình cài mới tự động từ server trống chưa được bàn giao.

```powershell
dotnet run --project scr/GameRanking.Web -c Release --no-build --no-launch-profile -- cli init-roles --database GameRankingV02
dotnet run --project scr/GameRanking.Web -c Release --no-build --no-launch-profile -- cli init-admin --database GameRankingV02
```

init-roles tạo hai Role còn thiếu. init-admin yêu cầu nhập thông tin trực tiếp trong console tương tác, với mật khẩu ẩn. Hai lệnh là bước khởi tạo, không cần chạy lại khi mở website.

Lệnh dưới chỉ dành cho chuyển đổi đúng tập 11 cặp tài khoản–hồ sơ lịch sử đã đối chiếu. Khi chuyển đổi, chạy sau init-roles và trước init-admin. Dùng tệp baseline đã được duyệt cho đúng tập dữ liệu.

```powershell
dotnet run --project scr/GameRanking.Web -c Release --no-build --no-launch-profile -- cli backfill-players --database GameRankingV02 --baseline '<duong-dan-baseline-da-duyet>'
```

[Thiết kế dữ liệu](thesis/html/thiet-ke-du-lieu-ban-dau.md) · [Kiểm thử Chat 05](thesis/html/kiem-thu-gameranking-v0.1.md) · [Kiểm thử Chat 06](thesis/html/kiem-thu-chat-06.md)

## Thử nghiệm thuật toán

Ưu tiên chạy bản Release theo lệnh trên. Chọn **Thử nghiệm thuật toán** trên thanh điều hướng hoặc mở [trang thử nghiệm trên V02](http://127.0.0.1:5052/SortingBenchmark/Index). Trang dùng dữ liệu giả lập trong bộ nhớ và có thể mở khi chưa đăng nhập.

Chọn tiêu chí, số người chơi từ các mức 100 đến 10.000, một thuật toán hoặc **So sánh cả sáu**, rồi bấm **Chạy thử nghiệm**. Có thể chọn đặc điểm dữ liệu và nhập cùng seed để tái tạo đầu vào với cùng cấu hình. Mỗi kết quả hiển thị trung vị của năm lần sắp xếp theo mili giây và trạng thái đối chiếu với kết quả tham chiếu.

```powershell
dotnet run --project tests/GameRanking.SortingChecks -c Release
```

[Sáu thuật toán](thesis/html/thuat-toan-sap-xep.md) · [Kết quả thực nghiệm](thesis/html/ket-qua-thuc-nghiem.md) · [Kiểm thử Chat 07](thesis/html/kiem-thu-chat-07.md)

Chủ dự án nghiệm thu Chat 07 ngày 28/11/2026 với 12/12 ca đạt. Bộ số liệu nghiệm thu trên cổng 5050 được lưu riêng với bộ đo ban đầu trên cổng 5087.

## Trình diễn MVP v0.1

[Hướng dẫn và kịch bản demo](thesis/html/huong-dan-demo-v0.1.md) · [Kiểm thử tổng thể Chat 08](thesis/html/kiem-thu-tong-the-v0.1.md) · [Trạng thái MVP và phương án dữ liệu](thesis/html/trang-thai-mvp-v0.1.md)

## Nghiệm thu MVP v0.1

Ngày 28/11/2026, chủ dự án nghiệm thu **10/10 giai đoạn, 139/139 tiêu chí thủ công**, tổng duyệt **9 phút**. Biên bản kỹ thuật ghi **20/20 ca C08 đạt** sau khi khôi phục SDK 10.0.403. Hai bộ kết quả được ghi riêng.

Dùng `GameRankingDemo` trên `.\SQLDEV` cho trình diễn. Kiểm tra chỉ đọc sau tổng duyệt xác nhận 21 người chơi, 16 trận. Giữ bản Release dự phòng tại `scr/GameRanking.Web/bin/Chat08Verified/`.
