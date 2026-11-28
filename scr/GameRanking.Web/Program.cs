using GameRanking.Web.Data;
using GameRanking.Web.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);
var connection = builder.Configuration.GetConnectionString("GameRanking")
    ?? throw new InvalidOperationException("Thiếu cấu hình kết nối GameRanking.");
var sqlConnection = new SqlConnectionStringBuilder(connection);
var qaMode = builder.Configuration.GetValue<bool>("GameRanking:QaMode");
var databaseName = sqlConnection.InitialCatalog;
var allowedDatabase = qaMode
    ? databaseName.Equals("GameRankingV02QA", StringComparison.OrdinalIgnoreCase)
        || databaseName.Equals("GameRankingV02SeedQA", StringComparison.OrdinalIgnoreCase)
    : databaseName.Equals("GameRankingV02", StringComparison.OrdinalIgnoreCase);
if (!sqlConnection.DataSource.Equals(@".\SQLDEV", StringComparison.OrdinalIgnoreCase)
    || !allowedDatabase
    || !sqlConnection.IntegratedSecurity
    || sqlConnection.AttachDBFilename.Length != 0
    || sqlConnection.FailoverPartner.Length != 0
    || sqlConnection.UserInstance)
{
    throw new InvalidOperationException("Đích kết nối GameRanking không được phép trong chế độ hiện tại.");
}

// Dùng shared memory để kết nối tới instance SQLDEV trên chính máy này.
sqlConnection.DataSource = @"lpc:.\SQLDEV";
builder.Services.AddDbContext<GameRankingDbContext>(options => options.UseSqlServer(sqlConnection.ConnectionString));
builder.Services.AddIdentityCore<IdentityUser>(options =>
{
    options.User.RequireUniqueEmail = true;
    options.Stores.MaxLengthForKeys = 128;
})
    .AddEntityFrameworkStores<GameRankingDbContext>()
    .AddSignInManager();
builder.Services.AddAuthentication(IdentityConstants.ApplicationScheme).AddIdentityCookies();
builder.Services.ConfigureApplicationCookie(options => options.LoginPath = "/Account/Login");
builder.Services.AddControllersWithViews(options => options.Filters.Add(new AutoValidateAntiforgeryTokenAttribute()));
builder.Services.AddScoped<MatchSimulation>();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

if (!app.Environment.IsDevelopment())
{
    app.UseHttpsRedirection();
}
app.UseRouting();
app.UseAuthentication();

app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();


await using (var scope = app.Services.CreateAsyncScope())
{
    var db = scope.ServiceProvider.GetRequiredService<GameRankingDbContext>();
    await db.Database.OpenConnectionAsync();
    try
    {
        // Xác nhận đích thực tế trên chính kết nối sẽ dùng để khởi tạo dữ liệu.
        await using var command = db.Database.GetDbConnection().CreateCommand();
        command.CommandText = """
            SELECT CONVERT(nvarchar(128), SERVERPROPERTY('InstanceName')), DB_NAME(),
                CONVERT(nvarchar(40), CONNECTIONPROPERTY('auth_scheme'))
            """;
        await using (var reader = await command.ExecuteReaderAsync())
        {
            if (!await reader.ReadAsync()
                || reader.IsDBNull(0)
                || !reader.GetString(0).Equals("SQLDEV", StringComparison.OrdinalIgnoreCase)
                || !reader.GetString(1).Equals(databaseName, StringComparison.OrdinalIgnoreCase)
                || reader.GetString(2) is not ("NTLM" or "KERBEROS"))
            {
                throw new InvalidOperationException("Đích SQL thực tế không khớp cấu hình GameRanking.");
            }
        }

        await DemoPlayers.SeedAsync(db);
    }
    finally
    {
        await db.Database.CloseConnectionAsync();
    }
}
await app.RunAsync();
