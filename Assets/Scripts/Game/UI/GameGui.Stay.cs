using System.Collections.Generic;
using TodayDangol.Logic;
using UnityEngine;

namespace TodayDangol.Game
{
    /// <summary>
    /// v4 머무는 손님 표시 (2026-11-07, 사용자 "카페 안 손님은 그냥 구경하러 오는 건가" → 추천 1·2·3):
    /// ① 왜 왔는지: 자리에 앉은 뒤 5초·하트를 받은 뒤 2.5초 동안 머리 위에 [좋아하는 가구 그림 + 하트] 말풍선
    /// ③ 누르면: 머무는 동안 한 번 하트 +1(GameSession.PetStayer) + 한마디(친구부터 좋아하는 것 대사, 아니면 '○○ 옆이 좋아요!')
    /// (② 의자에 앉기는 CafeRoomView.Stay)
    /// </summary>
    public partial class GameGui
    {
        private const float StayBubbleSeconds = 5f, StayHeartBubbleSeconds = 2.5f;

        private List<(Rect r, StayVisitor st)> DrawStayers(bool modal)
        {
            var hits = new List<(Rect r, StayVisitor st)>();
            if (!S.TownEnabled || IsHome || _decorate || _room == null) return hits;
            int k = BubbleScale();
            foreach (var x in _room.StayersOnScreen())
            {
                hits.Add((x.body, x.st));
                if (x.sinceSettled > StayBubbleSeconds && x.sinceHeart > StayHeartBubbleSeconds) continue;
                // 말풍선: 다른 손님과 같은 말풍선 그림 안에 좋아하는 가구 + 오른쪽 위 하트 표시
                // (2026-11-07 다시 확인: 종이 네모 말풍선이 테두리·꼬리 없이 흰 네모로 보였음 → 주문 말풍선과 같은 모양으로)
                var r = DrawIconBubble(x.head, null, k, null);
                var d = S.Db.GetFurniture(x.st.FurnitureId);
                if (d != null) DrawSprite(_sprites.Furniture(IconId(d)), new Rect(r.x + 3 * k, r.y + 2 * k, r.width - 6 * k, 13 * k));
                DrawHeartMark(r, k);
            }
            return hits;
        }

        private void TapStayer(StayVisitor st)
        {
            string name = T(st.Guest.nameKey);
            var d = S.Db.GetFurniture(st.FurnitureId);
            if (!S.PetStayer(st)) { _c.ShowToastText(string.Format(T("toast.stay_again"), name)); return; }
            // 좋아하는 소품 때문에 왔으면 "○○ 옆이 좋아요!", 테마만 맞아 왔으면 친구부터 '더 좋아하는 것' 한마디(무엇을 놓으면 좋을지 힌트)
            // (Unity 확인: 화분 때문에 온 토끼가 "책이 있는 자리면 좋겠어요"라고 해서 어긋나 보였음)
            string talk = st.Favorite ? null : GuestTalk(st.Guest.id);
            _c.ShowToastText(talk != null ? $"{name}: {talk}" : string.Format(T("toast.stay_pet"), name, d != null ? T(d.nameKey) : ""));
        }

        /// <summary>디버그: 쉬는 손님 i번째를 누른 것과 같음 (MCP 확인용).</summary>
        public void DebugTapStayer(int i) { if (i >= 0 && i < S.Stayers.Count) TapStayer(S.Stayers[i]); }
    }
}
