# ASP-CORE - Bài tập cá nhân ASP.NET Core MVC

Website quản lý phim và thể loại, có giỏ hàng và quy trình checkout/lưu hóa đơn. Đây là bài tập cá nhân ASP.NET Core MVC; báo cáo được lưu riêng trong `Report/`.

## Công nghệ

- .NET 10 / ASP.NET Core MVC và Razor Pages
- Entity Framework Core 10 với SQL Server
- ASP.NET Core Identity cho tài khoản
- Session cho giỏ hàng

## Chức năng chính

- Xem, tìm kiếm, xem chi tiết và CRUD phim.
- CRUD thể loại phim.
- Tải ảnh phim lên website.
- Thêm/xóa phim trong giỏ hàng và checkout; lưu hóa đơn, chi tiết hóa đơn và thông tin giao hàng.
- Đăng ký/đăng nhập qua ASP.NET Core Identity.
- Gửi email xác nhận qua Gmail SMTP nếu cấu hình email được cung cấp.

## Cấu trúc

```text
ASP-CORE/
├── README.md
├── .gitignore
├── SourceCode/                    # Mã nguồn, migrations và tài nguyên website
│   ├── Areas/
│   ├── Controllers/
│   ├── Data/
│   ├── Migrations/
│   ├── Models/
│   ├── Views/
│   ├── wwwroot/
│   ├── appsettings.example.json
│   └── create_tables.sql
├── Report/
│   └── BaiTap_CaNhan_ASP_CORE_LMS.docx
└── images/                        # Ảnh chụp minh chứng
```

Thư mục build/publish, cơ sở dữ liệu local và `appsettings.json` không được đưa lên GitHub. Các ảnh trong `SourceCode/wwwroot/images/` là tài nguyên hiển thị của website, không phải ảnh chụp minh chứng.

## Cấu hình database

Không commit connection string có thông tin đăng nhập. Cấu hình `ConnectionStrings__DefaultConnection` bằng environment variable hoặc User Secrets. Mẫu Somee dưới đây chỉ có placeholder; thay bằng thông tin do Somee cấp và giữ `TrustServerCertificate=True`:

```powershell
$env:ConnectionStrings__DefaultConnection = 'Server=PTUDW_89244020117.mssql.somee.com;Database=<TEN_DATABASE>;User Id=<TEN_DANG_NHAP>;Password=<MAT_KHAU>;Encrypt=True;TrustServerCertificate=True;MultipleActiveResultSets=True'
```

Khi chạy local, có thể lưu connection string bằng User Secrets thay vì ghi mật khẩu vào file cấu hình:

```powershell
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "<connection-string>" --project .\SourceCode\89244020117_DaoNgocHoangYen.csproj
```

`appsettings.example.json` chỉ để tham khảo định dạng, không phải cấu hình chạy được. Ứng dụng báo lỗi khởi động nếu chưa có connection string; không fallback sang database khác trong Production.

## Khôi phục package, tạo schema và chạy

Yêu cầu cài .NET 10 SDK. Mở PowerShell tại thư mục `ASP-CORE`:

```powershell
dotnet restore .\SourceCode\89244020117_DaoNgocHoangYen.csproj
```

Với database trống, chọn một trong hai cách sau sau khi đã cấu hình connection string:

1. Áp dụng migrations:

   ```powershell
   $env:ASPNETCORE_ENVIRONMENT = 'Development'
   dotnet ef database update --project .\SourceCode\89244020117_DaoNgocHoangYen.csproj --startup-project .\SourceCode\89244020117_DaoNgocHoangYen.csproj
   ```

2. Hoặc mở `SourceCode/create_tables.sql` trong DBeaver, chọn đúng database SQL Server và dùng **Execute SQL Script**. Script có các batch `GO`; không xóa chúng.

Sau đó chạy ứng dụng:

```powershell
dotnet run --project .\SourceCode\89244020117_DaoNgocHoangYen.csproj
```

Email SMTP là tùy chọn. Nếu dùng, cấu hình `Email__Address` và `Email__AppPassword` qua secrets/environment; không lưu App Password vào repository. Hướng dẫn publish Somee chi tiết nằm trong `SourceCode/HUONG-DAN-PUBLISH-SOMEE.md`.
