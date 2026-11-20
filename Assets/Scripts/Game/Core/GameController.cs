using System;
using TodayDangol.Logic;
using UnityEngine;

namespace TodayDangol.Game
{
    /// <summary>
    /// 씬 설정 없이 Play만 누르면 게임이 뜨도록, 씬이 로드된 뒤 자동으로 GameController를 만든다.
    /// </summary>
    public static class GameBootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            if (UnityEngine.Object.FindAnyObjectByType<GameController>() != null) return;
            var go = new GameObject("오늘의 단골");
            UnityEngine.Object.DontDestroyOnLoad(go);
            go.AddComponent<GameController>();
            go.AddComponent<GameGui>();
        }
    }

    /// <summary>GameSession(순수 로직)을 Unity 시간·저장·광고와 연결한다.</summary>
    public class GameController : MonoBehaviour
    {
        private const float AutoSaveSeconds = 10f;
        private const float MaxStep = 0.25f;

        public GameSession Session { get; private set; }
        public ITimeProvider Time { get; private set; }
        public IRewardedAdService Ads { get; private set; }

        /// <summary>화면 상단에 잠깐 띄울 알림 (키, 남은 시간).</summary>
        public string ToastKey { get; private set; }
        private string _townStageName;     // 같은 프레임에 손님 무리도 열리면 알림을 합치려고
        private int _townStageFrame = -1;
        public float ToastRemaining { get; private set; }
        public bool ShowOfflinePopup { get; set; }

        private float _autoSaveTimer;
        public const string OpsModeKey = "ops_mode";
        /// <summary>v6 '마을 속 카페' 켜기/끄기 (디버그 창). 바닥 크기가 바뀌어 다음 실행부터 적용.</summary>
        public const string CafeV6Key = "cafe_v6";

        public void ToggleCafeV6()
        {
            bool on = !(Session.Config.cafeV6 != null && Session.Config.cafeV6.enabled);
            PlayerPrefs.SetInt(CafeV6Key, on ? 1 : 0); PlayerPrefs.Save();
        }

        /// <summary>운영 모드(v3: 손님이 카페로 와서 주문표·기구·직원) ↔ 마을 모드(v4) 바꾸기. 같은 저장을 그대로 씀. 반환 = 지금 운영 모드인지.</summary>
        public bool ToggleOpsMode()
        {
            bool ops = Session.Config.town.guestsInTown;     // 지금 마을 손님이면 운영으로 (마을 화면·밭·장터는 두 모드 다)
            Session.Config.town.guestsInTown = !ops;
            PlayerPrefs.SetInt(OpsModeKey, ops ? 1 : 0); PlayerPrefs.Save();
            ShowToastText(Session.Db.Texts.Get(ops ? "toast.mode_ops" : "toast.mode_town"));
            Save();
            return ops;
        }

        private void Awake()
        {
            Application.targetFrameRate = 60;
            Time = new UnityTimeProvider();
            Ads = new DummyRewardedAdService();

            var db = GameDataLoader.Load();
            // 운영 모드(v3) ↔ 마을 모드(v4) 비교 (2026-11-08, 사용자 "일반적인 카페 운영 + 하우징"): 고른 모드를 기억해 켤 때 맞춤
            if (db.Config.town != null && PlayerPrefs.HasKey(OpsModeKey)) db.Config.town.guestsInTown = PlayerPrefs.GetInt(OpsModeKey) == 0;
            if (db.Config.cafeV6 != null && PlayerPrefs.HasKey(CafeV6Key)) db.Config.cafeV6.enabled = PlayerPrefs.GetInt(CafeV6Key) == 1;
            Session = new GameSession(db, Environment.TickCount);
            Session.OnMilestone += HandleMilestone;
            Session.OnAffectionLevelUp += HandleLevelUp;
            Session.OnSetCompleted += HandleSetCompleted;
            Session.OnGuestStageUp += (stage, n) =>
            {
                // 소문 600처럼 마을 넓히기와 같은 때 열리면 알림 하나로 (알림 칸이 하나라 뒤 알림이 앞을 덮었음, 2026-11-07 Unity 확인)
                if (_townStageName != null && UnityEngine.Time.frameCount == _townStageFrame)
                    ShowToastText(string.Format(Session.Db.Texts.Get("toast.town_stage_guests"), _townStageName, n));
                else ShowToastText(string.Format(Session.Db.Texts.Get("toast.guest_stage"), n));
                Save();
            };
            // 소문으로 새 가구 묶음이 공방에 들어옴 (2026-11-07)
            Session.OnFurnitureTier += t =>
            {
                // 가게에 실제로 보이는 것만 셈 (v6 카페는 벽 장식이 빠져 9종이 아니라 7~8종)
                int shown = t.items.FindAll(id => Session.ShopFurniture.Exists(f => f.id == id)).Count;
                ShowToastText(string.Format(Session.Db.Texts.Get(Session.ShiftMode ? "toast.furniture_tier_shop" : "toast.furniture_tier"), Session.Db.Texts.Get(t.nameKey), shown));
                Save();
            };
            // 영업 새 메뉴 (2026-11-11)
            Session.OnShiftMenuUnlocked += m =>
            {
                ShowToastText(string.Format(Session.Db.Texts.Get("toast.shift_menu"), Session.Db.Texts.Get(m.nameKey)));
                Save();
            };
            // 단골 축하 (2026-11-08): 사장님 모자 / 손님들 선물(테마 재화)
            Session.OnCelebration += (c, tokens) =>
            {
                ShowToastText(c != null ? string.Format(Session.Db.Texts.Get(Session.ShiftMode ? "toast.celebrate_hat_shift" : "toast.celebrate_hat"), Session.Db.Texts.Get(c.nameKey))
                                        : string.Format(Session.Db.Texts.Get(Session.UsesTokens ? "toast.celebrate_gift" : "toast.celebrate_gift_coins"), tokens));
                Save();
            };
            // 마을 넓히기 (2026-11-07): 그림이 바뀌는 연출은 GameGui.Town이 단계를 보고 띄움, 여기선 알림·저장만
            Session.OnTownStageUp += (stage, beds) =>
            {
                var d = Session.TownStageDef(stage);
                string name = d != null ? Session.Db.Texts.Get(d.nameKey) : "";
                _townStageName = name; _townStageFrame = UnityEngine.Time.frameCount;
                ShowToastText(beds > 0 ? string.Format(Session.Db.Texts.Get("toast.town_stage_more"), name, beds)
                                       : string.Format(Session.Db.Texts.Get("toast.town_stage"), name));
                Save();
            };

            var save = SaveSystem.Load();
            if (save != null)
            {
                Session.Load(save);
                CheckOffline(save.lastSavedUnix);
            }
            Debug.Log($"[오늘의 단골] 시작. 저장 위치: {SaveSystem.FilePath}");
        }

        private void Update()
        {
            float dt = Time.DeltaTime;
            // 배속이 높아도 규칙이 어긋나지 않도록 잘게 나눠 진행
            while (dt > 0f)
            {
                float step = Mathf.Min(dt, MaxStep);
                Session.Tick(step);
                dt -= step;
            }

            if (ToastRemaining > 0f) ToastRemaining -= UnityEngine.Time.unscaledDeltaTime;

            _autoSaveTimer += UnityEngine.Time.unscaledDeltaTime;
            if (_autoSaveTimer >= AutoSaveSeconds)
            {
                _autoSaveTimer = 0f;
                Save();
            }
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused) Save();
            else CheckOffline(SaveSystem.Load()?.lastSavedUnix ?? Time.UnixNow);
        }

        private void OnApplicationQuit() => Save();

        public void Save() => SaveSystem.Save(Session.ToSaveData(Time.UnixNow));

        private void CheckOffline(long lastSavedUnix)
        {
            long elapsed = Time.UnixNow - lastSavedUnix;
            if (elapsed < 60) return;
            if (Session.CalculateOffline(elapsed) > 0) ShowOfflinePopup = true;
        }

        /// <summary>디버그: 자리를 비운 상황을 흉내 낸다.</summary>
        public void SimulateOffline(double seconds)
        {
            if (Session.CalculateOffline(seconds) > 0) ShowOfflinePopup = true;
            else ShowToast("ui.not_enough");
        }

        public void ClaimOffline(bool watchAd)
        {
            if (!watchAd)
            {
                Session.ClaimOffline(1f);
                ShowOfflinePopup = false;
                return;
            }
            Ads.Show(completed =>
            {
                Session.ClaimOffline(completed ? Session.Config.rewardedAd.offlineMultiplier : 1f);
                ShowOfflinePopup = false;
            });
        }

        public void ResetSave()
        {
            SaveSystem.Delete();
            Session.Load(null);
            ShowOfflinePopup = false;
            Debug.Log("[오늘의 단골] 저장을 초기화했어요.");
        }

        public void ShowToast(string key)
        {
            ToastKey = key;
            ToastRemaining = 3.5f;
        }

        /// <summary>이미 문구로 만든 알림 (텍스트 표에 없는 '키'는 그대로 보이므로 같은 경로를 씀).</summary>
        public void ShowToastText(string text) => ShowToast(text);

        /// <summary>호감도 단계가 오르면 알림 (친구: 재화 1개씩, 단짝: 2개씩). GameGui가 그 손님 한마디 풍선을 띄움.</summary>
        private void HandleLevelUp(GuestDef g, int level)
        {
            var t = Session.Db.Texts;
            string key = "toast.level_" + level;
            // 테마 재화를 안 쓰는 모드(v6 영업)에선 '가끔 도토리를 줘요'가 없는 문구 (2026-11-20: 숨긴 재화를 준다고 했음)
            if (!Session.UsesTokens && t.Has(key + "_coin")) key += "_coin";
            if (t.Has(key)) ShowToastText(string.Format(t.Get(key), t.Get(g.nameKey), t.Get("token." + g.theme)));
            LastLevelUpGuest = g.id;
            LastLevelUpAt = UnityEngine.Time.unscaledTime;
            Save();
        }

        /// <summary>마지막으로 호감도가 오른 손님 (GameGui가 한마디 풍선을 자동으로 띄우는 데 씀).</summary>
        public string LastLevelUpGuest { get; private set; }
        public float LastLevelUpAt { get; private set; } = -100f;

        /// <summary>테마 세트를 처음 완성 (v3-M5): 어디서 완성했는지에 따라 효과 안내.</summary>
        private void HandleSetCompleted(SetDef set, CafeSpace where)
        {
            var t = Session.Db.Texts;
            ShowToastText(string.Format(t.Get("toast.set_done"), t.Get(set.nameKey), t.Get(where == CafeSpace.Home ? "set.bonus_home" : "set.bonus_cafe")));
            Save();
        }

        private void HandleMilestone(string id)
        {
            ShowToast("toast." + id);
            Debug.Log($"[지표] {id} @ 플레이 {FormatTime(Session.PlaySeconds)}");
            Save();
        }

        public static string FormatTime(double seconds)
        {
            if (seconds < 0) return "-";
            int s = (int)seconds;
            return $"{s / 60:00}:{s % 60:00}";
        }
    }
}
