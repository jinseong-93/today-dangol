using System;
using System.IO;
using System.Linq;
using TodayDangol.Game;

// 효과음 WAV 내보내기 + 숫자 검사: 최고점(넘으면 찢어짐) · 크기(RMS dBFS) · 끝 크기(크면 '딱' 끊김) · 시작 크기 · 고리 이음새(pour).
string dir = args.Length > 0 ? args[0] : "docs/design/drafts/sfx";
Directory.CreateDirectory(dir);
Console.WriteLine($"{"id",-10} {"길이",6} {"최고점",6} {"크기dB",7} {"시작",6} {"끝",6} {"이음새",6}");
foreach (var id in SfxSynth.Ids)
{
    var d = SfxSynth.Make(id);
    float peak = d.Max(MathF.Abs);
    double rms = Math.Sqrt(d.Average(v => (double)v * v));
    // 소리가 있는 부분만의 크기 (앞뒤 조용한 곳 빼고): 최고점의 5%를 넘는 구간
    int a = Array.FindIndex(d, v => MathF.Abs(v) > peak * 0.05f), b = Array.FindLastIndex(d, v => MathF.Abs(v) > peak * 0.05f);
    double rmsOn = Math.Sqrt(d.Skip(a).Take(b - a + 1).Average(v => (double)v * v));
    float start = MathF.Abs(d[0]), end = d.Skip(d.Length - 44).Max(MathF.Abs);   // 마지막 1ms
    float seam = MathF.Abs(d[^1] - d[0]);
    if (id == "pour")
    {   // 고리 소리: 이음새(끝 10ms + 처음 10ms) 크기 ÷ 전체 크기 — 0에 가까우면 고리마다 소리가 꺼짐(울렁거림)
        int w = SfxSynth.Rate / 100; var around = d.Skip(d.Length - w).Concat(d.Take(w)).ToArray();
        double all = Math.Sqrt(d.Average(v => (double)v * v)), at = Math.Sqrt(around.Average(v => (double)v * v));
        Console.WriteLine($"  pour 이음새 크기 / 전체 크기 = {at / all:0.00} (1 근처면 이어짐)");
    }
    Console.WriteLine($"{id,-10} {d.Length / (float)SfxSynth.Rate,5:0.00}s {peak,6:0.000} {20 * Math.Log10(rmsOn),7:0.0} {start,6:0.000} {end,6:0.000} {seam,6:0.000}");
    WriteWav(Path.Combine(dir, id + ".wav"), d);
}

static void WriteWav(string path, float[] d)
{
    using var w = new BinaryWriter(File.Create(path));
    int n = d.Length;
    w.Write("RIFF"u8.ToArray()); w.Write(36 + n * 2); w.Write("WAVE"u8.ToArray());
    w.Write("fmt "u8.ToArray()); w.Write(16); w.Write((short)1); w.Write((short)1); w.Write(SfxSynth.Rate); w.Write(SfxSynth.Rate * 2); w.Write((short)2); w.Write((short)16);
    w.Write("data"u8.ToArray()); w.Write(n * 2);
    foreach (var v in d) w.Write((short)Math.Clamp((int)(v * 32767f), -32768, 32767));
}
