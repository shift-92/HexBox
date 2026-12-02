using MudBlazor;
using System.Diagnostics;
using System.Text;
using System.Text.RegularExpressions;

namespace Front.Models;

public class SubnetMask : BaseMask
{
    /// <summary>
    /// Add this filter to the end of a mask to block any space, tab or newline character.
    /// </summary>
    private const string WhiteSpaceFilter = "(?!\\s)";

    protected string _regexPattern = string.Empty;

    protected Regex? _regex;

    internal static (string, string) SplitAt(string? text, int pos)
    {
        text ??= string.Empty;
        if (pos <= 0)
            return (string.Empty, text);
        if (pos >= text.Length)
            return (text, string.Empty);
        return (text[..pos], text[pos..]);
    }

    internal static (string, string, string) SplitSelection(string? text, (int, int) selection)
    {
        var start = ConsolidateCaret(text, selection.Item1);
        var end = ConsolidateCaret(text, selection.Item2);
        var (s1, rest) = SplitAt(text, start);
        var (s2, s3) = SplitAt(rest, end - start);
        return (s1, s2, s3);
    }

    /// <summary>
    /// The characters which are jumped over when adding an input character.
    /// </summary>
    /// <remarks>
    /// Defaults to <c>null</c>. For example: for a delimiter of <c>.</c>, a mask of <c>^[0-9].[0-9].[0-9]$</c>, and characters typed of <c>012</c>, the resulting text would be <c>0.1.2</c>
    /// </remarks>
    public string? DelimiterCharacters { get; protected set; }

    /// <summary>
    /// Creates a mask using a regular expression.
    /// </summary>
    /// <param name="regex">The regular expression used to validate inputs. Must begin with <c>^</c> and end with <c>$</c>.</param>
    /// <param name="mask">The structure of the accepted input. When <c>null</c>, the regular expression is used for the mask.</param>
    /// <remarks>
    /// The regular expression must be able to match partial inputs, must begin with <c>^</c>, and must end with <c>$</c> to work properly (e.g. <c>^[0-9]+$</c>).<br />
    /// Consider using <see cref="BlockMask"/> to generate the regular expression automatically.
    /// </remarks>
    public SubnetMask(string regex, string? mask = null)
    {
        _regexPattern = regex ?? throw new ArgumentNullException(nameof(regex));
        Mask = mask ?? regex;
    }

    /// <summary>
    /// Protected constructor for derived classes that will set the regex pattern later.
    /// </summary>
    protected SubnetMask()
    {
    }

    /// <inheritdoc />
    protected override void InitInternals()
    {
        base.InitInternals();
        DelimiterCharacters ??= string.Empty;
        SetDelimiters(DelimiterCharacters);
        InitRegex();
    }

    /// <summary>
    /// Initializes the regular expression.
    /// </summary>
    protected virtual void InitRegex()
    {
        _regex = new Regex(_regexPattern);
    }

    /// <inheritdoc />
    public override void Insert(string? input)
    {
        Init();
        DeleteSelection(align: false);
        var text = Text ?? string.Empty;
        var pos = ConsolidateCaret(text, CaretPos);
        var (beforeText, afterText) = SplitAt(text, pos);
        var alignedInput = AlignAgainstMask(beforeText + input);
        CaretPos = alignedInput.Length;
        UpdateText(AlignAgainstMask(alignedInput + afterText));
    }

    /// <inheritdoc />
    protected override void DeleteSelection(bool align)
    {
        ConsolidateSelection();
        if (Selection == null)
            return;
        var sel = Selection.Value;
        var (s1, _, s3) = SplitSelection(Text, sel);
        Selection = null;
        CaretPos = sel.Item1;
        if (!align)
            UpdateText(s1 + s3);
        else
            UpdateText(AlignAgainstMask(s1 + s3));
    }

    /// <inheritdoc />
    public override void Delete()
    {
        Init();
        if (Selection != null)
        {
            DeleteSelection(align: true);
            return;
        }
        var text = Text ?? string.Empty;
        var pos = ConsolidateCaret(text, CaretPos);
        if (pos >= text.Length)
            return;
        var (beforeText, afterText) = SplitAt(text, pos);
        // delete as many delimiters as there are plus one char
        var restText = new string([.. afterText.SkipWhile(IsDelimiter).Skip(1)]);
        UpdateText(AlignAgainstMask(beforeText + restText));
        var numDeleted = afterText.Length - restText.Length;
        if (numDeleted > 1)
        {
            // since we just auto-deleted delimiters which were re-created by AlignAgainstMask we can just as well
            // adjust the cursor position to after the delimiters
            CaretPos += numDeleted - 1;
        }
    }

