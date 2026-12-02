using UnityEngine;
using UnityEngine.UI;

namespace CozyGame.Core.UI
{
    public class MainMenu : MonoBehaviour
    {
        [SerializeField] private Button playButton;
        [SerializeField] private Button quitButton;

        private void OnEnable()
        {
            playButton.onClick.AddListener(OnPlayButtonClicked);
            quitButton.onClick.AddListener(OnQuitButtonClicked);
        }
        
        private void OnDisable()
        {
            playButton.onClick.RemoveListener(OnPlayButtonClicked);
            quitButton.onClick.RemoveListener(OnQuitButtonClicked);
        }
        
        private void OnPlayButtonClicked()
        {
            GameMetrics gameMetrics = GameController.GameMetrics;
            if (gameMetrics == null)
            {
                Debug.LogError("GameMetrics is not initialized.");
                return;
            }
            
            UnityEngine.SceneManagement.SceneManager.LoadScene(gameMetrics.GameScene);
        }
        
        private void OnQuitButtonClicked()
        {
            GameController.QuitGame();
        }
    }
}