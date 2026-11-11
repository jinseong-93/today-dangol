using System.Collections.Generic;
using UnityEngine;

namespace TodayDangol.Game
{
    /// <summary>
    /// Resources/Sprites의 도트 이미지를 id로 찾아 캐시한다. 파일이 없으면 null → 화면은 도형으로 그린다.
    /// 경로 규칙: Sprites/Guests/{손님 id}, Sprites/Furniture/{가구 id}, Sprites/Furniture/table, Sprites/Owner/{id}
    /// </summary>
    public class SpriteLibrary
    {
        private readonly Dictionary<string, Texture2D> _cache = new Dictionary<string, Texture2D>();

        public Texture2D Guest(string id) => Load("Sprites/Guests/" + id);
        /// <summary>마을 크기 손님 (Sprites/TownGuests/{손님 id}[_side|_back]): 1텍셀 = 마을 1px, 발이 아래 끝. 없으면 null (카페 그림을 줄여 씀).</summary>
        public Texture2D TownGuest(string id) => Load("Sprites/TownGuests/" + id);
        public Texture2D Furniture(string id) => Load("Sprites/Furniture/" + id);
        public Texture2D Table() => Load("Sprites/Furniture/table");
        /// <summary>UI 아이콘 (Sprites/Icons/{name}): menu_{메뉴 id}, react_heart/smile/meh, think, bubble, hud_coin, hud_tool.</summary>
        public Texture2D Icon(string name) => Load("Sprites/Icons/" + name);
        /// <summary>도트 UI 조각 (Sprites/UI/{name}): ui_button, ui_button_down, ui_wood, ui_paper.</summary>
        public Texture2D Ui(string name) => Load("Sprites/UI/" + name);
        public Texture2D Owner(string id) => Load("Sprites/Owner/" + id);
        /// <summary>영업 직원 (Sprites/Staff/{직원 id}[_back|_side]). 없으면 null.</summary>
        public Texture2D Staff(string id) => Load("Sprites/Staff/" + id);

        private Texture2D Load(string path)
        {
            if (_cache.TryGetValue(path, out var tex)) return tex;
            tex = Resources.Load<Texture2D>(path);
            if (tex != null) tex.filterMode = FilterMode.Point;   // 임포트 설정이 빠져도 번지지 않게
            _cache[path] = tex;
            return tex;
        }

        /// <summary>격자용: 모든 그림을 같은 정수 배율(칸 크기 / 48px)로 그려 손님·가구 크기 비율을 지킨다. 아래 가운데 기준, 키 큰 가구는 위 칸으로 넘친다.</summary>
        public static Rect AtScale(Texture2D tex, Rect box, float scale)
        {
            float w = tex.width * scale, h = tex.height * scale;
            return new Rect(Mathf.Round(box.center.x - w / 2f), Mathf.Round(box.yMax - h), w, h);
        }

        /// <summary>칸 크기에 맞는 정수 배율. 칸이 48px보다 작으면 1보다 작아질 수 있다.</summary>
        public static float GridScale(float cell) => cell >= 48f ? Mathf.Floor(cell / 48f) : cell / 48f;

        /// <summary>목록·도감용: 도트가 고르게 보이도록 정수 배율로 칸 안에 맞추고, 아래 가운데에 붙인 영역을 돌려준다.</summary>
        public static Rect FitBottom(Texture2D tex, Rect box, float maxScale = 1f)
        {
            float s = Mathf.Min(box.width * maxScale / tex.width, box.height * maxScale / tex.height);
            if (s >= 1f) s = Mathf.Floor(s);
            float w = tex.width * s, h = tex.height * s;
            return new Rect(Mathf.Round(box.center.x - w / 2f), Mathf.Round(box.yMax - h), w, h);
        }
    }
}
