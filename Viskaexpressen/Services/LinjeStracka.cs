namespace Viskaexpressen.Services;

// Linjenamn är "Borås C → Göteborg C". Det finns ingen separat stationstabell.
public static class LinjeStracka
{
    public static bool ForsokDela(string namn, out string fran, out string till)
    {
        var delar = namn.Split('→', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
        if (delar.Length == 2)
        {
            fran = delar[0];
            till = delar[1];
            return true;
        }

        fran = namn;
        till = string.Empty;
        return false;
    }
}
