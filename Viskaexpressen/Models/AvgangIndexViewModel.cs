namespace Viskaexpressen.Models;

public class AvgangIndexViewModel
{
    public DateTime ValtDatum { get; set; }

    public List<DateTime> Dagar { get; set; } = new();

    public string? Fran { get; set; }

    public string? Till { get; set; }

    public int? LinjeId { get; set; }

    public string? LinjeNamn { get; set; }

    public List<LinjeVal> Linjeval { get; set; } = new();

    public List<string> Stationer { get; set; } = new();

    public List<AvgangRad> Avgangar { get; set; } = new();
}

public class LinjeVal
{
    public string Fran { get; set; } = string.Empty;

    public string Till { get; set; } = string.Empty;
}

public class AvgangRad
{
    public int Id { get; set; }

    public DateTime Avgangstid { get; set; }

    public DateTime Ankomsttid { get; set; }

    public string Fran { get; set; } = string.Empty;

    public string Till { get; set; } = string.Empty;

    public string LinjeNamn { get; set; } = string.Empty;

    public string Tagtyp { get; set; } = string.Empty;

    public string TagsattNummer { get; set; } = string.Empty;

    public int RestidMinuter { get; set; }

    public decimal Pris { get; set; }

    public int LedigaPlatser { get; set; }

    public bool Fullbokad => LedigaPlatser <= 0;

    // Gränsen är antal platser, så statusen syns även utan färg.
    public string Platstatus => LedigaPlatser <= 0 ? "full" : LedigaPlatser <= 8 ? "fa" : "bra";
}
