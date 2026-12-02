using System.Globalization;

namespace Common.Models.Rule;

public static class RuleRanges
{
    public static (int? Start, int? End) Ports(EnumPortType protocol, int? start, int? end)
    {
        if (protocol == EnumPortType.ICMP || start is null) return (null, null);
        if (start == end) return (start, null);
        return start > end ? (end, start) : (start, end);
    }

    public static bool AddressesReversed(string? start, string? end) => AddressValue(start) > AddressValue(end);

    private static uint? AddressValue(string? address)
    {
        if (address?.Split('.') is not { Length: 4 } octets) return null;
        uint value = 0;
        foreach (var octet in octets)
        {
            if (octet.Length > 3 || !byte.TryParse(octet, NumberStyles.None, CultureInfo.InvariantCulture, out var number)) return null;
            value = (value << 8) | number;
        }
        return value;
    }
}
