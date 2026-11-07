using UnityEditor;
using UnityEngine;
using TodayDangol.Game;
using TodayDangol.Logic;

/// <summary>
/// 시뮬 둘러보기 찍기 (2026-11-07 밤): V4PlaySim 스냅샷(snap_dayN.json)을 Play에서 차례로 불러 마을·카페·꾸미기·공방을 찍음.
/// MCP 명령은 짧게 <c>TourCapture.Step(snapDir, outDir)</c>만 되풀이 — 한 번에 한 단계(상태 바꾸기 → 다음 호출에서 찍기,
/// ScreenCapture는 그 프레임 끝에 찍혀서). Play 중 창이 뒤에 있어도 프레임이 돌게 Tick 훅을 Play 들어갈 때마다 검.
/// 사용: Play 켜고 → Step(...)을 "done"이 나올 때까지 (모두 22번). 끝나면 Play를 끔. 내 저장은 Play가 끝날 때 덮어써지니 미리 백업.
/// </summary>
[InitializeOnLoad]
public static class TourCapture
{
    static TourCapture()
    {
        EditorApplication.playModeStateChanged += s =>
        {
            if (s == PlayModeStateChange.EnteredPlayMode) { Application.runInBackground = true; EditorApplication.update += Tick; }
            if (s == PlayModeStateChange.ExitingPlayMode) EditorApplication.update -= Tick;
        };
    }

    static bool _keepAlive;
    static void Tick() { if (_keepAlive && EditorApplication.isPlaying) EditorApplication.QueuePlayerLoopUpdate(); }

    static readonly int[] Days = { 1, 3, 8, 14 };
    const string Key = "TourCapture.step";

    public static string Step(string snapDir, string outDir)
    {
        if (!EditorApplication.isPlaying) { SessionState.EraseInt(Key); EditorApplication.isPlaying = true; return "start play"; }
        var c = Object.FindFirstObjectByType<GameController>();
        var g = Object.FindFirstObjectByType<GameGui>();
        if (c == null || g == null) return "no controller";
        _keepAlive = true;
        if (c.ShowOfflinePopup) c.ClaimOffline(false);
        var s = c.Session;
        int k = SessionState.GetInt(Key, 0);
        System.IO.Directory.CreateDirectory(outDir);
        string msg;
        if (k < Days.Length * 4)
        {
            int d = Days[k / 4], ph = k % 4;
            string tag = outDir + "/d" + d.ToString("00");
            if (ph == 0)
            {
                s.Load(JsonUtility.FromJson<SaveData>(System.IO.File.ReadAllText(snapDir + "/snap_day" + d + ".json")));
                for (int i = 0; i < 600; i++) s.Tick(0.1f);
                g.DebugSetTown(true);
                msg = "day" + d + " town rep=" + s.Reputation + " stage=" + s.TownStage + " visitors=" + s.TownVisitors.Count + " coins=" + s.Coins;
            }
            else if (ph == 1) { ScreenCapture.CaptureScreenshot(tag + "_town.png"); msg = "cap " + tag + "_town"; }
            else if (ph == 2)
            {
                g.DebugSetTown(false);
                for (int i = 0; i < 3; i++) s.DebugSpawnStayer();
                msg = "day" + d + " cafe atm=" + s.Atmosphere + " stayers=" + s.Stayers.Count + " inv=" + s.Inventory.Count;
            }
            else { ScreenCapture.CaptureScreenshot(tag + "_cafe.png"); msg = "cap " + tag + "_cafe"; }
        }
        else if (k == 16) { g.DebugSetDecorate(true); msg = "decorate"; }
        else if (k == 17) { ScreenCapture.CaptureScreenshot(outDir + "/d14_decorate.png"); msg = "cap decorate"; }
        else if (k == 18) { g.DebugSetDecorate(false); g.DebugSetTown(true); g.DebugTapTownWorkshop(); msg = "workshop"; }
        else if (k == 19) { ScreenCapture.CaptureScreenshot(outDir + "/d14_workshop.png"); msg = "cap workshop"; }
        else { SessionState.EraseInt(Key); _keepAlive = false; EditorApplication.isPlaying = false; return "done"; }
        SessionState.SetInt(Key, k + 1);
        return "step " + k + ": " + msg;
    }
}
