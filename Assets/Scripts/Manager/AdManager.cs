using System;
using Game.Core;

namespace Game.System
{
    // 광고 SDK 없음. 보상형 광고는 바로 시청 완료로 처리한다
    public class AdManager : BaseManager
    {
        protected override void OnInitialize()
        {
        }

        public void ShowRewarded(Action<bool> done)
        {
            GameManager.Instance.MissionMgr.Record(MissionGoalType.AdWatch);
            done(true);
        }
    }
}
