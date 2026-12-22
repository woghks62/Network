using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class GameStarter : MonoBehaviour
{
    [SerializeField] private string _gameSceneName = "Game";
    [SerializeField] private Button _startButton;

    private void OnEnable() => BindButtonEvents();
    private void Start() => BindNetworkEvents();
    private void OnDisable() => UnbindButtonEvents();
    private void OnDestroy() => UnbindNetworkEvents();

    private void BindNetworkEvents()
    {
        NetworkManager.Singleton.OnServerStarted += ShowStartGameButton;
    }

    private void UnbindNetworkEvents()
    {
        NetworkManager.Singleton.OnServerStarted -= ShowStartGameButton;
    }
    
    private void OnStartGameButtonClicked()
    {
        GameStart();
    }

    private void GameStart()
    {
        // 호스트가 먼저 되긴한다
        SceneEventProgressStatus status = 
            NetworkManager.Singleton.SceneManager.LoadScene(_gameSceneName, LoadSceneMode.Single);

        if (status == SceneEventProgressStatus.Started) return;
        
        Debug.LogError($"GameStarter : 게임 씬 로드 실패 - {status}");
    }

    private void ShowStartGameButton()
    {
        _startButton.gameObject.SetActive(true);
    }
    
    private void BindButtonEvents()
    {
        _startButton.onClick.AddListener(OnStartGameButtonClicked);
    }

    private void UnbindButtonEvents()
    {
        _startButton.onClick.RemoveListener(OnStartGameButtonClicked);
    }
    
}
