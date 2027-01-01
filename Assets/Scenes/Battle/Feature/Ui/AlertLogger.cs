using System;
using Common.Scripts.SceneSingleton;
using UnityEngine;

namespace Scenes.Battle.Feature.Ui
{
    public class AlertLogger : SceneSingleton<AlertLogger>
    {
        public void Alert(string message)
        {
            Debug.Log(message);   
        }
    }
}
