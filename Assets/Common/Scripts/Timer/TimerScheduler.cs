using System;
using UnityEngine;
using Common.Scripts.SafeIterationList;

namespace Common.Scripts.Timers
{
    public class TimerScheduler : MonoBehaviour
    {
        // 타이머 콜백이 다른 타이머를 만들거나 지울 수 있다. 순회 중에 만든 타이머는 다음 프레임부터 흐른다.
        private readonly SafeIterationList<Timer> _timers = new SafeIterationList<Timer>();

        public Timer Make(float maxTime, Action<bool, float> onTimeOutChange = null)
        {
            Timer timer = new Timer(maxTime);
            if (onTimeOutChange != null)
            {
                timer.OnTimeOutChange += onTimeOutChange;
            }

            _timers.Add(timer);

            return timer;
        }

        /// <summary>타이머를 멈추고 목록에서 뺀다. 순회 중에 지워도 그 타이머는 더 진행하거나 알리지 않는다.</summary>
        public void Delete(Timer timer)
        {
            timer.Dispose();
            _timers.Remove(timer);
        }

        private void Update()
        {
            foreach (var timer in _timers)
            {
                if (timer.IsRunning)
                {
                    timer.Update(Time.deltaTime);
                }
            }
        }
    }
}
