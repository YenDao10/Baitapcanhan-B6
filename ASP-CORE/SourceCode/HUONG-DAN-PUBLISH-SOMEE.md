# Publish ứng dụng lên Somee

## 1. Cấu hình bí mật trên Somee

Không đưa thông tin đăng nhập SQL Server hoặc mật khẩu ứng dụng Gmail vào mã nguồn hay gói publish. Trong cấu hình ứng dụng trên Somee, đặt các biến môi trường:

- `ConnectionStrings__DefaultConnection`: chuỗi kết nối thật của Somee, dùng máy chủ `PTUDW_89244020117.mssql.somee.com` và có `TrustServerCertificate=True`.
- `Email__Address`: địa chỉ Gmail gửi thư (nếu dùng chức năng email).
- `Email__AppPassword`: App Password của Gmail (nếu Somee cho phép kết nối SMTP).

Tham khảo định dạng trong `appsettings.example.json`; file này chỉ có placeholder, không phải cấu hình kết nối có thể chạy. Không tải file ví dụ lên thay cho cấu hình thật. `appsettings.json` cố ý để connection string trống; bản publish hiện tại cũng không có `appsettings.Production.json`. Đây là chủ ý để không đóng gói thông tin đăng nhập: phải cung cấp `ConnectionStrings__DefaultConnection` qua `web.config` (mẫu bên dưới) hoặc cấu hình an toàn khác mà host hỗ trợ. Nếu thiếu, ứng dụng dừng ngay lúc khởi động và báo environment đang dùng; không có fallback sang LocalDB trong Production. Không để mật khẩu trong source control hoặc ZIP.

LocalDB chỉ nằm trong `appsettings.Development.json`; file này và `appsettings.example.json` được loại khỏi publish. `app.db` cũng chỉ được giữ ở output local, không đưa vào gói deploy SQL Server. Ứng dụng không tự chạy migration hoặc seed dữ liệu khi khởi động. Hãy bảo đảm migration đã được áp dụng vào đúng database Somee mà connection string đang trỏ tới.

## 2. Khởi tạo schema cho database Somee trống

File `create_tables.sql` ở thư mục dự án được sinh từ các EF Core migrations bằng SQL Server provider và chế độ idempotent. File tạo các bảng `Movies`, `Genres`, `HoaDons`, `ChiTietHoaDons`, `ShippingDetails`, các bảng Identity (`AspNetUsers`, `AspNetRoles`, claims/logins/roles/tokens) và `__EFMigrationsHistory`. Migration `Movie` hiện là no-op; nó không tạo thêm bảng.

Để sinh lại file, chạy trong thư mục chứa `.csproj` sau khi cấu hình `ConnectionStrings__DefaultConnection` qua environment variable hoặc User Secrets:

```powershell
dotnet ef migrations script --idempotent -o .\create_tables.sql
```

Lệnh trên chỉ xuất SQL, không áp dụng migration hay kết nối tới database. Trong DBeaver, kết nối đúng database `PTUDW_89244020117`, mở `create_tables.sql` và dùng **Execute SQL Script** để chạy toàn bộ file (không xóa các batch separator `GO`). Kiểm tra `dbo.__EFMigrationsHistory` có các migration và các bảng nêu trên đã xuất hiện trước khi mở ứng dụng. Chỉ dùng script cho database mới/trống hoặc database có migration history phù hợp; idempotent không tự sửa một schema tạo dở nhưng không được ghi nhận trong history.

## 3. Kiểm tra IIS và runtime

- ASP.NET Core Module chỉ là module kết nối IIS với ứng dụng; máy chủ vẫn phải có **ASP.NET Core Runtime 10 x86** cho cấu hình hiện tại. Nếu Somee chưa cài runtime này, ứng dụng .NET 10 không thể khởi động. Hỏi Somee xác nhận runtime/hosting bundle được cài; không đổi `TargetFramework` sang phiên bản khác nếu chưa xác nhận và kiểm thử toàn bộ dependency.
- Application Pool đang bật 32-bit, vì vậy gói dưới đây dùng `win-x86` và `hostingModel="inprocess"` để kiến trúc khớp nhau. Nếu Somee yêu cầu pool 64-bit, hãy tắt `Enable 32-Bit Applications` và publish lại với `-r win-x64`; không trộn gói x86 với pool/runtime x64 hoặc ngược lại.
- Với cấu hình hiện tại `Program.cs` dừng khởi động ngay nếu thiếu `ConnectionStrings__DefaultConnection`. Sau khi app khởi động, request mặc định `/Movies` truy cập SQL Server; nếu database không truy cập được hoặc chưa có migration, lỗi thường xuất hiện ở request đó thay vì lỗi compile.
- DI và thứ tự middleware hiện có nhất quán: DbContext/Identity được đăng ký; Session đứng sau Routing và trước Authentication/Authorization; Razor Pages được map cho Identity. Upload ảnh chỉ tạo `wwwroot\images` khi có POST upload, nên quyền ghi thư mục này không ảnh hưởng startup, nhưng cần cấp quyền ghi nếu dùng chức năng upload.

## 4. Build và publish gọn

Chạy trong thư mục chứa file `.csproj`. Lệnh publish cơ bản:

```powershell
dotnet publish -c Release -o ./publish
```

Với Somee đang dùng Application Pool 32-bit, nên publish theo đúng RID x86 như các lệnh dưới đây:

