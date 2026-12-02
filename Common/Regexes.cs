using System.Text.RegularExpressions;

namespace Common;

public partial class Regexes
{
    [GeneratedRegex(@"\$\(\w+\)\$", RegexOptions.Compiled)]
    public static partial Regex GetParametersEventTemplates();

    [GeneratedRegex(@"\$\[(.*?)\]", RegexOptions.Compiled)]
    public static partial Regex GetArrayParametersEventTemplates();

    [GeneratedRegex(@"\p{IsCyrillic}", RegexOptions.Compiled)]
    public static partial Regex IsCyrillic();

    [GeneratedRegex(@"^[a-zA-Z]+$")]
    public static partial Regex IsLatin();

    [GeneratedRegex(@"^(?![0-9]+$)[a-zA-Z0-9](?!.*\.{2})(?!.*\.$)[a-zA-Z0-9\-_.]*$")]
    public static partial Regex IsHostName();

    [GeneratedRegex(@"\A[0-9]{1,3}(\.[0-9]{1,3}){3}\z")]
    public static partial Regex IPv4();

    [GeneratedRegex(@"^[a-zA-Z0-9\.\-_\\*]+$")]
    public static partial Regex IsNetworkName();
}
