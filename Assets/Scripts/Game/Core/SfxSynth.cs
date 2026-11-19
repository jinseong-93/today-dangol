using System;

namespace TodayDangol.Game
{
    /// <summary>
    /// 효과음 합성 (Unity 없이 돌아가는 순수 C#): Sfx가 이걸로 AudioClip을 만들고, tools/SfxExport가 같은 코드로 WAV를 뽑아 들어 보고 잰다.
    /// 2026-11-19 Sfx.cs에서 떼어 냄 — 소리를 귀로 못 듣는 쪽(클라우드)도 끝이 뚝 끊기는지 · 크기가 들쭉날쭉한지를 숫자로 재려고.
    /// </summary>
    public static class SfxSynth
    {
        public const int Rate = 44100;

        // 장조 5음계 (도 레 미 솔 라) — 반음 수
        public static readonly int[] Penta = { 0, 2, 4, 7, 9 };

        /// <summary>다 지원하는 소리 id (내보내기·검사용). combo_N · arp_N은 콤보 음.</summary>
        public static readonly string[] Ids = { "serve", "coin", "perfect", "good", "spill", "sad", "break", "rush", "pour", "tap", "combo_0", "combo_7", "combo_24", "arp_4", "arp_14" };

        /// <summary>
        /// 소리마다 크기 목표 (소리 나는 부분의 RMS, dBFS). 2026-11-19 잰 것: '좋음'(-12)이 '완벽'(-20)보다 7dB 커서 잘했을 때 소리가 작았고,
        /// 가장 자주 나는 '탭'(-18)이 서빙만큼 컸음 → 자주 나는 것은 작게, 잘한 것은 크게, 실망은 부드럽게(벌점 느낌 없게).
        /// 콤보는 사용자가 가장 좋았다고 한 소리라 지금 크기(-15) 그대로.
        /// </summary>
        private static float TargetDb(string id) =>
            id.StartsWith("combo_") ? -15f : id.StartsWith("arp_") ? -13.5f :
            id switch { "tap" => -27f, "good" => -19f, "perfect" => -15f, "coin" => -17f, "serve" => -17f, "sad" => -22f,
                        "spill" => -19f, "break" => -20f, "rush" => -17f, "pour" => -22f, _ => -18f };

        public static float[] Make(string id)
        {
            var d = Raw(id);
            if (d == null) return null;
            if (id != "pour") Release(d, 0.008f);   // 끝이 뚝 끊기면 '딱' 소리 → 마지막 8ms를 0으로 (고리 소리는 이음새를 따로 맞춤)
            Normalize(d, TargetDb(id));
            return d;
        }

        /// <summary>소리 나는 부분(최고점의 5%를 넘는 구간)의 크기를 목표 dB로. 최고점은 0.95를 넘지 않게.</summary>
        public static void Normalize(float[] d, float db)
        {
            float peak = 0f; foreach (var v in d) peak = MathF.Max(peak, MathF.Abs(v));
            if (peak <= 0f) return;
            int a = 0, b = d.Length - 1;
            while (a < b && MathF.Abs(d[a]) <= peak * 0.05f) a++;
            while (b > a && MathF.Abs(d[b]) <= peak * 0.05f) b--;
            double sum = 0; for (int i = a; i <= b; i++) sum += (double)d[i] * d[i];
            float rms = (float)Math.Sqrt(sum / (b - a + 1));
            float g = MathF.Pow(10f, db / 20f) / rms;
            g = MathF.Min(g, 0.95f / peak);
            for (int i = 0; i < d.Length; i++) d[i] *= g;
        }

        private static void Release(float[] d, float sec)
        {
            int n = Math.Min(d.Length, (int)(Rate * sec));
            for (int i = 0; i < n; i++) d[d.Length - 1 - i] *= i / (float)n;
        }

        private static float[] Raw(string id)
        {
            float[] d = null;
            if (id.StartsWith("combo_")) d = Mallet(523.25f * Semi(int.Parse(id.Substring(6))), 0.45f);
            else if (id.StartsWith("arp_"))
            {
                int top = int.Parse(id.Substring(4));
                d = new float[(int)(Rate * 0.75f)];
                for (int k = 0; k < 4; k++)
                {
                    int i = Math.Max(0, top - 3 + k);
                    var note = Mallet(523.25f * Semi(Penta[i % 5] + 12 * (i / 5)), 0.4f);
                    Mix(d, note, (int)(Rate * 0.07f * k), 0.8f);
                }
                Mix(d, Bell(2093f, 0.5f), (int)(Rate * 0.28f), 0.35f);
            }
            else switch (id)
            {
                case "serve": d = Concat(Sweep(520f, 880f, 0.06f, 0.5f), Bell(1760f, 0.22f, 0.5f)); break;
                case "coin": d = Concat(Bell(1975f, 0.06f, 0.5f), Bell(2637f, 0.25f, 0.6f)); break;
                case "perfect": d = new float[(int)(Rate * 0.6f)]; Mix(d, Bell(1568f, 0.5f), 0, 0.6f); Mix(d, Bell(2349f, 0.5f), (int)(Rate * 0.08f), 0.5f); break;
                case "good": d = Mallet(880f, 0.2f); break;
                case "spill": d = Blub(); break;
                case "sad": d = new float[(int)(Rate * 0.55f)]; Mix(d, Soft(440f, 0.25f), 0, 0.5f); Mix(d, Soft(349.2f, 0.3f), (int)(Rate * 0.2f), 0.5f); break;
                case "break": d = Sweep(420f, 220f, 0.22f, 0.35f); break;
                case "rush": d = new float[(int)(Rate * 0.7f)]; for (int k = 0; k < 4; k++) Mix(d, Bell(k % 2 == 0 ? 1318.5f : 1568f, 0.25f), (int)(Rate * 0.11f * k), 0.45f); break;
                case "pour": d = PourLoop(); break;
                case "tap": d = Sweep(700f, 600f, 0.03f, 0.25f); break;
            }
            return d;
        }

