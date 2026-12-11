using System.Globalization;
using System.Text;
using static System.Globalization.NumberStyles;

namespace ScaleDashboardDemo.Telemetry;

public sealed record RecordHeader(long Boot, long Sequence, DateTime DeviceAtUtc, string Kind);

public sealed record CarSummary(DateTime StartAtUtc, int Groups, int GroupsA, int GroupsB, int People, decimal Kg,
    decimal PercentUsed, int ManualNet, int Undos, int Lost, int Discarded, decimal MaxKg, int MaxPeople, bool Partial);

public sealed record StatisticsFrame(RecordHeader? Header, string Outcome, CarSummary? Trip = null,
    string? SettingsVersion = null, int? ActiveScales = null)
{
    private static readonly CultureInfo Culture = CultureInfo.InvariantCulture;

    public static StatisticsFrame Parse(byte[] raw)
    {
        if (raw.Length < 3 || raw[^2] != 13 || raw[^1] != 10)
            return new(null, "Malformed");
        var ascii = raw.AsSpan(0, raw.Length - 2);
        foreach (var value in ascii)
        {
            if (value is < 32 or > 126)
                return new(null, "Malformed");
        }

        var fields = Encoding.ASCII.GetString(ascii).Split(',');
        if (fields.Length < 4 || fields[0].Length is 0 or > 32 ||
            !long.TryParse(fields[1], None, Culture, out var sequence) || sequence <= 0 ||
            !long.TryParse(fields[2], None, Culture, out var boot) || !TryTime(fields[3], out var timestamp))
            return new(null, "Malformed");

        var header = new RecordHeader(boot, sequence, timestamp, fields[0]);
        if (header.Kind is not ("S" or "T"))
            return new(header, "UnknownType");
        var required = header.Kind == "S" ? 7 : 19;
        if (fields.Length < required || fields[4] != "0" || fields.Take(required).Any(string.IsNullOrEmpty))
            return new(header, "Malformed");

        if (header.Kind == "S")
            return fields[6] is "1" or "2" && fields[5].Length <= 256
                ? new(header, "Startup", SettingsVersion: fields[5], ActiveScales: fields[6][0] - '0')
                : new(header, "Malformed");

        if (!TryTime(fields[5], out var start) || start > timestamp ||
            !TryCount(fields[6], out var groups) || !TryCount(fields[7], out var groupsA) ||
            !TryCount(fields[8], out var groupsB) ||
            !int.TryParse(fields[9], AllowLeadingSign, Culture, out var people) ||
            !TryDecimal(fields[10], out var kg) || !TryDecimal(fields[11], out var percent) ||
            fields[12][0] is not ('+' or '-') ||
            !int.TryParse(fields[12], AllowLeadingSign, Culture, out var manual) ||
            !TryCount(fields[13], out var undos) || !TryCount(fields[14], out var lost) ||
            !TryCount(fields[15], out var discarded) ||
            !TryDecimal(fields[16], out var maxKg) || maxKg <= 0 ||
            !TryCount(fields[17], out var maxPeople) || maxPeople == 0 || fields[18] is not ("0" or "1"))
            return new(header, "Malformed");

        return new(header, "Trip", new CarSummary(start, groups, groupsA, groupsB, people,
            kg, percent, manual, undos, lost, discarded, maxKg, maxPeople, fields[18] == "1"));
    }

    private static bool TryCount(string value, out int number) => int.TryParse(value, None, Culture, out number);

    private static bool TryDecimal(string value, out decimal number)
    {
        number = 0;
        return value.Length >= 3 && value[^2] == '.' && char.IsAsciiDigit(value[^1]) &&
            decimal.TryParse(value, AllowLeadingSign | AllowDecimalPoint, Culture, out number) &&
            number is >= -999999999.9m and <= 999999999.9m;
    }

    private static bool TryTime(string value, out DateTime utc)
    {
        utc = default;
        if (!DateTime.TryParseExact(value, "yyyy-MM-dd'T'HH:mm:ss", Culture, DateTimeStyles.None, out var local) ||
            local.Year is < 2000 or > 2199)
            return false;
        utc = TelemetryOptions.UtcTime(local);
        return true;
    }
}
