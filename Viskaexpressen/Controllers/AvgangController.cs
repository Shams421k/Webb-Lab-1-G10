using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Viskaexpressen.Data;
using Viskaexpressen.Models;
using Viskaexpressen.Services;

namespace Viskaexpressen.Controllers;

public class AvgangController : Controller
{
    private readonly ApplicationDbContext _db;

    public AvgangController(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<IActionResult> Index(DateTime? datum, string? fran, string? till, int? linjeId)
    {
        var linjer = await _db.Linjer.OrderBy(l => l.Namn).ToListAsync();
        var linjeval = TillVal(linjer);
        var stationer = linjeval.Select(v => v.Fran).Distinct().OrderBy(s => s).ToList();

        string? linjeNamn = null;
        if (linjeId != null)
        {
            var linje = linjer.FirstOrDefault(l => l.Id == linjeId);
            if (linje == null)
            {
                return NotFound();
            }

            linjeNamn = linje.Namn;
            if (LinjeStracka.ForsokDela(linje.Namn, out var linjeFran, out var linjeTill))
            {
                fran = linjeFran;
                till = linjeTill;
            }
        }

        var valtDatum = datum?.Date ?? DateTime.Today;
        var dagar = Enumerable.Range(0, 7).Select(i => DateTime.Today.AddDays(i)).ToList();

        var rader = await _db.Avgangar
            .Where(a => a.Avgangstid.Date == valtDatum)
            .OrderBy(a => a.Avgangstid)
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

        foreach (var rad in rader)
        {
            rad.Ankomsttid = rad.Avgangstid.AddMinutes(rad.RestidMinuter);
            if (rad.LedigaPlatser < 0)
            {
                rad.LedigaPlatser = 0;
            }

            if (LinjeStracka.ForsokDela(rad.LinjeNamn, out var radFran, out var radTill))
            {
                rad.Fran = radFran;
                rad.Till = radTill;
            }
        }

        if (linjeId != null)
        {
            var namn = linjeNamn;
            rader = rader.Where(r => r.LinjeNamn == namn).ToList();
        }
        else
        {
            if (!string.IsNullOrWhiteSpace(fran))
            {
                rader = rader.Where(r => r.Fran == fran).ToList();
            }

            if (!string.IsNullOrWhiteSpace(till))
            {
                rader = rader.Where(r => r.Till == till).ToList();
            }
        }

        return View(new AvgangIndexViewModel
        {
            ValtDatum = valtDatum,
            Dagar = dagar,
            Fran = fran,
            Till = till,
            LinjeId = linjeId,
            LinjeNamn = linjeNamn,
            Linjeval = linjeval,
            Stationer = stationer,
            Avgangar = rader
        });
    }

    private static List<LinjeVal> TillVal(List<Linje> linjer)
    {
        var val = new List<LinjeVal>();
        foreach (var linje in linjer)
        {
            if (LinjeStracka.ForsokDela(linje.Namn, out var fran, out var till))
            {
                val.Add(new LinjeVal { Fran = fran, Till = till });
            }
        }

        return val;
    }
}
