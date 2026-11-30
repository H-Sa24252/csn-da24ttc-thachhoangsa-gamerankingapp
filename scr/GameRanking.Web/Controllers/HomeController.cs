using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using GameRanking.Web.Models;

using GameRanking.Web.Data;
using GameRanking.Web.Services;

namespace GameRanking.Web.Controllers;

public class HomeController(GameRankingDbContext db) : Controller
{
    public async Task<IActionResult> Index(CancellationToken cancellationToken) =>
        View(await RankingStatistics.ReadAsync(db, cancellationToken));

    [HttpGet]
    public IActionResult GameInfo() => View();

    public IActionResult Privacy()
    {
        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
