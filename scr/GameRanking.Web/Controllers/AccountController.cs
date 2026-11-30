using GameRanking.Web.Data;
using GameRanking.Web.Models;
using GameRanking.Web.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace GameRanking.Web.Controllers;

public sealed class AccountController(
    GameRankingDbContext db,
    UserManager<ApplicationUser> users,
    SignInManager<ApplicationUser> signIn) : Controller
{
    [HttpGet]
    public IActionResult Register() => User.Identity?.IsAuthenticated == true
        ? SignedInDestination()
        : View(new RegisterInput());

    [HttpPost]
    public async Task<IActionResult> Register(RegisterInput input)
    {
        if (User.Identity?.IsAuthenticated == true)
            return SignedInDestination();
        if (!ModelState.IsValid)
            return View(input);

        var email = input.Email.Trim();
        var user = new ApplicationUser { UserName = email, Email = email };
        await using var transaction = await db.Database.BeginTransactionAsync();
        try
        {
            var result = await users.CreateAsync(user, input.Password);
            if (!result.Succeeded)
            {
                foreach (var error in result.Errors)
                    ModelState.AddModelError("", error.Description);
                return View(input);
            }

            var membership = await users.AddToRoleAsync(user, IdentityAccess.Player);
            if (!membership.Succeeded)
            {
                ModelState.AddModelError("", "Không thể hoàn tất đăng ký. Vui lòng thử lại.");
                return View(input);
            }

            db.Players.Add(Player.Create(input.DisplayName.Trim(), DateTime.UtcNow, user.Id));
            await db.SaveChangesAsync();
            await transaction.CommitAsync();
        }
        catch (DbUpdateException error) when (error.InnerException is SqlException { Number: 2601 or 2627 })
        {
            ModelState.AddModelError("", "Email này đã được sử dụng.");
            return View(input);
        }

        await signIn.SignInAsync(user, isPersistent: false);
        return RedirectToAction(nameof(Profile));
    }

    [HttpGet]
    public IActionResult Login(string? returnUrl) => User.Identity?.IsAuthenticated == true
        ? SignedInDestination()
        : View(new LoginInput { ReturnUrl = returnUrl });

    [HttpPost]
    public async Task<IActionResult> Login(LoginInput input)
    {
        if (User.Identity?.IsAuthenticated == true)
            return SignedInDestination();
        if (!ModelState.IsValid)
            return View(input);

        var user = await users.FindByEmailAsync(input.Email.Trim());
        if (user is not null)
        {
            var roles = await users.GetRolesAsync(user);
            var admin = IdentityAccess.HasOnlyRole(roles, IdentityAccess.Admin);
            if (admin || (!user.IsAdministrativelyLocked && IdentityAccess.HasOnlyRole(roles, IdentityAccess.Player)))
            {
                var result = await signIn.PasswordSignInAsync(user, input.Password, false, lockoutOnFailure: true);
                if (result.Succeeded)
                    return admin ? Dashboard() : PlayerDestination(input.ReturnUrl);
            }
        }

        ModelState.AddModelError("", "Không thể đăng nhập. Kiểm tra email và mật khẩu rồi thử lại.");
        return View(input);
    }

    [Authorize(Policy = IdentityAccess.PlayerOnly), HttpGet]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> History(CancellationToken cancellationToken)
    {
        var userId = users.GetUserId(User);
        if (userId is null)
            return Challenge();

        var playerId = await db.Players.Where(player => player.UserId == userId)
            .Select(player => (int?)player.PlayerId).SingleOrDefaultAsync(cancellationToken);
        if (playerId is null)
            return NotFound();

        var history = await (
            from match in db.Matches
            where match.WinnerPlayerId == playerId || match.LoserPlayerId == playerId
            let won = match.WinnerPlayerId == playerId
            join opponent in db.Players on (won ? match.LoserPlayerId : match.WinnerPlayerId) equals opponent.PlayerId
            orderby match.PlayedAtUtc descending, match.MatchId descending
            select new MatchHistoryRow(match.MatchId, match.PlayedAtUtc, opponent.DisplayName, won,
                match.IsCancelled, db.MatchResultAudits.Any(audit => audit.MatchId == match.MatchId
                    && audit.Action == MatchResultAudit.Correction)))
            .ToListAsync(cancellationToken);
        return View(history);
    }

    [Authorize, HttpPost]
    public async Task<IActionResult> Logout()
    {
        await signIn.SignOutAsync();
        return RedirectToAction("Index", "Home");
    }

    [Authorize(Policy = IdentityAccess.PlayerOnly), HttpGet]
    public async Task<IActionResult> Profile()
    {
        var user = await users.GetUserAsync(User);
        if (user is null)
            return Challenge();

        var player = await db.Players.AsNoTracking().SingleOrDefaultAsync(item => item.UserId == user.Id);
        if (player is null)
            return NotFound();

        return View(new ProfileViewModel(new ProfileInput { DisplayName = player.DisplayName }, user.Email!, player));
    }

    [Authorize(Policy = IdentityAccess.PlayerOnly), HttpPost]
    public async Task<IActionResult> Profile([Bind(Prefix = "Input")] ProfileInput input)
    {
        var user = await users.GetUserAsync(User);
        if (user is null)
            return Challenge();

        var player = await db.Players.SingleOrDefaultAsync(item => item.UserId == user.Id);
        if (player is null)
            return NotFound();

        if (ModelState.IsValid)
        {
            player.DisplayName = input.DisplayName.Trim();
            try
            {
                await db.SaveChangesAsync();
                return RedirectToAction(nameof(Profile));
            }
            catch (DbUpdateConcurrencyException)
            {
                ModelState.AddModelError("", "Hồ sơ vừa được cập nhật. Tải lại trang và thử lại.");
            }
        }

        return View(new ProfileViewModel(input, user.Email!, player));
    }

    [HttpGet]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public IActionResult AccessDenied()
    {
        Response.StatusCode = StatusCodes.Status403Forbidden;
        return View();
    }

    private IActionResult Dashboard() =>
        RedirectToAction("Index", "Dashboard", new { area = "Admin" });

    private IActionResult SignedInDestination()
    {
        if (User.IsInRole(IdentityAccess.Admin) && !User.IsInRole(IdentityAccess.Player))
            return Dashboard();
        if (User.IsInRole(IdentityAccess.Player) && !User.IsInRole(IdentityAccess.Admin))
            return RedirectToAction(nameof(Profile));
        return RedirectToAction(nameof(AccessDenied));
    }

    private IActionResult PlayerDestination(string? returnUrl)
    {
        if (returnUrl is null || !returnUrl.StartsWith('/') || !Url.IsLocalUrl(returnUrl))
            return RedirectToAction(nameof(Profile));

        // Chỉ sinh lại URL cho các đường dẫn GET có trong ma trận phân quyền.
        var path = returnUrl.ToLowerInvariant() switch
        {
            "/" or "/home/index" => Url.Action("Index", "Home"),
            "/home/privacy" => Url.Action("Privacy", "Home"),
            "/rankings/score" or "/rankings/score?rows=false" => Url.Action("Score", "Rankings"),
            "/rankings/level" or "/rankings/level?rows=false" => Url.Action("Level", "Rankings"),
            "/sortingbenchmark/index" => Url.Action("Index", "SortingBenchmark"),
            "/account/profile" => Url.Action(nameof(Profile)),
            "/account/history" => Url.Action(nameof(History)),
            "/matches/index" => Url.Action("Index", "Matches"),
            _ => null
        };
        return path is null ? RedirectToAction(nameof(Profile)) : LocalRedirect(path);
    }
}
