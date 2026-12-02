using UnityEngine;

namespace CozyGame.Core
{
    public static class GameController
    {
        public static GameMetrics GameMetrics { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Initialize()
        {
            GameMetrics = Resources.Load<GameMetrics>("GameMetrics");
        }

        public static void QuitGame()
        {
            Application.Quit();
        }
    }
}