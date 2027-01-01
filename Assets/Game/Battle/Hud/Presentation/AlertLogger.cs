using Common.Scripts.SceneSingleton;
using UnityEngine;

namespace Tatica.Battle.Hud.Presentation
{
    public class AlertLogger : SceneSingleton<AlertLogger>
    {
        public void Alert(string message)
        {
            Debug.Log(message);   
        }
    }
}
