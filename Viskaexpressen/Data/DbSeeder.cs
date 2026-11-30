using Microsoft.EntityFrameworkCore;
using Viskaexpressen.Models;
using Viskaexpressen.Services;

namespace Viskaexpressen.Data;

public static class DbSeeder
{
    private const int DagarFramat = 7;
    private const int AvgangarPerDag = 4;

    private static readonly string[] Fornamn =
    {
        "Anna", "Erik", "Maria", "Johan", "Sara", "Karl", "Emma", "Lars",
        "Elin", "Oskar", "Fatima", "Ali", "Ida", "Mohammed", "Linnea", "Peter"
    };

    private static readonly string[] Efternamn =
    {
        "Andersson", "Johansson", "Karlsson", "Nilsson", "Eriksson", "Larsson",
        "Olsson", "Persson", "Svensson", "Gustafsson", "Hassan", "Lindberg"
    };

    // Tider i minuter från midnatt. Linjerna förskjuts så att tågsätten inte krockar.
    private static readonly int[] Tider =
    {
        6 * 60 + 12, 7 * 60 + 35, 8 * 60 + 50, 10 * 60 + 5,
        11 * 60 + 25, 12 * 60 + 55, 14 * 60 + 10, 15 * 60 + 40,
        17 * 60 + 5, 18 * 60 + 30, 19 * 60 + 55, 21 * 60 + 10
    };

    private static readonly LinjeMall[] Linjer =
    {
        new("Borås C → Göteborg C", "Regionaltåg", "Vardagslinje längs Viskadalen med stopp i bland annat Kinna och Skene.", 65, 95),
        new("Göteborg C → Borås C", "Express", "Direkt express tillbaka mot Borås med färre uppehåll.", 48, 119),
        new("Borås C → Jönköping C", "Express", "Expressavgång mot Jönköping med få stopp.", 75, 139),
        new("Jönköping C → Borås C", "Express", "Retur från Jönköping mot Borås med få stopp.", 75, 139),
        new("Borås C → Varberg", "Regionaltåg", "Regionaltur mot kusten via Veddige.", 55, 85),
        new("Varberg → Borås C", "Regionaltåg", "Retur från kusten via Veddige till Borås.", 55, 85),
        new("Borås C → Ulricehamn", "Regionaltåg", "Kort tur österut mellan Borås och Ulricehamn.", 28, 49),
        new("Ulricehamn → Borås C", "Regionaltåg", "Kort retur från Ulricehamn till Borås.", 28, 49),
        new("Borås C → Alingsås", "Regionaltåg", "Regionaltur norrut mot Alingsås.", 35, 59),
        new("Alingsås → Borås C", "Regionaltåg", "Retur från Alingsås till Borås.", 35, 59),
        new("Borås C → Trollhättan", "Express", "Express norrut mot Trollhättan.", 80, 149),
        new("Trollhättan → Borås C", "Express", "Retur från Trollhättan till Borås.", 80, 149),
        new("Borås C → Skövde C", "Express", "Express nordost mot Skövde.", 70, 129),
        new("Skövde C → Borås C", "Express", "Retur från Skövde till Borås.", 70, 129)
    };

    public static void Seed(ApplicationDbContext db)
    {
        db.Database.SetCommandTimeout(180);
        // Befintliga linjer, bokningar och gamla avgångar lämnas kvar.
        LaggTillSaknadeLinjer(db);
        var tagsatt = LaggTillSaknadeTagsatt(db);
        var nya = LaggTillKommandeAvgangar(db, tagsatt);
        if (nya.Count > 0)
        {
            SkapaExempelbokningar(db, nya);
        }
    }

    private static void LaggTillSaknadeLinjer(ApplicationDbContext db)
    {
        var finns = db.Linjer.Select(l => l.Namn).ToHashSet();
        var saknas = Linjer
            .Where(l => !finns.Contains(l.Namn))
            .Select(l => new Linje
            {
                Namn = l.Namn,
                Tagtyp = l.Tagtyp,
                Beskrivning = l.Beskrivning,
                RestidMinuter = l.Restid,
                Pris = l.Pris
            })
            .ToList();

        if (saknas.Count == 0)
        {
            return;
        }

        db.Linjer.AddRange(saknas);
        db.SaveChanges();
    }

    private static List<Tagsatt> LaggTillSaknadeTagsatt(ApplicationDbContext db)
    {
        var finns = db.Tagsatter.ToList();
        var nummer = finns.Select(t => t.Nummer).ToHashSet();
        var extra = new (string Nummer, int Platser)[]
        {
            ("VE-101", 48),
            ("VE-110", 40),
            ("VE-202", 96),
            ("VE-215", 72),
            ("VE-303", 160),
            ("VE-330", 120),
            ("VE-404", 64),
            ("VE-508", 56)
        };

        var saknas = extra
            .Where(t => !nummer.Contains(t.Nummer))
            .Select(t => new Tagsatt { Nummer = t.Nummer, AntalPlatser = t.Platser })
            .ToList();

        if (saknas.Count > 0)
        {
            db.Tagsatter.AddRange(saknas);
            db.SaveChanges();
            finns.AddRange(saknas);
        }

        return finns.OrderBy(t => t.Nummer).ToList();
    }

