using System.Threading.Tasks;
using TMPro;
using Unity.Netcode.Transports.UTP;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Relay;
using Unity.Services.Relay.Models;
using UnityEngine;
using UnityEngine.UI;
using Unity.Netcode;

public class NetworkStartUI : MonoBehaviour
{
    // 호스트를 뺀 최대 접속 인원
    private const int MAX_CONNECTIONS = 3;
    private const string CONNECTION_TYPE = "dtls";
    
    [SerializeField] private Button _hostButton;
    [SerializeField] private Button _clientButton;
    [SerializeField] private TMP_InputField _joinCodeInput;
    //[SerializeField] private TextMeshProUGUI _joinCodeText;
    
    private UnityTransport _transport;
    
    private void OnEnable() => BindButtonEvents();

    /// <summary>
    /// 네트워크를 start랑 destroy에서 하는 이유
    /// Awake와 OnEnable 특성상 무엇이 먼저 진행될지 모름
    /// Network 싱글톤이 아직 참조되지 않은 상황에서 실행되는 것을 막기 위해
    /// </summary>
    private void Start()
    {
        CacheComponents();
        BindNetworkEvents();
    }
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

    // A
    private async void OnHostButtonClicked()
    {
        SetButtonInteractable(false);

        try
        {
            await SignInAsync();
            string joinCode = await StartHostWithRelayAsync();
            //_joinCodeText.text = $"join Code: {joinCode}";
            _joinCodeInput.text = $"join Code: {joinCode}";
            HideStartButton();
            Debug.Log($"NetworkStartUI : 호스트 시작, 조인코드 - [{joinCode}]");
        }
        catch (ServicesInitializationException e)
        {
            // 프로젝트가 Unity Cloud / Service에 연결되지 않으면 여기 수행
            Debug.LogError($"NetworkStartUI : 서비스 초기화 실패 - [{e.Message}]");
            SetButtonInteractable(true);
        }
        catch (RequestFailedException e)
        {
            Debug.LogError($"NetworkStartUI : 호스트 시작 실패 - [{e.Message}]");
            SetButtonInteractable(true);
        }
    }

    // B
    private async void OnClientButtonClicked()
    {
        string joinCode = _joinCodeInput.text.Trim();
        
        // 조인 코드가 비어있다면
        if (string.IsNullOrEmpty(joinCode))
        {
            Debug.LogWarning("참가 코드를 입력해야 함.");
            return;
        }
        
        SetButtonInteractable(false);

        try
        {
            await SignInAsync();
            await StartClientWithRelayAsync(joinCode);
            //_joinCodeText.text = $"join Code: {joinCode}";
            _joinCodeInput.text = $"join Code: {joinCode}";
            HideStartButton();
        }
        catch (ServicesInitializationException e)
        {
            Debug.LogError($"NetworkStartUI : 서비스 초기화 실패 - [{e.Message}]");
            SetButtonInteractable(true);
        }
        catch (RelayServiceException e)
        {
            Debug.LogError($"NetworkStartUI : 참가 실패 - [{e.Message}]");
            SetButtonInteractable(true);
        }
        catch (RequestFailedException e)
        {
            Debug.LogError($"NetworkStartUI : 클라이언트 시작 실패 - [{e.Message}]");
            SetButtonInteractable(true);
        }
    }
    
    private async Task SignInAsync()
    {
        // 유니티 서비스가 초기화가 안됐을때
        // 초기화를 하겠다
        // 근데 초기화를 될때까지 기다려야 하니 await 
        // await을 하려면 async라고 알려줘야 한다
        if (UnityServices.State != ServicesInitializationState.Initialized)
        {
            // 완료 될때까지 기다리겠다
            await UnityServices.InitializeAsync();
        }

        // 인증서비스에서 로그인 되어있는지 확인
        // 로그인이 되어 있지 않으면
        if (!AuthenticationService.Instance.IsSignedIn)
        {
            // 익명 로그인을 시도하겠다
            // 로그인도 요청이니 받을때까지 기다려야 한다
            // 현재는 익명 로그인으로 한다
            await AuthenticationService.Instance.SignInAnonymouslyAsync();
            Debug.Log($"NetworkStartUI : 로그인 완료 - [Player Id : {AuthenticationService.Instance.PlayerId}]");
        }
    }

    private async Task<string> StartHostWithRelayAsync()
    {
        // 비동기로 처리 안한다 가정하면
        // 값을 받아와야 하는데 만들어지기 전에 아래코드 시도하면 성립할 수 없음
        // 그래서 await을 걸어준다
        Allocation allocation = await RelayService.Instance.CreateAllocationAsync(MAX_CONNECTIONS);
        string joinCode = await RelayService.Instance.GetJoinCodeAsync(allocation.AllocationId);
        
        _transport.SetRelayServerData(AllocationUtils.ToRelayServerData(allocation,CONNECTION_TYPE));
        NetworkManager.Singleton.StartHost();
        return joinCode;
    }

    private async Task StartClientWithRelayAsync(string joinCode)
    {
        JoinAllocation allocation = await RelayService.Instance.JoinAllocationAsync(joinCode);
        _transport.SetRelayServerData(AllocationUtils.ToRelayServerData(allocation,CONNECTION_TYPE));
        NetworkManager.Singleton.StartClient();
    }

    private void CacheComponents()
    {
        _transport = NetworkManager.Singleton.GetComponent<UnityTransport>();
    }

    private void HideStartButton()
    {
        _hostButton.gameObject.SetActive(false);
        _clientButton.gameObject.SetActive(false);
    }

    private void SetButtonInteractable(bool isInteractable)
    {
        _hostButton.interactable = isInteractable;
        _clientButton.interactable = isInteractable;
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
