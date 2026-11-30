using System.Security.Claims;
using GameRanking.Web.Data;
using GameRanking.Web.Models;
using GameRanking.Web.Security;
using GameRanking.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GameRanking.Web.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Policy = IdentityAccess.AdminOnly)]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class MatchesController(GameRankingDbContext db, MatchAdministration administration) : Controller
{
    private IQueryable<AdminMatchRow> Rows(int? id = null) =>
        from match in db.Matches.AsNoTracking()
        where id == null || match.MatchId == id
        join winner in db.Players on match.WinnerPlayerId equals winner.PlayerId
        join loser in db.Players on match.LoserPlayerId equals loser.PlayerId
        orderby match.PlayedAtUtc descending, match.MatchId descending
        select new AdminMatchRow(match, winner.DisplayName, loser.DisplayName,
            db.MatchResultAudits.Any(audit => audit.MatchId == match.MatchId
                && audit.Action == MatchResultAudit.Correction));

    [HttpGet]
    public async Task<IActionResult> Index(int page, CancellationToken cancellationToken)
    {
        const int pageSize = 20;
        var count = await db.Matches.CountAsync(cancellationToken);
        var lastPage = Math.Max(1, (int)(((long)count + pageSize - 1) / pageSize));
        page = Math.Clamp(page, 1, lastPage);
        var rows = await Rows().Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(cancellationToken);
        return View(new AdminMatchList(rows, page, lastPage));
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id, CancellationToken cancellationToken)
    {
        var row = await Rows(id).SingleOrDefaultAsync(cancellationToken);
        if (row is null)
            return NotFound();
        var audits = await db.MatchResultAudits.AsNoTracking().Where(item => item.MatchId == id)
            .Include(item => item.AdminUser).OrderByDescending(item => item.ChangedAtUtc)
            .ThenByDescending(item => item.AuditId).ToListAsync(cancellationToken);
        return View(new AdminMatchDetails(row, audits));
    }

    [HttpPost]
    public Task<IActionResult> Correct([FromRoute] int id, [FromForm] MatchChangeInput input, CancellationToken cancellationToken) =>
        ChangeAsync(id, input, false, cancellationToken);

    [HttpPost]
    public Task<IActionResult> Cancel([FromRoute] int id, [FromForm] MatchChangeInput input, CancellationToken cancellationToken) =>
        ChangeAsync(id, input, true, cancellationToken);

    private async Task<IActionResult> ChangeAsync(int id, MatchChangeInput input, bool cancel,
        CancellationToken cancellationToken)
    {
        var adminId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (adminId is null)
            return Challenge();
        var version = new byte[8];
        if (!ModelState.IsValid || input.RowVersion is not { Length: 12 }
            || !Convert.TryFromBase64String(input.RowVersion, version, out var length) || length != version.Length)
            return BadRequest("Biểu mẫu không hợp lệ. Hãy tải lại chi tiết trận.");

        var result = await administration.ChangeAsync(id, adminId, version, input.Reason, cancel, cancellationToken);
        if (result == MatchChangeResult.NotFound)
            return NotFound();

        TempData["MatchMessage"] = result switch
        {
            MatchChangeResult.Saved => cancel ? "Đã hủy trận đấu." : "Đã đảo kết quả thắng/thua.",
            MatchChangeResult.AlreadyCancelled => "Trận đã hủy.",
            MatchChangeResult.InvalidReason => "Hãy nhập lý do từ 1 đến 500 ký tự sau khi bỏ khoảng trắng ở hai đầu.",
            _ => "Dữ liệu đã thay đổi hoặc đang được cập nhật. Hãy kiểm tra kết quả hiện tại trước khi thử lại."
        };
        return RedirectToAction(nameof(Details), new { id });
    }
}

public sealed record AdminMatchRow(Match Match, string Winner, string Loser, bool IsCorrected)
{
    public string Status => Match.IsCancelled ? "Đã hủy" : IsCorrected ? "Đã sửa" : "Có hiệu lực";
}

public sealed record AdminMatchList(IReadOnlyList<AdminMatchRow> Rows, int Page, int LastPage);
public sealed record AdminMatchDetails(AdminMatchRow Row, IReadOnlyList<MatchResultAudit> Audits);
public sealed record MatchChangeInput(string? Reason, string? RowVersion);
