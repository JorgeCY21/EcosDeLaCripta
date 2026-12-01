using System;

namespace EcosDeLaCripta.Ritual
{
    /// <summary>Máquina de estados del ritual, independiente de la cámara para poder verificarla.</summary>
    public sealed class RitualPuzzle
    {
        public string Challenge { get; private set; }
        public bool Linked { get; private set; }
        public bool Tracking { get; set; }
        public bool Solved { get; private set; }
        public int Progress { get; private set; }
        public float RevealTime { get; private set; }
        public float ErrorTime { get; private set; }
        public int[] Sequence { get; private set; }
        public bool Ready => Linked && Tracking && !Solved && RevealTime >= 4.5f && ErrorTime <= 0f;
        public string RewardCode => Solved ? RitualProtocol.Reward(Challenge) : "";

        public bool Begin(string input)
        {
            if (!RitualProtocol.TryChallenge(input, out string challenge)) return false;
            Challenge = challenge;
            Sequence = RitualProtocol.Sequence(challenge);
            Linked = true;
            Solved = false;
            Progress = 0;
            RevealTime = ErrorTime = 0;
            return true;
        }

        public void Tick(float dt)
        {
            if (!Linked || !Tracking || Solved || dt <= 0 || float.IsNaN(dt) || float.IsInfinity(dt)) return;
            if (ErrorTime > 0) ErrorTime = Math.Max(0, ErrorTime - dt);
            else RevealTime += dt;
        }

        public bool Select(int rune)
        {
            if (!Ready || rune < 0 || rune > 2) return false;
            if (rune != Sequence[Progress])
            {
                Progress = 0;
                RevealTime = 0;
                ErrorTime = 1.3f;
                return false;
            }
            Progress++;
            Solved = Progress == 3;
            return true;
        }

        public void Reset()
        {
            Linked = Solved = false;
            Progress = 0;
            RevealTime = ErrorTime = 0;
        }
    }
}
