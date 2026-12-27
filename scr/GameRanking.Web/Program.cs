using GameRanking.Web.Models;
using GameRanking.Web.Data;
using GameRanking.Web.Security;
using GameRanking.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

var cliMode = args.Length > 0 && args[0] == "cli";
ProvisioningCommand? provisioning = null;
if (!ProvisioningCommand.IsWebsiteInvocation(args) && !ProvisioningCommand.TryParse(args, out provisioning))
{
    Console.Error.WriteLine("Cú pháp: cli <init-roles|backfill-players|init-admin> --database <đích> [--baseline <tệp SHA-256>]");
    Console.Error.WriteLine("Website: web [tùy chọn cấu hình ASP.NET Core], hoặc chạy không đối số.");
    return (int)ProvisioningExit.Usage;
}

if (provisioning is not null && !SqlTarget.IsProvisioningDatabase(provisioning.Database))
{
    Console.Error.WriteLine("Database nằm ngoài phạm vi provisioning.");
    return (int)ProvisioningExit.InvalidTarget;
}

// Không chuyển tham số nghiệp vụ CLI cho ASP.NET Core Configuration.
var builder = WebApplication.CreateBuilder(cliMode || args.Length == 0 ? [] : args[1..]);
if (!cliMode && Uri.TryCreate(builder.Configuration["urls"], UriKind.Absolute, out var listenUrl)
    && listenUrl.IsLoopback && !builder.Configuration["urls"]!.Contains(';'))
{
    // Local Release runs need the build manifest for generated CSS and fingerprinted assets.
    builder.WebHost.UseStaticWebAssets();
}
SqlTarget target;
try
{
    target = SqlTarget.Read(builder.Configuration);
}
catch (Exception error) when (error is InvalidOperationException or ArgumentException or FormatException)
{
    Console.Error.WriteLine("Cấu hình đích SQL không hợp lệ.");
    return (int)ProvisioningExit.InvalidTarget;
}

if (cliMode)
    builder.Logging.ClearProviders();

builder.Services.AddSingleton(target);
builder.Services.AddDbContext<GameRankingDbContext>(options => options.UseSqlServer(target.ConnectionString));
builder.Services.AddIdentityCore<ApplicationUser>(IdentityAccess.ConfigureIdentity)
    .AddRoles<IdentityRole>()
    .AddEntityFrameworkStores<GameRankingDbContext>()
    .AddSignInManager()
    .AddClaimsPrincipalFactory<VersionedPrincipalFactory>();
builder.Services.AddAuthentication(IdentityConstants.ApplicationScheme).AddIdentityCookies();
builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Account/Login";
    options.AccessDeniedPath = "/Account/AccessDenied";
    options.Events.OnValidatePrincipal = IdentityAccess.ValidateCookieAsync;
});
builder.Services.AddAuthorization(options =>
{
    options.AddPolicy(IdentityAccess.AdminOnly,
        policy => policy.RequireAuthenticatedUser().AddRequirements(new ExclusiveRoleRequirement(IdentityAccess.Admin)));
    options.AddPolicy(IdentityAccess.PlayerOnly,
        policy => policy.RequireAuthenticatedUser().AddRequirements(new ExclusiveRoleRequirement(IdentityAccess.Player)));
});
builder.Services.AddScoped<IAuthorizationHandler, ExclusiveRoleHandler>();
builder.Services.AddScoped<IdentityProvisioning>();
builder.Services.AddControllersWithViews(options => options.Filters.Add(new AutoValidateAntiforgeryTokenAttribute()));
builder.Services.AddScoped<MatchSimulation>();
builder.Services.AddScoped<MatchAdministration>();
builder.Services.AddScoped<AccountLockService>();

await using var app = builder.Build();
if (provisioning is not null)
{
    await using var scope = app.Services.CreateAsyncScope();
    var result = await scope.ServiceProvider.GetRequiredService<IdentityProvisioning>().RunAsync(provisioning);
    var output = result == ProvisioningExit.Success ? Console.Out : Console.Error;
    output.WriteLine($"{provisioning.Name} | {provisioning.Database} | {result} ({(int)result})");
    return (int)result;
}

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
    name: "areas",
    pattern: "{area:exists}/{controller=Dashboard}/{action=Index}/{id?}")
    .WithStaticAssets();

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
        if (!await target.VerifyOpenConnectionAsync(db))
            throw new InvalidOperationException("Đích SQL thực tế không khớp cấu hình GameRanking.");
        await DemoPlayers.SeedAsync(db);
    }
    finally
    {
        await db.Database.CloseConnectionAsync();
    }
}
await app.RunAsync();
return 0;
