using System.Text.Encodings.Web;
using System.Text.Unicode;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.WebEncoders;
using VocabApp.Data;
using VocabApp.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllersWithViews();

// Giữ nguyên chữ tiếng Việt trong HTML (không mã hoá thành &#x...;)
builder.Services.Configure<WebEncoderOptions>(o => o.TextEncoderSettings = new TextEncoderSettings(UnicodeRanges.All));

// CSDL SQL Server – chuỗi kết nối trong appsettings.json (DefaultConnection)
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

builder.Services.AddScoped<PdfVocabReader>();
builder.Services.AddHttpClient<PassageService>(c => c.Timeout = TimeSpan.FromSeconds(60));

var app = builder.Build();

// Tự tạo bảng + dữ liệu mẫu lần chạy đầu tiên
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    DbSeeder.Init(db);
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Levels/Error");
}

app.UseStaticFiles();
app.UseRouting();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Levels}/{action=Index}/{id?}");

app.Run();
