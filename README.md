# MiniBrowser (C# WPF + Microsoft Edge WebView2)

Trình duyệt gọn nhẹ: đa tab, thanh điều hướng thông minh, Sáng/Tối, quản lý tải xuống.

## Cấu trúc
```
MiniBrowser/
├─ MiniBrowser.csproj     # net8.0-windows, WebView2, self-contained + ReadyToRun
├─ App.xaml(.cs)          # style dùng chung (nút, tab, thanh tiến trình)
├─ MainWindow.xaml(.cs)   # giao diện + logic chính
├─ Models.cs              # BrowserTab, DownloadItem
├─ Themes/Light.xaml      # bảng màu sáng
├─ Themes/Dark.xaml       # bảng màu tối
├─ installer.nsi          # script NSIS
└─ build.ps1              # build 1 lệnh
```

## Yêu cầu
- Windows 10/11 x64, **.NET 8 SDK**, **NSIS** (`makensis` trong PATH)
- WebView2 Runtime (có sẵn trên Windows 11 và hầu hết Windows 10)

## Build ra file cài đặt .exe
```powershell
cd MiniBrowser
.\build.ps1
```
Kết quả: `dist\MiniBrowser-Setup-1.0.0.exe`

Hoặc chạy từng bước:
```powershell
dotnet publish MiniBrowser.csproj -c Release -r win-x64 --self-contained true -o publish
mkdir dist
makensis installer.nsi
```

## Chạy thử khi phát triển
```powershell
dotnet run
```

## Phím tắt
Ctrl+T mở tab, Ctrl+W đóng tab, Ctrl+L chọn thanh địa chỉ, F5 tải lại.
