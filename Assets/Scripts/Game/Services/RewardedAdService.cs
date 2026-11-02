using System;

namespace TodayDangol.Game
{
    /// <summary>
    /// 보상형 광고. 1.0에서 AdMob 구현으로 교체한다.
    /// 원칙: 유저가 버튼을 눌렀을 때만 호출한다 (강제 광고 없음).
    /// </summary>
    public interface IRewardedAdService
    {
        bool IsReady { get; }

        /// <summary>광고를 보여주고, 끝까지 봤으면 true로 콜백.</summary>
        void Show(Action<bool> onFinished);
    }

    /// <summary>프로토타입용: 광고 없이 바로 보상.</summary>
    public class DummyRewardedAdService : IRewardedAdService
    {
        public bool IsReady => true;
        public void Show(Action<bool> onFinished) => onFinished?.Invoke(true);
    }
}
