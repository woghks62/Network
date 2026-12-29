using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using TMPro;
using Unity.Netcode;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Multiplayer;
using UnityEngine;
using UnityEngine.UI;

public class SessionUI : MonoBehaviour
{
    [SerializeField] private int _maxPlayerCount;
    [SerializeField] private int _listSize;

    [SerializeField] private RoomPanel _roomPanel;
    [SerializeField] private GameObject _sessionPanel;
    [SerializeField] private TMP_InputField _roomNameInput;
    [SerializeField] private TMP_InputField _joinCodeInput;
    [SerializeField] private Button _createButton;
    [SerializeField] private Button _refreshButton;
    [SerializeField] private Button _joinButton;
    
    [SerializeField] private Button[] _sessionButtons;
    
    private TextMeshProUGUI[] _sessionButtonTexts;
    private ISession _session;

    // 더 이상 사용하지 않음
    //[SerializeField] private TextMeshProUGUI _roomCodeText;
    
    private void Awake() => CacheComponents();
    private void OnEnable()
    {
        BindButtonEvents();
        BindRoomPanelEvents();
    }
    
    private void Start() 
    {
        BindNetworkEvents();
        RestoreRoom();
    }
    
    //private void Update() => AutoRefresh();
    private void OnDisable()
    {
        UnbindButtonEvents();
        UnbindRoomPanelEvents();
    }
    private void OnDestroy() => UnbindNetworkEvents();
    
    private void BindButtonEvents()
    {
        _createButton.onClick.AddListener(OnCreateButtonClicked);
        _refreshButton.onClick.AddListener(OnRefreshButtonClicked);
        _joinButton.onClick.AddListener(OnJoinButtonClicked);
    }

    private void UnbindButtonEvents()
    {
        _createButton.onClick.RemoveListener(OnCreateButtonClicked);
        _refreshButton.onClick.RemoveListener(OnRefreshButtonClicked);
        _joinButton.onClick.RemoveListener(OnJoinButtonClicked);
    }

    private void BindRoomPanelEvents()
    {
        _roomPanel.OnLeft += HandleRoomLeft;
    }

    private void UnbindRoomPanelEvents()
    {
        _roomPanel.OnLeft -= HandleRoomLeft;
    }
    
    private void BindNetworkEvents()
    {
        NetworkManager.Singleton.OnConnectionEvent += HandleConnectionEvent;
    }

    private void UnbindNetworkEvents()
    {
        if (NetworkManager.Singleton == null) return;
        NetworkManager.Singleton.OnConnectionEvent -= HandleConnectionEvent;
    }
    
    private async void OnCreateButtonClicked()
    {
        if (!TryReadRoomName(out string roomName)) return;
        SetButtonsInteractable(false);

        try
        {
            await SignInAsync();
            // 룸 생성
            _session = await CreateSessionAsync(roomName);
            // SessionUI 비활성화.
            HideSessionPanel();
            // 룸 코드 보이기.
            ShowRoomPanel();

        }
        catch (ServicesInitializationException e)    // 유니티 서비스
        {
            Debug.LogError($"SessionUI : 서비스 초기화 실패 - {e.Message}");
            SetButtonsInteractable(true);
        }
        catch (SessionException e)    // 세션
        {
            Debug.LogError($"SessionUI : 방 생성 실패 - {e.Error} / {e.Message}");
            SetButtonsInteractable(true);
        }
        catch (RequestFailedException e)    // 응답
        {
            Debug.LogError($"SessionUI : 로그인 실패 - {e.Message}");
            SetButtonsInteractable(true);
        }
    }

