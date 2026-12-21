using System;
using System.Text;

namespace SbgRulePresets
{
    /// <summary>Normalizes optional player-facing names for saved presets.</summary>
    public static class PresetNames
    {
        public const int MaxLength = 24;

        /// <summary>
        /// Keeps the ASCII letters, digits, spaces, and punctuation the game's Gabarito font and
        /// our plain-text status area can display reliably. Names may be empty (unnamed).
        /// </summary>
        public static string Normalize(string value)
        {
            if (string.IsNullOrEmpty(value))
            {
                return string.Empty;
            }

            var builder = new StringBuilder(Math.Min(value.Length, MaxLength));
            var pendingSpace = false;
            for (var i = 0; i < value.Length; i++)
            {
                var character = value[i];
                if (character == '\r' || character == '\n' || char.IsWhiteSpace(character) || char.IsControl(character))
                {
                    if (builder.Length > 0)
                    {
                        pendingSpace = true;
                    }

                    continue;
                }

                if (!IsAllowed(character))
                {
                    continue;
                }

                if (pendingSpace)
                {
                    if (builder.Length >= MaxLength)
                    {
                        break;
                    }

                    builder.Append(' ');
                    pendingSpace = false;
                }

                if (builder.Length >= MaxLength)
                {
                    break;
                }

                builder.Append(character);
            }

            return builder.ToString().TrimEnd(' ');
        }

        private static bool IsAllowed(char character)
        {
            if (character > 0x7F)
            {
                return false;
            }

            if ((character >= 'a' && character <= 'z') || (character >= 'A' && character <= 'Z') ||
                (character >= '0' && character <= '9'))
            {
                return true;
            }

            switch (character)
            {
                case ' ':
                case '-':
                case '_':
                case '\'':
                case '&':
                case '.':
                case '!':
                case '?':
                case '+':
                    return true;
                default:
                    return false;
            }
        }
    }
}
