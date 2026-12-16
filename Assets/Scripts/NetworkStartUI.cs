using System;
using UnityEngine;
using UnityEngine.UI;
using Unity.Netcode;

public class NetworkStartUI : MonoBehaviour
{
    [SerializeField] private Button _hostButton;
    [SerializeField] private Button _clientButton;

    private void OnEnable() => BindButtonEvents();
    /// <summary>
    /// 네트워크를 start랑 destroy에서 하는 이유
    /// Awake와 OnEnable 특성상 무엇이 먼저 진행될지 모름
    /// Network 싱글톤이 아직 참조되지 않은 상황에서 실행되는 것을 막기 위해
    /// </summary>
    private void Start() => BindNetworkEvents();
    private void OnDisable() => UnbindButtonEvents();
    private void OnDestroy() => UnbindNetworkEvents();

    private void BindButtonEvents()
    {
        _hostButton.onClick.AddListener(OnHostButtonClicked);
        _clientButton.onClick.AddListener(OnClientButtonClicked);
    }

    private void UnbindButtonEvents()
    {
        _hostButton.onClick.RemoveListener(OnHostButtonClicked);
        _clientButton.onClick.RemoveListener(OnClientButtonClicked);
    }

    private void OnHostButtonClicked()
    {
        // 호스트 시작
        // 게임 오브젝트 비활성화
        if(!NetworkManager.Singleton.StartHost()) return;
        gameObject.SetActive(false);
    }

    private void OnClientButtonClicked()
    {
        // 클라이언트 시작
        // 게임 오브젝트 비활성화
        if(!NetworkManager.Singleton.StartClient()) return;
        gameObject.SetActive(false);
    }
    
    private void BindNetworkEvents()
    {
        NetworkManager.Singleton.OnConnectionEvent += HandleConttionEvent;
    }
    
    private void UnbindNetworkEvents()
    {
        // UI에 붙일건데 UI가 먼저 파괴될지 매니저가 먼저 파괴될지 모른다
        if (NetworkManager.Singleton == null) return;
        
        NetworkManager.Singleton.OnConnectionEvent -= HandleConttionEvent;
    }

    private void HandleConttionEvent(NetworkManager networkManager, ConnectionEventData eventData)
    {
        Debug.Log($"NetworkStartUI : 접속 - {eventData.EventType}, 클라이언트 {eventData.ClientId}");
    }
    
    
    
    
    
    
    
    
    
}
