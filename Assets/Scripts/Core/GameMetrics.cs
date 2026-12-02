using UnityEngine;

namespace CozyGame.Core
{
    [CreateAssetMenu(fileName = "GameMetrics", menuName = "ScriptableObjects/GameMetrics", order = 1)]
    public class GameMetrics : ScriptableObject
    {
        public static GameMetrics Global => GameController.GameMetrics;
        
        [field: Header("Scenes")]
        [field: SerializeField] public string MenuScene { get; private set; }
        [field: SerializeField] public string GameScene { get; private set; }
    }
}