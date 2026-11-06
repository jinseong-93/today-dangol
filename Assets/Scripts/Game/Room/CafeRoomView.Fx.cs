using System;
using System.Collections.Generic;
using TodayDangol.Logic;
using UnityEngine;

namespace TodayDangol.Game
{
    /// <summary>
    /// 손맛 이펙트 (2026-11-06, 사용자 "다듬어서 게임에 연결해줘"): 코인·하트·색종이·먼지·반짝임 한 번 재생.
    /// 그림 = Sprites/Fx/fx_{id}.png (프레임 가로 한 줄), 크기·fps·기준점 = Data/fx.json (tools/design/fx_px.py가 만듦).
    /// 연출만 — 규칙·수치와 무관. 무엇이 일어났는지는 세션 상태가 바뀐 걸 보고 알아냄(게임 규칙 코드에 이펙트 호출을 넣지 않음).
    /// </summary>
    public partial class CafeRoomView
    {
        [Serializable] private class FxDef { public string id; public int w, h, frames, fps; public float pivotX, pivotY; }
        [Serializable] private class FxFile { public List<FxDef> fx; }

        private struct FxPlay { public string Id; public Vector2 Pos; public float T; }

        private Dictionary<string, FxDef> _fxDefs;
        private readonly Dictionary<string, Sprite[]> _fxFrames = new Dictionary<string, Sprite[]>();
        private readonly List<FxPlay> _fx = new List<FxPlay>();
        private const int FxOrder = 30000;      // 가구·손님 위
        private const int MaxFx = 24;

        // 상태 비교용 (바뀐 걸 보고 이펙트를 띄움)
        private readonly Dictionary<Cell, string> _fxSeenItems = new Dictionary<Cell, string>();
        private CafeSpace _fxSeenSpace;
        private bool _fxSeenInit, _fxSubscribed;
        private int _fxSeenVillage = -1;

        /// <summary>서빙을 못 받고 돌아간 손님 (떠나는 Actor가 가져감).</summary>
        private readonly HashSet<Visit> _unservedVisits = new HashSet<Visit>();

        /// <summary>서빙을 못 받고 돌아가는 손님들의 머리 위 (IMGUI) — 카페 안에 있는 동안만.</summary>
        public IEnumerable<Vector2> UnservedLeavingGui()
        {
            foreach (var a in _actors)
                if (a.Leaving && a.Unserved && !IsOutside(a.Pos)) yield return WorldToGui(a.Pos + new Vector2(0f, 50f));
        }

        /// <summary>월드 위치에서 이펙트 한 번. delay초 뒤에 시작(음수 T로 기다림).</summary>
        public void PlayFx(string id, Vector2 world, float delay = 0f)
        {
            if (_fx.Count >= MaxFx || FxFrames(id) == null) return;
            _fx.Add(new FxPlay { Id = id, Pos = world, T = -delay });
        }

        /// <summary>정원 빈터 위 (수확·심기·다듬기·놓기 — GameGui가 부름).</summary>
        public void PlayFxAtPlot(int plot, string id)
        {
            var plots = Plots;
            if (plot >= 0 && plot < plots.Count) PlayFx(id, plots[plot] + new Vector2(0f, 4f));
        }

        private Sprite[] FxFrames(string id)
        {
            if (_fxFrames.TryGetValue(id, out var fr)) return fr;
            if (_fxDefs == null)
            {
                _fxDefs = new Dictionary<string, FxDef>();
                var asset = Resources.Load<TextAsset>("Data/fx");
                var file = asset != null ? JsonUtility.FromJson<FxFile>(asset.text) : null;
                if (file?.fx != null) foreach (var d in file.fx) _fxDefs[d.id] = d;
            }
            fr = null;
            var tex = Resources.Load<Texture2D>("Sprites/Fx/fx_" + id);
            if (tex != null && _fxDefs.TryGetValue(id, out var def) && def.frames > 0)
            {
                tex.filterMode = FilterMode.Point;
                fr = new Sprite[def.frames];
                for (int k = 0; k < def.frames; k++)
                {
                    fr[k] = Sprite.Create(tex, new Rect(k * def.w, 0, def.w, def.h),
                        new Vector2(def.pivotX / def.w, def.pivotY / def.h), 1f, 0, SpriteMeshType.FullRect);
                    fr[k].name = "fx_" + id + "_" + k;
                }
            }
            _fxFrames[id] = fr;
            return fr;
        }

