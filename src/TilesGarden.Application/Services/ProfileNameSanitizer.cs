#nullable enable

using System.Text;
using TilesGarden.Domain.Entities;

namespace TilesGarden.Application.Services;

/// <summary>Sanitizes user profile names against control chars, BBCode injection, and overflow.</summary>
public static class ProfileNameSanitizer
{
    public static string Sanitize(string? rawName)
    {
        if (string.IsNullOrWhiteSpace(rawName))
            return string.Empty;

        StringBuilder sb = new(PlayerProfile.MaxNameLength);
        bool lastWasSpace = true;

        foreach (char ch in rawName)
        {
            if (char.IsControl(ch) || ch is '[' or ']' or '<' or '>' or '\'' or '"' or ';')
                continue;

            if (char.IsWhiteSpace(ch))
            {
                if (!lastWasSpace && sb.Length < PlayerProfile.MaxNameLength)
                {
                    sb.Append(' ');
                    lastWasSpace = true;
                }
                continue;
            }

            if (sb.Length >= PlayerProfile.MaxNameLength)
                break;

            sb.Append(ch);
            lastWasSpace = false;
        }

        return sb.ToString().Trim();
    }
}
