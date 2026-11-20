using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using TodayDangol.Game;
using TodayDangol.Logic;

/// <summary>
/// v6 영업 모드 자동 확인 (2026-11-20, 사용자 "맥 Claude가 대신 확인하게"): docs/unity-check-v6.md의 C(기능 하나씩) 장면을 차례로 만들어 Game 뷰를 찍음.
/// Unity MCP는 IMGUI 버튼을 못 누르니 디버그 입구(GameGui.Debug · GameSession.Debug*)로 상태를 바꾸고, 다음 호출에서 찍는다(ScreenCapture는 그 프레임 끝).
/// 사용: Game 뷰를 1080×1920으로 → <c>V6Check.Step("docs/design/unity-shots/v6")</c>를 "done"이 나올 때까지 되풀이(Play는 알아서 켜고 끔).
/// 내 저장: 시작할 때 save.json을 save_before_v6check.json으로 백업하고, Play가 끝나면 되돌려 놓음.
/// 재미 판정(A)은 못 함 — 화면이 어긋났는지·글자가 잘렸는지·그림이 빠졌는지만.
/// </summary>
[InitializeOnLoad]
public static class V6Check
{
    const string Key = "V6Check.step", RestoreKey = "V6Check.restore";
    static string SavePath => Path.Combine(Application.persistentDataPath, "save.json");
    static string BackupPath => Path.Combine(Application.persistentDataPath, "save_before_v6check.json");

    static V6Check()
    {
        EditorApplication.playModeStateChanged += s =>
        {
            if (s == PlayModeStateChange.EnteredPlayMode) { Application.runInBackground = true; EditorApplication.update += Tick; }
            if (s == PlayModeStateChange.ExitingPlayMode) EditorApplication.update -= Tick;
            // Play가 끝나며 게임이 저장한 뒤에 내 저장을 되돌림
            if (s == PlayModeStateChange.EnteredEditMode && SessionState.GetBool(RestoreKey, false))
            {
                SessionState.EraseBool(RestoreKey);
                if (File.Exists(BackupPath)) { File.Copy(BackupPath, SavePath, true); Debug.Log("[V6Check] 내 저장을 되돌렸어요: " + SavePath); }
            }
        };
    }

    static bool _keepAlive;
    static void Tick() { if (_keepAlive && EditorApplication.isPlaying) EditorApplication.QueuePlayerLoopUpdate(); }

    static void Run(GameSession s, float seconds) { for (float t = 0f; t < seconds; t += 0.1f) s.Tick(0.1f); }

    /// <summary>장면: (파일 이름, 상태 만들기). 만든 다음 호출에서 찍음.</summary>
    static List<(string name, Func<GameController, GameGui, string> setup)> Scenes() => new List<(string, Func<GameController, GameGui, string>)>
    {
        ("01_first_howto", (c, g) => { c.ResetSave(); return "저장 초기화 → 영업 방법 카드"; }),
        ("02_idle", (c, g) => { g.DebugCloseHowTo(); return "영업 전 화면 (화살표 · 안내 한 줄)"; }),
        ("03_shift_25s", (c, g) => { c.Session.Shift.Start(); Run(c.Session, 25f); return "영업 25초 (위쪽 띠 · 말풍선 · 픽업대)"; }),
        ("04_shift_75s_dusk", (c, g) => { Run(c.Session, 50f); return "영업 75초 (해 질 녘)"; }),
        ("05_result", (c, g) => { var sh = c.Session.Shift; for (int i = 0; i < 1200 && sh.Phase != ShiftPhase.Result; i++) c.Session.Tick(0.1f); return "결과 창 (별 목표 · 최고 기록)"; }),
        ("06_mid_staff", (c, g) => { var s = c.Session; s.Shift.Dismiss(); s.DebugPreset(1); s.Hire("cook"); s.Shift.Start(); Run(s, 30f); return "중반 상태 + 직원 셋 영업 30초"; }),
        ("07_garden_world", (c, g) => {
            var s = c.Session; var sh = s.Shift;
            for (int i = 0; i < 1200 && sh.Phase != ShiftPhase.Result; i++) s.Tick(0.1f);
            sh.Dismiss();
            var crops = s.Config.shift.crops;
            for (int i = 0; i < s.ShiftPlots.Count && i < crops.Count; i++) { s.Plant(i, crops[i].id); s.ShiftPlots[i].Grown = i == 1 ? 1 : crops[i].shifts; }
            g.DebugShowGarden(true, false);
            return "텃밭 (다 익음 · 자라는 중)"; }),
        ("08_garden_panel", (c, g) => { g.DebugShowGarden(true, true); return "정원 창"; }),
        ("09_shop_furniture", (c, g) => { g.DebugShowGarden(false, false); g.DebugOpenPanel("shop", 5); return "가게 · 가구 탭"; }),
        ("10_shop_staff", (c, g) => { g.DebugOpenPanel("shop", 3); return "가게 · 직원 탭"; }),
        ("11_week2_menus", (c, g) => {
            var s = c.Session; g.DebugOpenPanel("none");
            int need = 4400 - s.Reputation; if (need > 0) s.DebugAddHearts(s.Db.Guests[0].id, need);
            s.Shift.Start(); Run(s, 30f);
            return "소문 4,400 (와플 · 말차 라떼) 영업 30초"; }),
    };

    public static string Step(string outDir = "docs/design/unity-shots/v6")
    {
        if (!EditorApplication.isPlaying)
        {
            SessionState.EraseInt(Key);
            if (File.Exists(SavePath)) { File.Copy(SavePath, BackupPath, true); SessionState.SetBool(RestoreKey, true); }
            EditorApplication.isPlaying = true;
            return "start play (내 저장 백업: " + BackupPath + ")";
        }
        var c = UnityEngine.Object.FindFirstObjectByType<GameController>();
        var g = UnityEngine.Object.FindFirstObjectByType<GameGui>();
        if (c == null || g == null) return "no controller";
        if (!c.Session.ShiftMode) return "영업 모드(config.shift.enabled)가 꺼져 있어요";
        _keepAlive = true;
        if (c.ShowOfflinePopup) c.ClaimOffline(false);
        Directory.CreateDirectory(outDir);
        var scenes = Scenes();
        int k = SessionState.GetInt(Key, 0);
        string msg;
        if (k < scenes.Count * 2)
        {
            var sc = scenes[k / 2];
            if (k % 2 == 0)
            {
                try { msg = sc.name + ": " + sc.setup(c, g); }
                catch (Exception e) { msg = sc.name + " 실패: " + e.Message; }
            }
            else { ScreenCapture.CaptureScreenshot(Path.Combine(outDir, sc.name + ".png")); msg = "cap " + sc.name; }
        }
        else { SessionState.EraseInt(Key); _keepAlive = false; EditorApplication.isPlaying = false; return "done (Play를 끄면 내 저장을 되돌려요)"; }
        SessionState.SetInt(Key, k + 1);
        return "step " + k + "/" + (scenes.Count * 2) + ": " + msg;
    }
}
