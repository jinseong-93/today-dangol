using System;
using System.Collections.Generic;

namespace TodayDangol.Logic
{
    /// <summary>손님 한 명의 도감 기록. JsonUtility 저장용으로 필드만 둔다.</summary>
    [Serializable]
    public class GuestRecord
    {
        public string guestId;
        public bool propRevealed;
        public bool moodRevealed;
        public bool themeRevealed;
        public bool regular;
        public int visits;

        public bool IsRevealed(TasteFamily f)
        {
            switch (f)
            {
                case TasteFamily.Prop: return propRevealed;
                case TasteFamily.Mood: return moodRevealed;
                default: return themeRevealed;
            }
        }

        public int RevealedCount => (propRevealed ? 1 : 0) + (moodRevealed ? 1 : 0) + (themeRevealed ? 1 : 0);
        public bool AllRevealed => RevealedCount == 3;
    }

    public class VisitOutcome
    {
        public int NewlyRevealed;
        public bool BecameRegular;
    }

    /// <summary>도감: 맞춘 취향은 영구 공개, 한 방문에서 3개 모두 맞추면 단골.</summary>
    public class CollectionBook
    {
        private readonly List<GuestRecord> _records;

        public CollectionBook(List<GuestRecord> records)
        {
            _records = records ?? new List<GuestRecord>();
        }

        public List<GuestRecord> Records => _records;

        public GuestRecord Get(string guestId)
        {
            foreach (var r in _records)
            {
                if (r.guestId == guestId) return r;
            }
            var created = new GuestRecord { guestId = guestId };
            _records.Add(created);
            return created;
        }

        public int RegularCount
        {
            get
            {
                int n = 0;
                foreach (var r in _records) if (r.regular) n++;
                return n;
            }
        }

        public VisitOutcome Apply(string guestId, TasteResult result)
        {
            var rec = Get(guestId);
            var outcome = new VisitOutcome();
            rec.visits++;
            if (result.Prop && !rec.propRevealed) { rec.propRevealed = true; outcome.NewlyRevealed++; }
            if (result.Mood && !rec.moodRevealed) { rec.moodRevealed = true; outcome.NewlyRevealed++; }
            if (result.Theme && !rec.themeRevealed) { rec.themeRevealed = true; outcome.NewlyRevealed++; }
            if (result.AllMatched && !rec.regular)
            {
                rec.regular = true;
                outcome.BecameRegular = true;
            }
            return outcome;
        }
    }

    public static class HintPicker
    {
        public const string AllRevealedKey = "hint.all_revealed";

        /// <summary>
        /// 아직 공개되지 않은 취향 중 하나를 골라 힌트 키를 만든다.
        /// 튜토리얼 손님은 항상 직접 힌트. 모두 공개되면 만족 대사.
        /// </summary>
        public static string PickKey(GuestDef guest, GuestRecord record, bool metaphorMode, Random rng)
        {
            var hidden = new List<TasteFamily>();
            foreach (TasteFamily f in new[] { TasteFamily.Prop, TasteFamily.Mood, TasteFamily.Theme })
            {
                if (record == null || !record.IsRevealed(f)) hidden.Add(f);
            }
            if (hidden.Count == 0) return AllRevealedKey;

            var family = hidden[rng.Next(hidden.Count)];
            bool metaphor = metaphorMode && !guest.tutorial;
            return KeyFor(guest.id, family, metaphor);
        }

        public static string KeyFor(string guestId, TasteFamily family, bool metaphor)
        {
            string fam = family == TasteFamily.Prop ? "prop" : family == TasteFamily.Mood ? "mood" : "theme";
            return $"hint.{guestId}.{fam}.{(metaphor ? "metaphor" : "direct")}";
        }
    }
}
