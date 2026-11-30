namespace Viskaexpressen.Models;

public class HomeIndexViewModel
{
    public List<LinjeVal> Linjeval { get; set; } = new();

    public List<string> Stationer { get; set; } = new();

    public List<DateTime> Dagar { get; set; } = new();

    public List<AvgangRad> Kommande { get; set; } = new();
}
