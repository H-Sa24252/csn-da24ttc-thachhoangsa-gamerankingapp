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
| Khách | Xem thống kê tổng quan, tìm theo tên và lọc Top-N trên hai bảng xếp hạng, xem thông tin trò chơi và trang thực nghiệm. Có thể đăng ký tài khoản Player hoặc đăng nhập. |
| Player | Xem và sửa tên trên hồ sơ cá nhân, xem thành tích và lịch sử với nhãn Đã sửa hoặc Đã hủy, dùng các trang công khai như Khách, mô phỏng bằng hồ sơ chính chủ và chọn một đối thủ hợp lệ, đăng xuất. |
| Admin | Xem thống kê chi tiết trên Dashboard, quản lý tài khoản và hồ sơ, xem lịch sử trận toàn hệ thống, đảo kết quả thắng/thua, hủy mềm trận và tra cứu nhật ký. Xem các trang công khai và đăng xuất. |

Hai bảng dùng Merge Sort và đánh hạng liên tiếp từ 1 (Ordinal Ranking). Bảng tổng điểm xét tổng điểm giảm dần rồi thời điểm đạt điểm tăng dần. Bảng cấp độ xét cấp độ và EXP giảm dần rồi thời điểm đạt EXP tăng dần. Khi các tiêu chí trên bằng nhau, cả hai bảng xét tên hiển thị tăng dần theo tiếng Việt, bỏ qua hoa/thường và giữ dấu, rồi đến mã hồ sơ tăng dần. Mô phỏng chọn ngẫu nhiên người thắng và lưu kết quả, điểm, EXP cho cả hai người chơi. Hệ thống xác định người chơi chính chủ từ phiên đăng nhập. Hồ sơ mẫu vẫn là đối thủ hợp lệ. Khóa quản trị vô hiệu phiên Player và loại hồ sơ khỏi danh sách đối thủ; hồ sơ vẫn xuất hiện trên hai bảng xếp hạng. Khi Admin sửa hoặc hủy trận, hệ thống tính lại thành tích của hai người tham gia. Trận hủy vẫn hiện trong lịch sử Player và thưởng 0 điểm, 0 EXP. Tìm kiếm theo một phần tên hiển thị và lọc Top 3, Top 5 hoặc Top 10 có thể dùng cùng nhau. Kết quả giữ hạng toàn hệ thống và Live Update giữ bộ lọc đã áp dụng.

## Chạy website V02

Cài SDK .NET 10.0.403 theo `global.json` và dùng SQL Server instance `.\SQLDEV` với Windows Authentication. V02 cần có migration thứ sáu `20261130101826_AddMatchResultAdministration`, đã áp dụng tại Chat 13 CP3. Website xác minh đích qua Shared Memory khi khởi động. Migration và provisioning dùng quy trình riêng. Khi bảng người chơi trống, website có thể tạo hồ sơ mẫu.

Chạy từ gốc repository trong PowerShell mới, với cấu hình kết nối mặc định trỏ tới `GameRankingV02`.

```powershell
dotnet build GameRanking.slnx -c Release
dotnet run --project scr/GameRanking.Web -c Release --no-build --no-launch-profile -- web --environment Production --urls http://127.0.0.1:5052
```

