namespace Viskaexpressen.Models;

public class LinjeIndexViewModel
{
    public string? Fran { get; set; }

    public string? Till { get; set; }

    public List<LinjeVal> Linjeval { get; set; } = new();

    public List<string> Stationer { get; set; } = new();

    public List<LinjeKort> Linjer { get; set; } = new();
}

public class LinjeKort
{
    public int Id { get; set; }

    public string Fran { get; set; } = string.Empty;

    public string Till { get; set; } = string.Empty;

    public string Namn { get; set; } = string.Empty;

    public string Tagtyp { get; set; } = string.Empty;

    public string Beskrivning { get; set; } = string.Empty;

    public int RestidMinuter { get; set; }

    public decimal Pris { get; set; }
}
