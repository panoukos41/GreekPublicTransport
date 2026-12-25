using GPT.Features.Bus;

namespace GPT.UI.Features.Bus;

/// <summary>
/// Finds master lines by number or name, in the order a passenger expects.
/// </summary>
internal static class MasterLineFilter
{
    public static MasterLine[] Filter(MasterLine[] masters, string? search)
    {
        var filtered = string.IsNullOrWhiteSpace(search)
            ? masters
            : masters.Where(master =>
                master.Name.Contains(search, StringComparison.CurrentCultureIgnoreCase) ||
                master.Description.ToString().Contains(search, StringComparison.CurrentCultureIgnoreCase));

        // Numbers first in numeric order (21 before 100), then names like Α8 or ΤΟΠΑΧΑΡΝ.
        return filtered
            .OrderBy(static master => LeadingNumber(master.Name))
            .ThenBy(static master => master.Name, StringComparer.CurrentCulture)
            .ToArray();
    }

    private static int LeadingNumber(string name)
    {
        var digits = name.TakeWhile(char.IsAsciiDigit).Count();
        return digits > 0 && int.TryParse(name.AsSpan(0, digits), out var number) ? number : int.MaxValue;
    }
}