    /// <inheritdoc />
    public override void Backspace()
    {
        Init();
        if (Selection != null)
        {
            DeleteSelection(align: true);
            return;
        }
        var text = Text ?? string.Empty;
        var pos = ConsolidateCaret(text, CaretPos);
        if (pos == 0)
            return;
        var (beforeText, afterText) = SplitAt(text, pos);
        // backspace as many delimiters as there are plus one char
        var restText = new string([.. beforeText.Reverse().SkipWhile(IsDelimiter).Skip(1).Reverse()]);
        var numDeleted = beforeText.Length - restText.Length;
        CaretPos -= numDeleted;
        UpdateText(AlignAgainstMask(restText + afterText));
    }

    /// <summary>
    /// Applies an input to the mask.
    /// </summary>
    /// <param name="text">The text to apply to the mask.</param>
    /// <returns>The text input with any delimiters and placeholders applied.</returns>
    protected virtual string AlignAgainstMask(string text)
    {
        Debug.Assert(_regex is not null);

        if (string.IsNullOrEmpty(text))
            return string.Empty;

        var sb = new StringBuilder();

        foreach (var textChar in text)
        {
            // Build current accumulated text once per character to avoid repeated StringBuilder.ToString() calls
            var current = sb.ToString();
            var testWithChar = current + textChar;

            if (_regex.IsMatch(testWithChar))
            {
                sb.Append(textChar);
            }
            // try to skip over a delimiter (input of values only i.e. 31122021 => 31.12.2021)
            else if (!string.IsNullOrEmpty(DelimiterCharacters))
            {
                // Find first delimiter that makes the pattern match
                var matchingDelimiter = DelimiterCharacters.FirstOrDefault(delimiter =>
                    _regex.IsMatch(current + delimiter + textChar));

                if (matchingDelimiter != default(char))
                {
                    sb.Append(matchingDelimiter).Append(textChar);
                }
            }
        }

        return sb.ToString();
    }

    /// <inheritdoc />
    public override void UpdateFrom(IMask? other)
    {
        base.UpdateFrom(other);
        if (other is RegexMask regexMask)
        {
            if (DelimiterCharacters != regexMask.DelimiterCharacters)
            {
                DelimiterCharacters = regexMask.DelimiterCharacters;
                ForceReinitialize();
            }
        }
        Refresh();
    }

    public static SubnetMask Subnet(char maskChar = '0')
    {
        const string Octet = "25[0-5]|2[0-4][0-9]|[0-1]?[0-9]{0,2}";

        var ipv4 = $"(?:{Octet})(?:\\.(?:{Octet})){{0,3}}";
        var delimiters = ".";
        var octetMask = new string(maskChar, 3);
        var mask = string.Join(delimiters, Enumerable.Repeat(octetMask, 4));

        const string Prefix = "(?:/(?:[0-9]|[12][0-9]|3[012])?)?";
        ipv4 = $"{ipv4}{Prefix}";
        mask = $"{mask}/{new string(maskChar, 2)}";
        delimiters += "/";

        var regex = $"^{ipv4}{WhiteSpaceFilter}$";
        var regexMask = new SubnetMask(regex, mask) { DelimiterCharacters = delimiters };
        return regexMask;
    }

    internal static bool IsIpv4Network(string value)
    {
        // Back сохраняет границы IPv4 и приводит диапазон к одной сети CIDR.
        var addressEnd = value.IndexOfAny(['/', '-', '–', ' ']);
        var address = addressEnd < 0 ? value : value[..addressEnd];
        if (!Common.Regexes.IPv4().IsMatch(address) || !NetTools.IPAddressRange.TryParse(value, out var range) ||
            range.Begin.AddressFamily != System.Net.Sockets.AddressFamily.InterNetwork) return false;
        try { range.GetPrefixLength(); return true; }
        catch (FormatException) { return false; }
    }
}