        private static float Semi(int s) => MathF.Pow(2f, s / 12f);
        private static float Sin(float x) => MathF.Sin(x);
        private const float Pi = MathF.PI;

        /// <summary>마림바 비슷한 소리: 기본음 + 4배음(빨리 사라짐), 짧은 어택.</summary>
        private static float[] Mallet(float f, float sec)
        {
            int n = (int)(Rate * sec);
            var d = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Rate;
                float a = MathF.Min(1f, t / 0.003f);
                d[i] = a * (Sin(2f * Pi * f * t) * MathF.Exp(-t * 7f) + 0.35f * Sin(2f * Pi * f * 4f * t) * MathF.Exp(-t * 30f)) * 0.6f;
            }
            return d;
        }

        private static float[] Bell(float f, float sec, float gain = 1f)
        {
            int n = (int)(Rate * sec);
            var d = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Rate;
                float a = MathF.Min(1f, t / 0.002f);
                d[i] = gain * a * MathF.Exp(-t * 9f) * (Sin(2f * Pi * f * t) * 0.5f + Sin(2f * Pi * f * 2.76f * t) * 0.15f);
            }
            Release(d, 0.006f);   // 짧게 자른 종(코인 첫 음)이 다음 음으로 뚝 넘어가며 '딱' 소리가 났음
            return d;
        }

        private static float[] Soft(float f, float sec)
        {
            int n = (int)(Rate * sec);
            var d = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Rate;
                float env = Sin(Pi * Math.Clamp(t / sec, 0f, 1f));
                d[i] = env * (Sin(2f * Pi * f * t) * 0.4f + Sin(2f * Pi * f * 2f * t) * 0.08f);
            }
            return d;
        }

        private static float[] Sweep(float f0, float f1, float sec, float gain)
        {
            int n = (int)(Rate * sec);
            var d = new float[n];
            float ph = 0f;
            for (int i = 0; i < n; i++)
            {
                float u = i / (float)n;
                ph += 2f * Pi * (f0 + (f1 - f0) * u) / Rate;
                d[i] = gain * Sin(ph) * Sin(Pi * u);
            }
            return d;
        }

        private static float[] Blub()
        {
            int n = (int)(Rate * 0.3f);
            var d = new float[n];
            var r = new Random(3);
            float ph = 0f, lp = 0f;
            for (int i = 0; i < n; i++)
            {
                float u = i / (float)n;
                ph += 2f * Pi * (320f + (120f - 320f) * u) / Rate;
                lp += ((float)r.NextDouble() * 2f - 1f - lp) * 0.08f;
                d[i] = (Sin(ph) * 0.45f + lp * 0.5f) * (1f - u);
            }
            return d;
        }

        /// <summary>졸졸: 걸러 낸 잡음 + 낮은 사인, 0.5초 고리 (끝을 앞에 겹쳐 섞어 이음새 없이).</summary>
        private static float[] PourLoop()
        {
            int n = Rate / 2 + Rate / 20;   // 고리 0.5초 + 겹칠 50ms (0.5초에 떨림 8Hz·330Hz가 딱 맞아떨어져 겹쳐도 상쇄 안 됨)
            var d = new float[n];
            var r = new Random(5);
            float lp = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Rate;
                lp += ((float)r.NextDouble() * 2f - 1f - lp) * 0.12f;
                float wob = 0.6f + 0.4f * Sin(2f * Pi * 8f * t);
                d[i] = (lp * 0.7f + Sin(2f * Pi * 330f * t) * 0.12f) * wob;
            }
            // 고리 이음새: 예전엔 양끝을 0으로 줄여 0.5초마다 소리가 꺼졌다 켜짐(울렁거림) → 끝 50ms를 앞 50ms에 겹쳐 섞음(크기 그대로 이어짐)
            int x = Rate / 20, m = n - x;
            var o = new float[m];
            for (int i = 0; i < m; i++) o[i] = d[i];
            for (int i = 0; i < x; i++)
            {
                float u = i / (float)x;   // 앞 구간은 점점 커지고, 겹친 끝 구간은 점점 작아짐 (같은 힘 섞기)
                o[i] = d[i] * MathF.Sin(u * Pi / 2f) + d[m + i] * MathF.Cos(u * Pi / 2f);
            }
            return o;
        }

        private static float[] Concat(float[] a, float[] b)
        {
            var d = new float[a.Length + b.Length];
            a.CopyTo(d, 0); b.CopyTo(d, a.Length);
            return d;
        }

        private static void Mix(float[] dst, float[] src, int at, float gain)
        {
            for (int i = 0; i < src.Length && at + i < dst.Length; i++) dst[at + i] += src[i] * gain;
        }
    }
}