    private async void OnRefreshButtonClicked()
    {
        SetButtonsInteractable(false);

        try
        {
            await SignInAsync();
            IList<ISessionInfo> sessions = await QuerySessionAsync();
            Debug.Log($"SessionUI 방 목록 - {sessions.Count}개");
            // sessions.Count 만큼 버튼 활성화. 정보 바꿔주기
            ShowSessionList(sessions);
        }
        catch (ServicesInitializationException e)
        {
            Debug.LogError($"SessionUI : 서비스 초기화 실패 - {e.Message}");
        }
        catch (SessionException e)
        {
            Debug.LogError($"SessionUI : 방 목록 조회 실패 - {e.Error} / {e.Message}");
        }
        catch (RequestFailedException e)
        {
            Debug.LogError($"SessionUI : 로그인 실패 - {e.Message}");
        }
        
        SetButtonsInteractable(true);
    }

    
    private async void AutoRefresh()
    {
        try
        {
            await SignInAsync();
            IList<ISessionInfo> sessions = await QuerySessionAsync();
            Debug.Log($"SessionUI 방 목록 - {sessions.Count}개");
            // sessions.Count 만큼 버튼 활성화. 정보 바꿔주기
            ShowSessionList(sessions);
        }
        catch (ServicesInitializationException e)
        {
            Debug.LogError($"SessionUI : 서비스 초기화 실패 - {e.Message}");
        }
        catch (SessionException e)
        {
            Debug.LogError($"SessionUI : 방 목록 조회 실패 - {e.Error} / {e.Message}");
        }
        catch (RequestFailedException e)
        {
            Debug.LogError($"SessionUI : 로그인 실패 - {e.Message}");
        }
    }
    

    private async void OnJoinButtonClicked()
    {
        if(!TryReadRoomCode(out string roomCode)) return;
        
        SetButtonsInteractable(false);
        try
        {
            await SignInAsync();
            // 조인 시도
            _session = await MultiplayerService.Instance.JoinSessionByCodeAsync(roomCode);
            ShowRoomPanel();
            HideSessionPanel();
        }
        catch (ServicesInitializationException e)
        {
            Debug.LogError($"SessionUI : 서비스 초기화 실패 - {e.Message}");
            SetButtonsInteractable(true);
        }
        catch (SessionException e)
        {
            Debug.LogError($"SessionUI : 방 참가 실패 - {e.Error} / {e.Message}");
            SetButtonsInteractable(true);
        }
        catch (RequestFailedException e)
        {
            Debug.LogError($"SessionUI : 로그인 실패 - {e.Message}");
            SetButtonsInteractable(true);
        }
    }

    private async Task<ISession> CreateSessionAsync(string roomName)
    {
        SessionOptions options = new();
        options.Name = roomName;
        options.MaxPlayers = _maxPlayerCount;
        
        IHostSession session = await MultiplayerService.Instance.CreateSessionAsync(options.WithRelayNetwork());
        return session;
    }

    private async Task<IList<ISessionInfo>> QuerySessionAsync()
    {
        QuerySessionsOptions options = new();
        options.Count = _listSize;
        // 옵션에 기준을 추가한다
        // FilterField의 IsLocked가 "false"랑 Equal(같으면)
        FilterOption filter = new(FilterField.IsLocked, "false", FilterOperation.Equal);
        options.FilterOptions.Add(filter);

        QuerySessionsResults results = await MultiplayerService.Instance.QuerySessionsAsync(options);
        return results.Sessions;
    }

    private void HandleConnectionEvent(NetworkManager networkManager, ConnectionEventData eventData)
    {
        Debug.Log($"SessionUI : {eventData.EventType}, 클라이언트 {eventData.ClientId}");
    }

    private bool TryReadRoomName(out string roomName)
    {
        roomName = _roomNameInput.text.Trim();
        
        if(!string.IsNullOrEmpty(roomName)) return true;
        
        Debug.LogWarning("SessionUI : 방 이름을 입력하세요"); // 혹은 UI 띄워서 알려주거나
        return false;
    }

    private bool TryReadRoomCode(out string roomCode)
    {
        roomCode = _joinCodeInput.text.Trim();
        if(!string.IsNullOrEmpty(roomCode)) return true;
        
        Debug.LogWarning("Session UI : 방 코드를 입력하세요");
        return false;
    }

