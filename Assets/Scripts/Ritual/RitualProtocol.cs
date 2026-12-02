using System;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;

namespace EcosDeLaCripta.Ritual
{
    /// <summary>Protocolo offline compartido por PC y Android. Verifica vinculación, no es DRM.</summary>
    public static class RitualProtocol
    {
        public const string Version = "ECOS-EGIDA-1";
        public static bool TryChallenge(string input, out string challenge)
        {
            challenge = Normalize(input);
            return challenge.Length == 6 && challenge[0] != '0';
        }

        public static string NewChallenge()
        {
            byte[] bytes = new byte[4];
            using (var random = RandomNumberGenerator.Create()) random.GetBytes(bytes);
            return (100000u + BitConverter.ToUInt32(bytes, 0) % 900000u).ToString(CultureInfo.InvariantCulture);
        }

        public static string Reward(string challenge)
        {
            if (!TryChallenge(challenge, out string normalized)) throw new ArgumentException("Desafío inválido");
            byte[] digest;
            using (var hash = SHA256.Create()) digest = hash.ComputeHash(Encoding.UTF8.GetBytes(Version + ":" + normalized));
            uint value = ((uint)digest[0] << 24) | ((uint)digest[1] << 16) | ((uint)digest[2] << 8) | digest[3];
            return (value % 100000000u).ToString("D8", CultureInfo.InvariantCulture);
        }

        public static bool Verify(string challenge, string response) =>
            TryChallenge(challenge, out string normalized) && Normalize(response).Length == 8 && Reward(normalized) == Normalize(response);

        public static int[] Sequence(string challenge)
        {
            string reward = Reward(challenge);
            int first = (reward[0] - '0') % 3;
            int second = (first + 1 + (reward[1] - '0') % 2) % 3;
            return new[] { first, second, 3 - first - second };
        }

        public static string FormatReward(string code) => code.Substring(0, 4) + "-" + code.Substring(4);

        private static string Normalize(string value)
        {
            var text = new StringBuilder();
            foreach (char c in value ?? "")
            {
                if (c >= '0' && c <= '9') text.Append(c);
                else if (c != '-' && !char.IsWhiteSpace(c)) return "";
            }
            return text.ToString();
        }
    }
}
