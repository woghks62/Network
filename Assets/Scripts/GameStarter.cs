using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class GameStarter : MonoBehaviour
{
    [SerializeField] private string _gameSceneName = "Game";
    
    public void GameStart()
    {
        // 호스트가 먼저 되긴한다
        SceneEventProgressStatus status = 
            NetworkManager.Singleton.SceneManager.LoadScene(_gameSceneName, LoadSceneMode.Single);

        if (status == SceneEventProgressStatus.Started) return;
        
        Debug.LogError($"GameStarter : 게임 씬 로드 실패 - {status}");
    }
}
