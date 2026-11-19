using System.Collections.Generic;
using UnityEngine;

namespace TodayDangol.Game
{
    /// <summary>
    /// 임시 효과음 (2026-11-09 v6 1분 확인판): 파일 없이 코드로 합성. 서빙 · 콤보(한 음씩 올라감) · 완벽 · 넘침 · 실망 · 몰림 · 잔 차오르는 소리.
    /// 사용자가 가장 좋았다고 한 '콤보 소리'라 콤보 음은 마림바처럼 맑게(사인 + 4배음, 빨리 줄어듦), 장조 5음계로 올라감.
    /// 무료 효과음 파일로 바꿀 때는 Clip()만 Resources 로드로 바꾸면 됨.
    /// 2026-11-19: 합성은 SfxSynth로 뗌 + 소리마다 크기 맞춤 · 끝 '딱' 소리 없앰 · 잔 소리 이음새 (tools/SfxExport로 WAV·숫자 확인).
    /// </summary>
    public class Sfx
    {
        private static Sfx _instance;
        /// <summary>Play를 다시 눌러도 안전하게: 이 프로젝트는 도메인 리로드를 꺼 둬서(EditorSettings) static이 남지만 GameObject는 지워짐 (2026-11-09 코드 검토).</summary>
        public static Sfx I => _instance != null && _instance._one != null ? _instance : (_instance = new Sfx());

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatic() => _instance = null;

        private readonly AudioSource _one, _loop;
        private readonly Dictionary<string, AudioClip> _clips = new Dictionary<string, AudioClip>();
        public float Volume = 0.6f;

        private static int[] Penta => SfxSynth.Penta;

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
            var d = SfxSynth.Make(id);   // 합성은 SfxSynth (Unity 없이 tools/SfxExport로 WAV를 뽑아 듣고 잼)
            if (d == null) return null;
            c = AudioClip.Create("sfx_" + id, d.Length, 1, SfxSynth.Rate, false);
            c.SetData(d, 0);
            _clips[id] = c;
            return c;
        }
    }
}
