using UnityEngine;

namespace TodayDangol.Game
{
    /// <summary>
    /// 도트 UI 조각(Sprites/UI, tools/design/ui_px.py)을 9칸으로 늘여 그린다.
    /// 모서리·테두리는 정수 배율 그대로, 가운데만 늘어나서 어떤 크기의 패널이든 같은 도트 두께가 된다.
    /// </summary>
    public static class PixelSkin
    {
        public const int ButtonSlice = 5;
        public const int WoodSlice = 6;
        public const int PaperSlice = 3;
        public const int PillSlice = 5;   // UI v4 알약 HUD (2026-11-06)

        /// <summary>화면 너비 360px당 1배 (1080 → 3배). UI 도트 한 칸의 화면 픽셀 수.</summary>
        public static int Scale => Mathf.Max(2, Mathf.RoundToInt(Screen.width / 360f));

        public static void Nine(Rect r, Texture2D tex, int slice, int scale, Color tint)
        {
            if (tex == null || Event.current.type != EventType.Repaint) return;
            r = new Rect(Mathf.Round(r.x), Mathf.Round(r.y), Mathf.Round(r.width), Mathf.Round(r.height));
            float tw = tex.width, th = tex.height;
            // 패널이 너무 작으면 테두리를 줄임
            float d = Mathf.Min(slice * scale, Mathf.Floor(r.width / 2f), Mathf.Floor(r.height / 2f));
            float su = slice / tw, sv = slice / th;

            float[] dx = { r.x, r.x + d, r.xMax - d, r.xMax };
            float[] u = { 0f, su, 1f - su, 1f };
            float[] dy = { r.y, r.y + d, r.yMax - d, r.yMax };
            // 텍스처 좌표는 아래가 0 → 화면 위쪽 조각은 텍스처 위쪽(v 큰 쪽)
            float[] v = { 1f, 1f - sv, sv, 0f };

            var old = GUI.color;
            GUI.color = tint;
            for (int ix = 0; ix < 3; ix++)
            for (int iy = 0; iy < 3; iy++)
            {
                var dest = new Rect(dx[ix], dy[iy], dx[ix + 1] - dx[ix], dy[iy + 1] - dy[iy]);
                if (dest.width <= 0f || dest.height <= 0f) continue;
                var uv = new Rect(u[ix], v[iy + 1], u[ix + 1] - u[ix], v[iy] - v[iy + 1]);
                GUI.DrawTextureWithTexCoords(dest, tex, uv, true);
            }
            GUI.color = old;
        }
    }
}
