namespace PedalCalibrator3Axis.Models;

public static class GameCatalog
{
    public static readonly string[] Names = { "Automatico", "iRacing", "Assetto Corsa", "Assetto Corsa Competizione", "Assetto Corsa Evo", "Assetto Corsa Rally", "Automobilista 2", "Project Cars", "Project Cars 2", "Project Cars 3", "Forza Horizon 5", "Forza Horizon 6", "RaceRoom", "DiRT Rally 2.0", "rFactor 2", "Le Mans Ultimate", "WRC Generations" };
    public static bool Matches(string selected, string actual)
    {
        static string Key(string text) => new string(text.Where(char.IsLetterOrDigit).Select(char.ToLowerInvariant).ToArray());
        string key = Key(actual);
        if (selected == "Automatico") return true;
        string expected = Key(selected);
        return key == expected || (expected == "dirtrally20" && key == "dirtrally2") ||
            (expected == "raceroom" && key == "raceroomracingexperience") ||
            (expected == "automobilista2" && key == "ams2") || (expected == "projectcars" && key == "projectcars1");
    }
}