        /// <summary>LateUpdate에서: 바뀐 상태를 보고 이펙트를 띄우고, 재생 중인 걸 그림.</summary>
        private void UpdateFx(float dt)
        {
            DetectFxEvents();
            for (int i = _fx.Count - 1; i >= 0; i--)
            {
                var f = _fx[i];
                f.T += dt;
                var frames = FxFrames(f.Id);
                var def = _fxDefs[f.Id];
                int k = Mathf.FloorToInt(f.T * def.fps);
                if (frames == null || k >= frames.Length) { _fx.RemoveAt(i); continue; }
                _fx[i] = f;
                if (k >= 0) Put(frames[k], f.Pos, FxOrder + i, Color.white);
            }
        }

        private void DetectFxEvents()
        {
            if (!_fxSubscribed)
            {
                _fxSubscribed = true;
                S.OnAffectionLevelUp += (g, level) =>
                {
                    foreach (var v in S.Visits)
                        if (v.Guest == g && S.EditSpace == CafeSpace.Cafe) { PlayFx("confetti", SitPos(v.Seat) + new Vector2(0f, 20f)); return; }
                };
                S.OnGuestStageUp += (stage, n) => { if (_cam != null) PlayFx("confetti", (Vector2)_cam.transform.position); };
                S.OnGuestLeftUnserved += v => _unservedVisits.Add(v);
            }

            // 가구 놓기: 지금 보는 공간에 새로 생긴 칸 → 먼지 (공간을 바꾸거나 처음이면 비교만 새로)
            var L = S.EditLayout;
            bool reset = !_fxSeenInit || _fxSeenSpace != S.EditSpace;
            int placed = 0;
            foreach (var kv in L.AllItems())
            {
                if (!reset && placed < 3 && (!_fxSeenItems.TryGetValue(kv.Key, out var old) || old != kv.Value) && kv.Key.Y >= 0 && kv.Key.X >= 0)
                { PlayFx("poof", CellCenter(kv.Key) + new Vector2(0f, -4f)); placed++; }
            }
            foreach (var t in L.Tables)
                if (!reset && placed < 3 && !_fxSeenItems.ContainsKey(t)) { PlayFx("poof", CellCenter(t) + new Vector2(0f, -4f)); placed++; }
            _fxSeenItems.Clear();
            foreach (var kv in L.AllItems()) _fxSeenItems[kv.Key] = kv.Value;
            foreach (var t in L.Tables) _fxSeenItems[t] = "table";
            _fxSeenSpace = S.EditSpace; _fxSeenInit = true;

            // 마을 건물 다 지음 → 그 자리에 색종이
            int vl = S.VillageLevel;
            if (_fxSeenVillage >= 0 && vl > _fxSeenVillage && S.EditSpace == CafeSpace.Cafe)
            {
                var cr = CafeRoom;
                if (cr?.village != null && vl - 1 < cr.village.Count) PlayFx("confetti", cr.village[vl - 1] + new Vector2(0f, 10f));
            }
            _fxSeenVillage = vl;
        }

        /// <summary>서빙 결제 (UpdateOwner가 새 결제를 볼 때 부름): 테이블 위 코인, 하트를 받았으면 머리 위 하트, 그릇 팁은 반짝임.</summary>
        private void FxForPayment(Payment p)
        {
            if (S.EditSpace != CafeSpace.Cafe) return;
            if (p.Dish) { PlayFx("sparkle", CellCenter(p.Seat)); return; }
            var seat = SitPos(p.Seat);
            PlayFx("coin", seat + new Vector2(0f, 10f));
            if (p.Hearts > 0) PlayFx("heart", seat + new Vector2(0f, 40f), 0.25f);
        }
    }
}
