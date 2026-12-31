using System.Globalization;
using System.Net;
using System.Text;

namespace MainCore.Shared;

public static class Parsers
{
    public static ILocator GetHeroAvatar(this IPage page)
    {
        return page.Locator("#topBarHero #heroImageButton");
    }

    public static ILocator GetFieldLocator(this IPage page, BuildingEnums buildingType)
    {
        var node = page.Locator($".village1 a.gid{(int)buildingType}");
        return node;
    }

    public static ILocator GetFieldLocator(this IPage page, BuildingEnums buildingType, int location)
    {
        var node = page.Locator($".village1 a.buildingSlot{location}.gid{(int)buildingType}");
        return node;
    }

    public static ILocator GetBuildingLocator(this IPage page, BuildingEnums buildingType, int location)
    {
        var node = page.Locator($".village2 div.buildingSlot.g{(int)buildingType}.aid{location}");
        return node;
    }

    public static ILocator GetDorf(this IPage page, int dorf)
    {
        var node = page.Locator($".village{dorf}").First;
        return node;
    }

    public static ILocator GetDorf(this IPage page, BuildingEnums buildingType)
    {
        if (buildingType.IsResourceField())
        {
            return page.GetDorf(1);
        }
        return page.GetDorf(2);
    }

    public static ILocator GetButton(this IPage page, int key)
    {
        var button = page.Locator($"#navigation a[accesskey='{key}']");
        return button;
    }

    public static ILocator GetServerTime(this IPage page)
    {
        var serverTime = page.Locator("#servertime");
        return serverTime;
    }

    public static bool TryParseLong(this string? value, out long result)
    {
        result = default;
        // the game wraps numbers in invisible direction marks (for example U+202D), they carry no value
        var text = string.Concat((WebUtility.HtmlDecode(value) ?? "").Where(x => !IsInvisible(x))).Trim();
        if (text.Length == 0) return false;

        if (text.StartsWith('(') && text.EndsWith(')'))
        {
            text = text[1..^1].Trim();
        }
        if (text.Length == 0) return false;

        var digits = new StringBuilder(text.Length);
        var index = 0;
        if (IsMinus(text[0]) || text[0] == '+')
        {
            digits.Append(IsMinus(text[0]) ? '-' : '+');
            index++;
        }

        var groupLength = 0;
        var hasSeparator = false;
        for (; index < text.Length; index++)
        {
            var character = text[index];
            if (character is >= '0' and <= '9')
            {
                digits.Append(character);
                groupLength++;
                continue;
            }

            if (character is ',' or '.' or '\'' or '’' || char.IsWhiteSpace(character))
            {
                if (groupLength == 0 || (hasSeparator ? groupLength != 3 : groupLength > 3)) return false;
                hasSeparator = true;
                groupLength = 0;
                continue;
            }

            // skipping an unknown character would turn "10-20" into 1020
            return false;
        }

        if (groupLength == 0 || (hasSeparator && groupLength != 3)) return false;
        return long.TryParse(digits.ToString(), NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out result);
    }

    private static bool IsInvisible(char character) => char.GetUnicodeCategory(character) == UnicodeCategory.Format;

    private static bool IsMinus(char character) => character is '-' or '\u2212' or '\uFE63' or '\uFF0D';

    public static bool TryParseInt(this string? value, out int result)
    {
        result = default;
        if (!value.TryParseLong(out var number) || number < int.MinValue || number > int.MaxValue) return false;
        result = (int)number;
        return true;
    }
}