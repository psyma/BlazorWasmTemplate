using System.Globalization;

namespace BlazorWasmTemplate.Logging;

public static class LogPathProvider
{
    public static string GetTodayLogDirectory()
    {
        var now = DateTime.Now;

        var monthFolder = now.ToString("MMMM yyyy", CultureInfo.InvariantCulture);
        var dayFolder = now.ToString("MMMM d, yyyy", CultureInfo.InvariantCulture);

        return Path.Combine(AppContext.BaseDirectory, "logs", monthFolder, dayFolder);
    }
}