    private void ShowSessionList(IList<ISessionInfo> sessions)
    {
        for (int i = 0; i < _sessionButtons.Length; i++)
        {
            bool hasSession = i < sessions.Count;
            _sessionButtons[i].gameObject.SetActive(hasSession);
            if(!hasSession) continue;
            
            // 정보 넣어주기
            SetSessionButton(i, sessions[i]);
        }
    }

    private void SetSessionButton(int index, ISessionInfo info)
    {
        int playerCount = info.MaxPlayers - info.AvailableSlots;
        _sessionButtonTexts[index].text = $"{info.Name} - ({playerCount}/{info.MaxPlayers})";

        string sessionId = info.Id;
        _sessionButtons[index].onClick.RemoveAllListeners();
        // 이벤트 구독을 어디서 해제하고 다시 등록할지 내가 직접 해봐야함
        _sessionButtons[index].onClick.AddListener(() => OnSessionButtonCliked(sessionId));

        // _sessionButtons[index].onClick.AddListener(OnSessionButtonCliked(sessionId));
        // 지금 매개변수로 안들어가니
        // 1. sessionId를 필드 변수에 두고 등록하는 함수의 매개변수를 없애기
        // 2. 람다식
    }

    private async void OnSessionButtonCliked(string sessionId)
    {
        // 지금 이 상황에서 문제점 나중에 다시 로비로 갔을때 버튼 상호작용이 안될수도 있다
        // 그래서 일단 HideSessionPanel에서 다시 true로 변경하고 비활성화로 변경
        SetButtonsInteractable(false);
        try
        {
            _session = await MultiplayerService.Instance.JoinSessionByIdAsync(sessionId);
            ShowRoomPanel();
            HideSessionPanel();
        }
        catch (SessionException e)
        {
            Debug.Log($"SessionUI : 방 참가 실패 - {e.Error} / {e.Message}");
            SetButtonsInteractable(true);
        }
    }
    
    private async Task SignInAsync()
    {
        if (UnityServices.State != ServicesInitializationState.Initialized)
        {
            await UnityServices.InitializeAsync();
        }

        if (!AuthenticationService.Instance.IsSignedIn)
        {
            await AuthenticationService.Instance.SignInAnonymouslyAsync();
            Debug.Log($"SessionUI : 로그인 완료 , PlayerId {AuthenticationService.Instance.PlayerId}");
        }
    }

    private void SetButtonsInteractable(bool isInteractable)
    {
        _createButton.interactable = isInteractable;
        _refreshButton.interactable = isInteractable;
        _joinButton.interactable = isInteractable;

        for (int i = 0; i < _sessionButtons.Length; i++)
        {
            _sessionButtons[i].interactable = isInteractable;
        }
    }
    
    private void CacheComponents()
    {
        _sessionButtonTexts = new TextMeshProUGUI[_sessionButtons.Length];

        for (int i = 0; i < _sessionButtons.Length; i++)
        {
            _sessionButtonTexts[i] = _sessionButtons[i].GetComponentInChildren<TextMeshProUGUI>();
        }
    }

    private void HideSessionPanel()
    {
        SetButtonsInteractable(true);
        _sessionPanel.SetActive(false);
    }

    private void ShowRoomPanel()
    {
        //_roomCodeText.text = $"Room Code : {_session.Code}";
        _roomPanel.Open(_session);   
    }

    private void HandleRoomLeft()
    {
        _session = null;
        _sessionPanel.SetActive(true);
    }

    private void RestoreRoom()
    {
        if (!NetworkManager.Singleton.IsListening) return;

        _session = MultiplayerService.Instance.Sessions.Values.FirstOrDefault();
        if (_session == null) return;
        
        HideSessionPanel();
        ShowRoomPanel();
    }

    
}
