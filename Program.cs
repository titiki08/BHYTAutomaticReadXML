using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Serilog;
using BhytFileProcessorService;
using BhytFileProcessorService.Repositories;
using BhytFileProcessorService.Services; // <-- Bắt buộc phải có để nhận diện Cache Service

// 1. Cấu hình Serilog toàn cục
Log.Logger = new LoggerConfiguration()
    .MinimumLevel.Information()
    .WriteTo.Console()
    .WriteTo.File("Logs/system_log_.txt", rollingInterval: RollingInterval.Day)
    .CreateLogger();

try
{
    Log.Information("Đang khởi động Service xử lý BHYT...");

    var builder = Host.CreateApplicationBuilder(args);

    // Ghi đè hệ thống Log mặc định của .NET bằng Serilog
    builder.Services.AddSerilog();

    // 2. Đăng ký các Dependency Injection (DI)
    // Đăng ký Repository để tương tác với SQL Server
    builder.Services.AddSingleton<LogRepository>();

    // Đăng ký Cache Service (Chỉ tạo 1 instance duy nhất dùng chung)
    builder.Services.AddSingleton<IMasterDataCacheService, MasterDataCacheService>();

    // 3. Đăng ký Worker chạy ngầm (Trái tim của hệ thống)
    builder.Services.AddHostedService<Worker>();

    // 4. Build và Chạy
    var host = builder.Build();
    host.Run();
}
catch (Exception ex)
{
    Log.Fatal(ex, "Service khởi động thất bại hoặc gặp lỗi nghiêm trọng.");
}
finally
{
    Log.Information("Service đã dừng hoạt động.");
    Log.CloseAndFlush(); // Đảm bảo mọi log trong bộ nhớ được ghi xuống file trước khi tắt app
}