    private static List<Avgang> LaggTillKommandeAvgangar(ApplicationDbContext db, List<Tagsatt> tagsatt)
    {
        var linjer = db.Linjer.OrderBy(l => l.Namn).ToList();
        var idag = DateTime.Today;
        var slut = idag.AddDays(DagarFramat);

        var befintliga = db.Avgangar
            .Where(a => a.Avgangstid >= idag && a.Avgangstid < slut)
            .Select(a => new
            {
                a.LinjeId,
                a.Avgangstid,
                a.TagsattId,
                Restid = a.Linje.RestidMinuter
            })
            .ToList();

        var pass = befintliga
            .Select(a => (a.TagsattId, Start: a.Avgangstid, Slut: a.Avgangstid.AddMinutes(a.Restid)))
            .ToList();
        var redan = befintliga.Select(a => (a.LinjeId, a.Avgangstid)).ToHashSet();
        var nya = new List<Avgang>();

        for (var dagIndex = 0; dagIndex < DagarFramat; dagIndex++)
        {
            var dag = idag.AddDays(dagIndex);

            for (var linjeIndex = 0; linjeIndex < linjer.Count; linjeIndex++)
            {
                var linje = linjer[linjeIndex];
                var antal = befintliga.Count(a => a.LinjeId == linje.Id && a.Avgangstid.Date == dag)
                    + nya.Count(a => a.LinjeId == linje.Id && a.Avgangstid.Date == dag);
                var behov = AvgangarPerDag - antal;
                if (behov <= 0)
                {
                    continue;
                }

                foreach (var minuter in Kandidattider(linjeIndex))
                {
                    if (behov <= 0)
                    {
                        break;
                    }

                    var start = dag.AddMinutes(minuter);
                    if (!redan.Add((linje.Id, start)))
                    {
                        continue;
                    }

                    var ankomst = start.AddMinutes(linje.RestidMinuter);
                    var satt = LedigtTagsatt(tagsatt, pass, start, ankomst, linjeIndex + dagIndex);
                    if (satt == null)
                    {
                        redan.Remove((linje.Id, start));
                        continue;
                    }

                    nya.Add(new Avgang
                    {
                        LinjeId = linje.Id,
                        TagsattId = satt.Id,
                        Tagsatt = satt,
                        Avgangstid = start
                    });
                    pass.Add((satt.Id, start, ankomst));
                    behov--;
                }
            }
        }

        if (nya.Count > 0)
        {
            db.Avgangar.AddRange(nya);
            db.SaveChanges();
        }

        return nya;
    }

    private static IEnumerable<int> Kandidattider(int linjeIndex)
    {
        for (var k = 0; k < Tider.Length; k++)
        {
            yield return Tider[(linjeIndex + k) % Tider.Length];
        }
    }

    private static Tagsatt? LedigtTagsatt(
        List<Tagsatt> tagsatt,
        List<(int TagsattId, DateTime Start, DateTime Slut)> pass,
        DateTime start,
        DateTime slut,
        int forskjutning)
    {
        for (var i = 0; i < tagsatt.Count; i++)
        {
            var satt = tagsatt[(forskjutning + i) % tagsatt.Count];
            var upptagen = pass.Any(p => p.TagsattId == satt.Id && p.Start < slut && start < p.Slut);
            if (!upptagen)
            {
                return satt;
            }
        }

        return null;
    }

    private static void SkapaExempelbokningar(ApplicationDbContext db, List<Avgang> nya)
    {
        var anvandaNummer = db.Bokningar.Select(b => b.Bokningsnummer).ToHashSet();
        var slump = new Random(2026);

        foreach (var dag in nya.GroupBy(a => a.Avgangstid.Date))
        {
            var ordnade = dag.OrderBy(a => a.Tagsatt.AntalPlatser).ThenBy(a => a.Avgangstid).ToList();
            if (ordnade.Count == 0)
            {
                continue;
            }

            // En full avgång och en med få platser per dag. Övriga har många lediga.
            LaggTillBokningar(db, ordnade[0], ordnade[0].Tagsatt.AntalPlatser, anvandaNummer, slump);
            if (ordnade.Count > 1)
            {
                var faKvar = Math.Max(1, ordnade[1].Tagsatt.AntalPlatser - 4);
                LaggTillBokningar(db, ordnade[1], faKvar, anvandaNummer, slump);
            }

            foreach (var avgang in ordnade.Skip(2))
            {
                LaggTillBokningar(db, avgang, Math.Min(3, avgang.Tagsatt.AntalPlatser), anvandaNummer, slump);
            }
        }

        db.SaveChanges();
    }

    private static void LaggTillBokningar(
        ApplicationDbContext db,
        Avgang avgang,
        int antal,
        HashSet<string> anvandaNummer,
        Random slump)
    {
        for (var plats = 1; plats <= antal; plats++)
        {
            var fornamn = Fornamn[slump.Next(Fornamn.Length)];
            var efternamn = Efternamn[slump.Next(Efternamn.Length)];

            string nummer;
            do
            {
                nummer = BokningsnummerGenerator.Skapa();
            } while (!anvandaNummer.Add(nummer));

            db.Bokningar.Add(new Bokning
            {
                AvgangId = avgang.Id,
                PlatsNummer = plats,
                Bokningsnummer = nummer,
                Namn = $"{fornamn} {efternamn}",
                Epost = $"{fornamn}.{efternamn}@exempel.se".ToLowerInvariant()
            });
        }
    }

    private sealed record LinjeMall(string Namn, string Tagtyp, string Beskrivning, int Restid, decimal Pris);
}
