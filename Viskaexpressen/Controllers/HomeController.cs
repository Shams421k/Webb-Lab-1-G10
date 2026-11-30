using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Viskaexpressen.Data;
using Viskaexpressen.Models;
using Viskaexpressen.Services;

namespace Viskaexpressen.Controllers;

public class HomeController : Controller
{
    private readonly ApplicationDbContext _db;

    public HomeController(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<IActionResult> Index()
    {
        var linjer = await _db.Linjer.OrderBy(l => l.Namn).ToListAsync();
        var linjeval = new List<LinjeVal>();

        foreach (var linje in linjer)
        {
            if (!LinjeStracka.ForsokDela(linje.Namn, out var fran, out var till))
            {
                continue;
            }

            linjeval.Add(new LinjeVal { Fran = fran, Till = till });
        }

        var nu = DateTime.Now;
        var kommande = await _db.Avgangar
            .Where(a => a.Avgangstid >= nu && a.Avgangstid < DateTime.Today.AddDays(7))
            .OrderBy(a => a.Avgangstid)
            .Take(3)
            .Select(a => new AvgangRad
            {
                Id = a.Id,
                Avgangstid = a.Avgangstid,
                LinjeNamn = a.Linje.Namn,
                Tagtyp = a.Linje.Tagtyp,
                TagsattNummer = a.Tagsatt.Nummer,
                RestidMinuter = a.Linje.RestidMinuter,
                Pris = a.Linje.Pris,
                LedigaPlatser = a.Tagsatt.AntalPlatser - a.Bokningar.Count
            })
            .ToListAsync();

        foreach (var rad in kommande)
        {
            rad.Ankomsttid = rad.Avgangstid.AddMinutes(rad.RestidMinuter);
            if (rad.LedigaPlatser < 0)
            {
                rad.LedigaPlatser = 0;
            }

            if (LinjeStracka.ForsokDela(rad.LinjeNamn, out var fran, out var till))
            {
                rad.Fran = fran;
                rad.Till = till;
            }
        }

        return View(new HomeIndexViewModel
        {
            Linjeval = linjeval,
            Stationer = linjeval.Select(v => v.Fran).Distinct().OrderBy(s => s).ToList(),
            Dagar = Enumerable.Range(0, 7).Select(i => DateTime.Today.AddDays(i)).ToList(),
            Kommande = kommande
        });
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
