using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Viskaexpressen.Data;
using Viskaexpressen.Models;
using Viskaexpressen.Services;

namespace Viskaexpressen.Controllers;

public class LinjeController : Controller
{
    private readonly ApplicationDbContext _db;

    public LinjeController(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<IActionResult> Index(string? fran, string? till)
    {
        var linjer = await _db.Linjer.OrderBy(l => l.Namn).ToListAsync();
        var kort = new List<LinjeKort>();
        var linjeval = new List<LinjeVal>();

        foreach (var linje in linjer)
        {
            if (!LinjeStracka.ForsokDela(linje.Namn, out var linjeFran, out var linjeTill))
            {
                continue;
            }

            linjeval.Add(new LinjeVal { Fran = linjeFran, Till = linjeTill });
            if (!string.IsNullOrWhiteSpace(fran) && linjeFran != fran)
            {
                continue;
            }

            if (!string.IsNullOrWhiteSpace(till) && linjeTill != till)
            {
                continue;
            }

            kort.Add(new LinjeKort
            {
                Id = linje.Id,
                Fran = linjeFran,
                Till = linjeTill,
                Namn = linje.Namn,
                Tagtyp = linje.Tagtyp,
                Beskrivning = linje.Beskrivning,
                RestidMinuter = linje.RestidMinuter,
                Pris = linje.Pris
            });
        }

        return View(new LinjeIndexViewModel
        {
            Fran = fran,
            Till = till,
            Linjeval = linjeval,
            Stationer = linjeval.Select(v => v.Fran).Distinct().OrderBy(s => s).ToList(),
            Linjer = kort.OrderBy(l => l.Fran).ThenBy(l => l.Till).ToList()
        });
    }

    public async Task<IActionResult> Details(int id)
    {
        // Tågsätten hämtas via linjens avgångar. Tidtabellen visas inte här.
        var linje = await _db.Linjer
            .Include(l => l.Avgangar)
            .ThenInclude(a => a.Tagsatt)
            .FirstOrDefaultAsync(l => l.Id == id);

        if (linje == null)
        {
            return NotFound();
        }

        return View(linje);
    }
}
