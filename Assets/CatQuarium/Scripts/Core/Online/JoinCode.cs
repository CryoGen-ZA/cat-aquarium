using System;
using System.Text;

namespace CatQuarium.Core.Online
{
    /// <summary>
    /// The short code that names an online game. It is the EOS lobby's id, and Steam passes it to friends in the
    /// connect string of rich presence and invites.
    /// </summary>
    public static class JoinCode
    {
        public const int Length = 6;

        /// Steam's launch option and rich presence key for a game to join.
        public const string ConnectOption = "+connect_lobby";

        // No I, L, O, 0 or 1, which are easy to misread.
        private const string Alphabet = "ABCDEFGHJKMNPQRSTUVWXYZ23456789";

        /// A new random code.
        public static string Generate(Random random)
        {
            char[] code = new char[Length];
            for (int i = 0; i < Length; i++)
            {
                code[i] = Alphabet[random.Next(Alphabet.Length)];
            }

            return new string(code);
        }

        /// <summary>
        /// Reads a code as a player typed it: any case, with spaces or dashes. False if it cannot be a code.
        /// </summary>
        public static bool TryNormalise(string typed, out string code)
        {
            code = null;
            if (string.IsNullOrEmpty(typed)) return false;

            StringBuilder letters = new StringBuilder(Length);
            foreach (char each in typed)
            {
                if (char.IsWhiteSpace(each) || each == '-') continue;

                char upper = char.ToUpperInvariant(each);
                if (Alphabet.IndexOf(upper) < 0 || letters.Length == Length) return false;

                letters.Append(upper);
            }

            if (letters.Length != Length) return false;

            code = letters.ToString();
            return true;
        }

        /// The connect string Steam hands to a friend who joins.
        public static string ToConnectString(string code)
        {
            return $"{ConnectOption} {code}";
        }

        /// <summary>
        /// Finds a code after <see cref="ConnectOption"/> in a connect string or in the launch arguments.
        /// </summary>
        public static bool TryParseConnect(string[] arguments, out string code)
        {
            code = null;
            if (arguments == null) return false;

            for (int i = 0; i < arguments.Length - 1; i++)
            {
                if (string.Equals(arguments[i], ConnectOption, StringComparison.OrdinalIgnoreCase))
                {
                    return TryNormalise(arguments[i + 1], out code);
                }
            }

            return false;
        }

        /// <inheritdoc cref="TryParseConnect(string[], out string)"/>
        public static bool TryParseConnect(string connect, out string code)
        {
            code = null;
            return !string.IsNullOrEmpty(connect)
                && TryParseConnect(connect.Split((char[])null, StringSplitOptions.RemoveEmptyEntries), out code);
        }
    }
}
