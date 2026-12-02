namespace EcosDeLaCripta.Ritual
{
    /// <summary>Estado de esta partida; el punto de reintento dura hasta volver al menú o cerrar el juego.</summary>
    public static class RitualProgress
    {
        public static string Challenge { get; private set; }
        public static bool Claimed { get; private set; }
        public static bool WasRestored { get; private set; }
        private static bool restoreRequested;
        private static int checkpointScore, checkpointKills;

        [UnityEngine.RuntimeInitializeOnLoadMethod(UnityEngine.RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void Reset()
        {
            Challenge = null;
            Claimed = restoreRequested = WasRestored = false;
            checkpointScore = checkpointKills = 0;
        }

        public static string GetChallenge() => Challenge ?? (Challenge = RitualProtocol.NewChallenge());

        public static bool Claim(string response, int score, int kills)
        {
            if (Claimed || !RitualProtocol.Verify(GetChallenge(), response)) return false;
            Claimed = true;
            checkpointScore = score;
            checkpointKills = kills;
            return true;
        }

        public static void RequestRestore() { restoreRequested = Claimed; }

        public static bool BeginLevel(out int score, out int kills)
        {
            if (restoreRequested && Claimed)
            {
                restoreRequested = false;
                WasRestored = true;
                score = checkpointScore;
                kills = checkpointKills;
                return true;
            }
            Reset();
            score = kills = 0;
            return false;
        }
    }
}