```powershell
dotnet restore -r win-x86
dotnet build -c Release -r win-x86 --no-restore
if (Test-Path -LiteralPath .\publish) { Remove-Item -LiteralPath .\publish -Recurse -Force }
dotnet publish -c Release -r win-x86 --self-contained false --no-restore -p:CompressionEnabled=false -p:UseAppHost=false -o .\publish
```

Đây là bản framework-dependent: không đóng gói runtime .NET, nên phụ thuộc runtime ASP.NET Core 10 x86 trên Somee. `CompressionEnabled=false` bỏ các bản `.br`/`.gz` trùng lặp của static assets (IIS vẫn có thể nén response nếu host bật tính năng đó); `SatelliteResourceLanguages` đã giới hạn satellite assemblies ở tiếng Việt (`vi`). Không xóa DLL/runtime assets thủ công để giảm dung lượng.

Trước khi nén, kiểm tra dung lượng **thư mục đã giải nén** và ZIP. RID `win-x86` tránh đóng gói native runtime assets Linux/macOS không chạy trên IIS Windows:

```powershell
$bytes = (Get-ChildItem .\publish -Recurse -File | Measure-Object -Property Length -Sum).Sum
"Publish expanded size: {0:N2} MB" -f ($bytes / 1MB)
Get-ChildItem .\publish -Directory | Where-Object { $_.Name -match '^[a-z]{2}(-|$)' }
if (Test-Path -LiteralPath .\publish.zip) { Remove-Item -LiteralPath .\publish.zip -Force }
Compress-Archive -Path .\publish\* -DestinationPath .\publish.zip
(Get-Item .\publish.zip).Length / 1MB
```

Giữ thư mục publish đã giải nén dưới giới hạn 150 MB. Khi dung lượng host hiện đã gần đầy, sao lưu bản cũ trước; gỡ/ghi đè file deploy cũ theo quy trình của Somee trước khi upload và giải nén bản mới, để không cần thêm dung lượng cho cả hai bản cùng lúc. Chỉ nén nội dung bên trong `publish`, không nén cả thư mục cha hoặc tạo ZIP nằm bên trong thư mục publish.

## 5. Upload, IIS và chẩn đoán

- `web.config` trong project được publish cùng ứng dụng. Mẫu dưới đây không chứa mật khẩu thật; thay các placeholder trước khi upload. Trong XML, nếu connection string có ký tự `&`, viết thành `&amp;`.

```xml
<?xml version="1.0" encoding="utf-8"?>
<configuration>
  <location path="." inheritInChildApplications="false">
    <system.webServer>
      <handlers>
        <add name="aspNetCore" path="*" verb="*" modules="AspNetCoreModuleV2" resourceType="Unspecified" />
      </handlers>
      <aspNetCore processPath="dotnet"
                  arguments=".\89244020117_DaoNgocHoangYen.dll"
                  stdoutLogEnabled="false"
                  stdoutLogFile=".\logs\stdout"
                  hostingModel="inprocess">
        <environmentVariables>
          <environmentVariable name="ASPNETCORE_ENVIRONMENT" value="Production" />
          <environmentVariable name="ConnectionStrings__DefaultConnection"
                               value="Server=PTUDW_89244020117.mssql.somee.com;Database=&lt;TEN_DATABASE_SOMEE&gt;;User Id=&lt;TEN_DANG_NHAP&gt;;Password=&lt;MAT_KHAU&gt;;Encrypt=True;TrustServerCertificate=True;MultipleActiveResultSets=True" />
        </environmentVariables>
      </aspNetCore>
    </system.webServer>
  </location>
</configuration>
```

- Upload toàn bộ **nội dung** thư mục `publish` vào thư mục ứng dụng trên Somee; bảo đảm `web.config`, `89244020117_DaoNgocHoangYen.dll` và `appsettings.json` nằm cùng cấp.
- Xác nhận tên database, user và password đúng với thông tin Somee cấp; giữ `TrustServerCertificate=True`. Không đưa nguyên văn web.config đã điền mật khẩu vào source control hoặc chia sẻ công khai.
- Recycle Application Pool trên Somee sau upload/cập nhật biến môi trường. Mở trang chủ và `/Movies`; kiểm tra trang lỗi hoặc log nếu ứng dụng khởi động nhưng chưa kết nối database. Xác nhận migration đã áp dụng đúng database.
- Mặc định `stdoutLogEnabled="false"`. Nếu cần chẩn đoán lỗi khởi động, tạo thư mục `logs` cạnh `web.config`, cấp quyền ghi cho Application Pool, rồi tạm đổi thành `stdoutLogEnabled="true"`. Recycle Pool, gửi request để tái hiện lỗi và kiểm tra `logs\stdout*.log` cùng log IIS/Somee quanh thời điểm phát sinh Request ID.
- Tắt lại stdout logging sau khi lấy log để tránh tăng dung lượng và lộ thông tin vận hành.
- Nếu không có stdout log, kiểm tra quyền ghi thư mục `logs`, Event Viewer/ASP.NET Core Module stdout của Somee và xác nhận runtime x86 10 đã cài. Trang Error mặc định chỉ hiện Request ID, không xác định nguyên nhân cụ thể. Nếu lỗi ở `/Genres` hoặc `/Movies`, kiểm tra log kết nối SQL, quyền truy cập, đúng tên database và migration trên chính database Somee.
