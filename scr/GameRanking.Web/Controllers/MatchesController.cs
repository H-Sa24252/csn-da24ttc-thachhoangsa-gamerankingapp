using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using GameRanking.Web.Data;
using GameRanking.Web.Models;
using GameRanking.Web.Services;
using GameRanking.Web.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace GameRanking.Web.Controllers;

[Authorize(Policy = IdentityAccess.PlayerOnly)]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class MatchesController(GameRankingDbContext db, MatchSimulation simulation,
    ILogger<MatchesController> logger) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userId is null)
            return Challenge();

        return await LoadPlayersAsync(userId, cancellationToken)
            ? View(new MatchSimulationInput { RequestId = Guid.NewGuid() })
            : NotFound();
    }

    [HttpPost]
    public async Task<IActionResult> Index([FromForm] MatchSimulationInput input, CancellationToken cancellationToken)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userId is null)
            return Challenge();

        var form = await Request.ReadFormAsync(cancellationToken);
        if (form.Keys.Any(key => key.Equals("FirstPlayerId", StringComparison.OrdinalIgnoreCase) ||
                                 key.Equals("input.FirstPlayerId", StringComparison.OrdinalIgnoreCase) ||
                                 key.Equals("PlayerId", StringComparison.OrdinalIgnoreCase) ||
                                 key.Equals("input.PlayerId", StringComparison.OrdinalIgnoreCase)))
            return BadRequest("Hồ sơ chính chủ được xác định từ phiên đăng nhập.");

        if (input.RequestId == Guid.Empty)
            ModelState.AddModelError("", "Biểu mẫu không hợp lệ. Tải lại trang và thử lại.");

        if (ModelState.IsValid)
        {
            var hash = SHA256.HashData(Encoding.UTF8.GetBytes($"{userId}:{input.RequestId:N}"));
            var requestId = new Guid(hash.AsSpan(0, 16));
            try
            {
                var result = await simulation.SimulateAsync(userId, input.OpponentPlayerId, requestId, cancellationToken);
                if (result is not null)
                {
                    ViewData["Result"] = result;
                    ModelState.Remove(nameof(MatchSimulationInput.RequestId));
                    input.RequestId = Guid.NewGuid();
                }
                else
                {
                    ModelState.AddModelError("", "Người tham gia không hợp lệ, trận đã hủy hoặc biểu mẫu đã được dùng cho một cặp khác.");
                }
            }
            catch (Exception error) when (error is DbUpdateException or SqlException or OverflowException)
            {
                logger.LogWarning("Không thể lưu trận mô phỏng ({ErrorType}).", error.GetType().Name);
                ModelState.AddModelError("", "Chưa thể lưu kết quả. Bạn có thể thử lại với cùng biểu mẫu.");
            }
        }

        return await LoadPlayersAsync(userId, cancellationToken) ? View(input) : NotFound();
    }

    private async Task<bool> LoadPlayersAsync(string userId, CancellationToken cancellationToken)
    {
        var player = await db.Players.AsNoTracking().Where(item => item.UserId == userId)
            .Select(item => new { item.PlayerId, item.DisplayName }).SingleOrDefaultAsync(cancellationToken);
        if (player is null)
            return false;

        ViewData["CurrentPlayer"] = $"{player.DisplayName} (#{player.PlayerId})";
        ViewBag.Players = await simulation.EligiblePlayers().AsNoTracking()
            .Where(item => item.PlayerId != player.PlayerId).OrderBy(item => item.DisplayName)
            .ThenBy(item => item.PlayerId)
            .Select(item => new SelectListItem(item.DisplayName + " (#" + item.PlayerId + ")",
                item.PlayerId.ToString())).ToListAsync(cancellationToken);
        return true;
    }
}