Mở [website V02](http://127.0.0.1:5052). Trang chủ hiển thị số hồ sơ, trận hiệu lực, tổng điểm, tổng EXP và người dẫn đầu hai bảng. Admin Dashboard bổ sung số liệu tài khoản, hồ sơ, trận hủy và thao tác sửa/hủy. Mục **Thông tin trò chơi** giải thích luật, cách tính cấp độ và xếp hạng. Admin mở menu **Trận đấu**, chọn trận, nhập lý do và chọn đảo kết quả hoặc hủy mềm. Player xem kết quả và trạng thái trong lịch sử cá nhân.

## Chạy trên Chat 13 QA

Sau khi có bản Release, dùng cửa sổ PowerShell riêng cho QA đã áp dụng migration thứ sáu. Nếu website QA từ CP2 vẫn chạy ở cổng 5054, có thể mở trực tiếp website đó.

```powershell
$env:GameRanking__QaMode = 'true'
$env:ConnectionStrings__GameRanking = 'Server=.\SQLDEV;Database=GameRankingChat13QA;Integrated Security=True;Encrypt=True;TrustServerCertificate=True'
dotnet run --project scr/GameRanking.Web -c Release --no-build --no-launch-profile -- web --environment Development --urls http://127.0.0.1:5054
```

Mở [website QA](http://127.0.0.1:5054). Thoát phiên PowerShell để kết thúc cấu hình QA.

V0.2 chưa có thao tác phục hồi trận đã hủy. Mốc ước lệ có thể ảnh hưởng thứ tự nhóm 0 điểm hoặc 0 EXP. Live Update và podium đã được kiểm tra bằng Chrome ở Chat 14A. Kiểm thử nghiệp vụ với phiên Admin và Player, đối chiếu Dashboard với trận hủy, zoom 200% và thiết bị vật lý vẫn thuộc phạm vi nghiệm thu tiếp theo.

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

## Đọc mã nguồn GameRanking v0.2

| Tìm hiểu | Tệp trong `scr/GameRanking.Web` | Định danh C# |
|---|---|---|
| Hai bảng, tìm tên và Ordinal Ranking | `Services/XepHangNguoiChoi.cs` | `PlayerRanking` |
| Sáu thuật toán | `Services/SapXepNguoiChoi.cs` | `PlayerSorting` |
| Mô phỏng và RequestId | `Services/MoPhongTranDau.cs` | `MatchSimulation` |
| Sửa/hủy, nhật ký và tính lại | `Services/QuanTriKetQuaTranDau.cs` | `MatchAdministration` |
| Công thức điểm và EXP | `Models/ThuongTranDau.cs` | `MatchAwards` |
| Khởi động, tuyến MVC, kiểm tra đích SQL | `Program.cs`, `Data/SqlTarget.cs` | Bootstrap ứng dụng và xác minh SQL |
| Mô hình và cấu hình dữ liệu | `Models/`, `Data/GameRankingDbContext.cs`, `Migrations/` | Kiểu dữ liệu, ánh xạ EF Core và lịch sử lược đồ |
| Đăng nhập và phân quyền | `Controllers/AccountController.cs`, `Security/IdentityAccess.cs`, `Program.cs` | Identity, vai trò và policy |
| Điều phối hai bảng | `Controllers/RankingsController.cs`, `Views/Rankings/` | Route, bộ lọc và kết quả xếp hạng |
| Benchmark | `Services/SortingBenchmark.cs`, `Controllers/SortingBenchmarkController.cs` | Dữ liệu trong bộ nhớ, trung vị theo ms |
| Live Update | `wwwroot/js/ranking-refresh.js`, `Views/Rankings/_Rows.cshtml` | Làm mới bảng và podium từ cùng kết quả |
| Bố cục và theme | `Views/Shared/_Layout.cshtml`, `Areas/Admin/Views/Shared/_AdminLayout.cshtml`, `wwwroot/js/theme.js` | Điều hướng Public/Player, sidebar Admin, lưu tùy chọn trình duyệt |
| Giao diện và tài nguyên | `wwwroot/css/site.css`, `wwwroot/css/final-polish.css`, `wwwroot/images/` | Design System và GR01–GR17 |

Để lần theo bảng xếp hạng, bắt đầu ở `RankingsController`, xem cách `PlayerRanking` dùng `PlayerSorting` và gán hạng trước bộ lọc, rồi mở `Views/Rankings/Index.cshtml` và `wwwroot/js/ranking-refresh.js`. Nút **Chế độ tối** trong thanh điều hướng dùng tùy chọn trình duyệt chung cho giao diện Player và Admin. Bảng rộng có vùng cuộn ngang dùng được bằng bàn phím.

## Giao diện Esports Arena

Bản Release chuẩn dùng cổng [5052](http://127.0.0.1:5052). Admin dùng sidebar trên desktop và menu thu gọn trên màn nhỏ. Bản thử nghiệm trực quan dùng cổng 5057 khi được khởi động. Ảnh và biểu tượng đã duyệt nằm trong `scr/GameRanking.Web/wwwroot/images`. Hai khu vực dùng chung theme, với nhận diện Modern Esports ở Public và Player và bố cục Professional Gaming ở Admin. Podium dùng hạng trả về từ máy chủ và cập nhật cùng các dòng của bảng. Tìm theo tên ẩn podium để tránh nhầm kết quả lọc với Top 3 toàn hệ thống.
