using System.Collections.Generic;
using UnityEngine;

namespace TodayDangol.Game
{
    /// <summary>
    /// 임시 효과음 (2026-11-09 v6 1분 확인판): 파일 없이 코드로 합성. 서빙 · 콤보(한 음씩 올라감) · 완벽 · 넘침 · 실망 · 몰림 · 잔 차오르는 소리.
    /// 사용자가 가장 좋았다고 한 '콤보 소리'라 콤보 음은 마림바처럼 맑게(사인 + 4배음, 빨리 줄어듦), 장조 5음계로 올라감.
    /// 무료 효과음 파일로 바꿀 때는 Clip()만 Resources 로드로 바꾸면 됨.
    /// </summary>
    public class Sfx
    {
        private const int Rate = 44100;
        private static Sfx _instance;
        /// <summary>Play를 다시 눌러도 안전하게: 이 프로젝트는 도메인 리로드를 꺼 둬서(EditorSettings) static이 남지만 GameObject는 지워짐 (2026-11-09 코드 검토).</summary>
        public static Sfx I => _instance != null && _instance._one != null ? _instance : (_instance = new Sfx());

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatic() => _instance = null;

        private readonly AudioSource _one, _loop;
        private readonly Dictionary<string, AudioClip> _clips = new Dictionary<string, AudioClip>();
        public float Volume = 0.6f;

        // 장조 5음계 (도 레 미 솔 라) — 반음 수
        private static readonly int[] Penta = { 0, 2, 4, 7, 9 };

        private Sfx()
        {
            var go = new GameObject("Sfx");
            Object.DontDestroyOnLoad(go);
            _one = go.AddComponent<AudioSource>();
            _one.playOnAwake = false;
            _loop = go.AddComponent<AudioSource>();
            _loop.playOnAwake = false;
            _loop.loop = true;
        }

        public void Play(string id, float vol = 1f)
        {
            var c = Clip(id);
            if (c != null) _one.PlayOneShot(c, Volume * vol);
        }

        /// <summary>콤보 n번째 음: 도(C5)부터 5음계로 한 칸씩, 15콤보(3옥타브)에서 멈춤.</summary>
        public void Combo(int n)
        {
            int i = Mathf.Clamp(n - 1, 0, 14);
            int semi = Penta[i % 5] + 12 * (i / 5);
            Play("combo_" + semi, 0.9f);
        }

        /// <summary>5·10·20콤보: 위로 쭉 올라가는 짧은 아르페지오.</summary>
        public void ComboBig(int n)
        {
            int top = Mathf.Clamp(n - 1, 4, 14);
            Play("arp_" + top, 0.9f);
        }

        /// <summary>잔 차오르는 소리: 누르는 동안 켜고, 찰수록 음이 높아짐 (선 맞추기 단서).</summary>
        public void Pour(bool on, float fill)
        {
            if (!on) { if (_loop.isPlaying) _loop.Stop(); return; }
            if (_loop.clip == null) _loop.clip = Clip("pour");
            _loop.volume = Volume * 0.45f;
            _loop.pitch = 0.75f + fill * 0.8f;
            if (!_loop.isPlaying) _loop.Play();
        }

        private AudioClip Clip(string id)
        {
            if (_clips.TryGetValue(id, out var c)) return c;
            float[] d = null;
            if (id.StartsWith("combo_")) d = Mallet(523.25f * Semi(int.Parse(id.Substring(6))), 0.45f);
            else if (id.StartsWith("arp_"))
            {
                int top = int.Parse(id.Substring(4));
                d = new float[(int)(Rate * 0.75f)];
                for (int k = 0; k < 4; k++)
                {
                    int i = Mathf.Max(0, top - 3 + k);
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
            if (d == null) return null;
            c = AudioClip.Create("sfx_" + id, d.Length, 1, Rate, false);
            c.SetData(d, 0);
            _clips[id] = c;
            return c;
        }

        private static float Semi(int s) => Mathf.Pow(2f, s / 12f);

        /// <summary>마림바 비슷한 소리: 기본음 + 4배음(빨리 사라짐), 짧은 어택.</summary>
        private static float[] Mallet(float f, float sec)
        {
            int n = (int)(Rate * sec);
            var d = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Rate;
                float a = Mathf.Min(1f, t / 0.003f);
                d[i] = a * (Mathf.Sin(2f * Mathf.PI * f * t) * Mathf.Exp(-t * 7f) + 0.35f * Mathf.Sin(2f * Mathf.PI * f * 4f * t) * Mathf.Exp(-t * 30f)) * 0.6f;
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
                float a = Mathf.Min(1f, t / 0.002f);
                d[i] = gain * a * Mathf.Exp(-t * 9f) * (Mathf.Sin(2f * Mathf.PI * f * t) * 0.5f + Mathf.Sin(2f * Mathf.PI * f * 2.76f * t) * 0.15f);
            }
            return d;
        }

        private static float[] Soft(float f, float sec)
        {
            int n = (int)(Rate * sec);
            var d = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Rate;
                float env = Mathf.Sin(Mathf.PI * Mathf.Clamp01(t / sec));
                d[i] = env * (Mathf.Sin(2f * Mathf.PI * f * t) * 0.4f + Mathf.Sin(2f * Mathf.PI * f * 2f * t) * 0.08f);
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
                ph += 2f * Mathf.PI * Mathf.Lerp(f0, f1, u) / Rate;
                d[i] = gain * Mathf.Sin(ph) * Mathf.Sin(Mathf.PI * u);
            }
            return d;
        }

        private static float[] Blub()
        {
            int n = (int)(Rate * 0.3f);
            var d = new float[n];
            var r = new System.Random(3);
            float ph = 0f, lp = 0f;
            for (int i = 0; i < n; i++)
            {
                float u = i / (float)n;
                ph += 2f * Mathf.PI * Mathf.Lerp(320f, 120f, u) / Rate;
                lp += ((float)r.NextDouble() * 2f - 1f - lp) * 0.08f;
                d[i] = (Mathf.Sin(ph) * 0.45f + lp * 0.5f) * (1f - u);
            }
            return d;
        }

        /// <summary>졸졸: 걸러 낸 잡음 + 낮은 사인, 0.5초 고리 (앞뒤 이어지게 양끝을 맞춤).</summary>
        private static float[] PourLoop()
        {
            int n = Rate / 2;
            var d = new float[n];
            var r = new System.Random(5);
            float lp = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Rate;
                lp += ((float)r.NextDouble() * 2f - 1f - lp) * 0.12f;
                float wob = 0.6f + 0.4f * Mathf.Sin(2f * Mathf.PI * 8f * t);
                d[i] = (lp * 0.7f + Mathf.Sin(2f * Mathf.PI * 330f * t) * 0.12f) * wob;
            }
            int fade = Rate / 50;
            for (int i = 0; i < fade; i++) { float a = i / (float)fade; d[i] *= a; d[n - 1 - i] *= a; }
            return d;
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
