using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using TMPro;
using Unity.Services.Multiplayer;
using UnityEngine;
using UnityEngine.UI;
using Firebase.Auth;

public class RoomPanel : MonoBehaviour
{
    [SerializeField] private string _nameKey = "name";
    [SerializeField] private string _readyKey = "ready";
    [SerializeField] private string _readyTrue = "true";
    [SerializeField] private string _readyFalse = "false";
    
    [SerializeField] private int _minPlayers;   // 최소 시작 플레이어
    [SerializeField] private int _idLength;     // 현재 가상로그인이라 아이디가 길어서 제한하기 위한 수

    [SerializeField] private GameObject _roomPanel;
    [SerializeField] private GameStarter _gameStarter;
    [SerializeField] private TextMeshProUGUI _roomNameText;
    [SerializeField] private TextMeshProUGUI _roomCodeText;
    [SerializeField] private Button _startButton;
    [SerializeField] private Button _leaveButton;
    
    [Header("Player List")] 
    [SerializeField] private GameObject[] _playerRows;
    [SerializeField] private TextMeshProUGUI[] _playerIdTexts;
    [SerializeField] private Button[] _readyButtons;
    [SerializeField] private TextMeshProUGUI[] _redayTexts;
    
    private ISession _session;
    private bool _isSaving;
    private bool _isStarting;
    public event Action OnLeft;

    private void OnEnable() => BindButtonEvents();
    private void OnDisable() => UnbindButtonEvents();
    private void OnDestroy() => UnbindSessionEvents();

    public void Open(ISession session)
    {
        _session = session;
        _isSaving = false;
        _isStarting = false;
        _roomPanel.SetActive(true);
        BindSessionEvents();
        ShowRoom();
        SaveMyName();
    }

    private void BindButtonEvents()
    {
        _startButton.onClick.AddListener(OnStartButtonClicked);
        _leaveButton.onClick.AddListener(OnLeaveButtonClicked);
        foreach (Button btr in _readyButtons)
        {
            btr.onClick.AddListener(OnReadyButtonClicked);
        }
    }

    private void UnbindButtonEvents()
    {
        _startButton.onClick.RemoveListener(OnStartButtonClicked);
        _leaveButton.onClick.RemoveListener(OnLeaveButtonClicked);
        foreach (Button btr in _readyButtons)
        {
            btr.onClick.RemoveListener(OnReadyButtonClicked);
        }
    }

    // 이 2개를 어디서 실행시켜야 할지 고민해봐야한다.
    private void BindSessionEvents()
    {
        _session.Changed += HandleSessionChanged;
    }

    private void UnbindSessionEvents()
    {
        if(_session == null) return;
        _session.Changed -= HandleSessionChanged;
    }

    private void HandleSessionChanged()
    {
        if (_session.State != SessionState.Connected)
        {
            CloseRoom();
            return;
        }
        
        ShowRoom();
    }

    private async void OnStartButtonClicked()
    {
        // if(게임을 시작할 수 있는 상태가 아니라면) return;
        // 여러 가지 상황 (전부 준비 상태가 아닐때, 최소 인원 수 부족, 내가 방장이 아닐때 등등)
        if(!CanStartGame()) return;
        
        _isStarting = true;
        ShowRoom();
        
        try
        {
            // 세션 잠금 (완료될때까지 기다림)
            await LockSessionAsync();
            _gameStarter.GameStart();
        }
        catch (SessionException e)
        {
            // 로그
            Debug.LogError($"RoomPanel : 방 잠금 실패 - {e.Error} / {e.Message}");
            _isStarting = false;
            if(_session != null) ShowRoom();
        }
    }

    private async void OnReadyButtonClicked()
    {
        _isSaving = true;
        ShowRoom();
        
        try
        {
            string value = IsReady(_session.CurrentPlayer) ? _readyFalse : _readyTrue;
            
            // 어떤게 보이는거지???
            // VisibilityPropertyOptions.Member : 방에 들어온 플레이어끼리 보일거냐
            // VisibilityPropertyOptions.Private : 
            // VisibilityPropertyOptions.Public :
            
            PlayerProperty property = new(value, VisibilityPropertyOptions.Member);
            _session.CurrentPlayer.SetProperty(_readyKey, property);

            await _session.SaveCurrentPlayerDataAsync();
            // PlayerProperty로 레디 상태 전달 (완료될때까지 기다림)   
        }
        catch (SessionException e)
        {
            Debug.LogError($"RoomPanel : 준비 상태 저장 실패 - {e.Error} / {e.Message}");
        }

        _isSaving = false;
        if(_session != null) ShowRoom();
    }

    private async void OnLeaveButtonClicked()
    {
        // 특히나 호스트라면 다른 동작들이 동작하지 않아야 함
        // 호스트가 나가기 버튼을 누르고 빠르게 시작을 누르면?
        // 버튼을 다 잠그는 방식으로 직접 실습 진행
        try
        {
            // 나가기 요청 (기다림)
            //      - 클라이언트
            //      - 호스트가 나갈때 방이 터져야 한다는 조건으로 진행
            // 둘의 차이가 있어야 한다
            await LeaveSessionAsync();
            Debug.Log("RoomPanel - 방에서 나감");
             
            CloseRoom();
        }
        catch (SessionException e)
        {
            Debug.LogError($"RoomPanel : 방 나가기 실패 - {e.Error} / {e.Message}");
        }
    }

    private async Task LeaveSessionAsync()
    {
        if (_session.IsHost)
        {
            await _session.AsHost().DeleteAsync();
            return;
        }
        
        // 클라이언트의 경우 아래와 같이 하면 된다.
        await _session.LeaveAsync();
    }
    
    private async Task LockSessionAsync()
    {
        IHostSession host = _session.AsHost();
        host.IsLocked = true;
        await host.SavePropertiesAsync();
        Debug.Log("RoomPanel : 방 잠금");
    }

    private async Task UnlockSessionAsync()
    {
        if(_session == null || !_session.IsHost || !_session.IsLocked) return;
        
        IHostSession host = _session.AsHost();
        host.IsLocked = false;
        await host.SavePropertiesAsync();
        Debug.Log("RoomPanel : 방 잠금 해제");
    }

    private void ShowRoom()
    {
        _roomNameText.text = _session.Name;
        _roomCodeText.text = _session.Code;
        // 플레이어 리스트 최신화.
        ShowPlayers();
        // 버튼 상태 최신화.
        ShowStartButton();
    }

    private void ShowPlayers()
    {
        IReadOnlyList<IReadOnlyPlayer> players = _session.Players;
        
        for (int i = 0; i < _playerRows.Length; i++)
        {
            bool hasPlayer = i < players.Count;
            _playerRows[i].SetActive(hasPlayer);
            if (!hasPlayer) continue;
            
            SetPlayerRow(i, players[i]);
        }
    }

    private void ShowStartButton()
    {
        _startButton.gameObject.SetActive(_session.IsHost);
        _startButton.interactable = CanStartGame();
    }

    private void CloseRoom()
    {
        if(_session == null) return;
        
        UnbindSessionEvents();
        _session = null;
        _roomPanel.SetActive(false);
        OnLeft?.Invoke();
    }

    private void SetPlayerRow(int index, IReadOnlyPlayer player)
    {
        string host = player.Id == _session.Host ? "(Host)" : "";
        _playerIdTexts[index].text = $"{ResolvePlayerName(player)}{host}";
        // _redayTexts[index].text = // 레디 상태인가?에 따라서 다른 텍스트 표기
        _redayTexts[index].text = IsReady(player) ? "Ready" : "Not Ready";
        
        // 플레이어 속성을 바꾸는 건? -> 본인만 할 수 있음
        bool isMine = player.Id == _session.CurrentPlayer.Id;
        _readyButtons[index].interactable = isMine && !_isSaving && !_isStarting;
    }

    private bool IsReady(IReadOnlyPlayer player)
    {
        // 해당 조건문 다시 이해해보기
        if (!player.Properties.TryGetValue(_readyKey, out PlayerProperty property)) return false;
        return property.Value == _readyTrue;
    }

    private bool CanStartGame()
    {
        if(!_session.IsHost || _isStarting || _isSaving) return false;
        return AreAllPlayersReady();
    }

    private bool AreAllPlayersReady()
    {
        IReadOnlyList<IReadOnlyPlayer> players = _session.Players;
        
        if(players.Count < _minPlayers) return false;

        foreach (IReadOnlyPlayer player in players)
        {
            if(!IsReady(player)) return false;
        }
        
        return true;
    }

    private async void SaveMyName()
    {
        _isSaving = true;
        ShowRoom();

        try
        {
            PlayerProperty nameProperty = new(ResolveMyName(), VisibilityPropertyOptions.Member);
            PlayerProperty readyProperty = new(_readyFalse, VisibilityPropertyOptions.Member);
            _session.CurrentPlayer.SetProperty(_nameKey, nameProperty);
            _session.CurrentPlayer.SetProperty(_readyKey, readyProperty);
            await _session.SaveCurrentPlayerDataAsync();
            Debug.Log($"RoomPanel : 이름 저장 - {nameProperty.Value}");
            await UnlockSessionAsync();
        }
        catch(SessionException e)
        {
            Debug.LogError($"RoomPanel : 이름 저장 실패 - {e.Error} / {e.Message}");
        }
        
        _isSaving = false;
        if(_session != null) ShowRoom();
    }

    private string ResolveMyName()
    {
        FirebaseUser user = FirebaseAuth.DefaultInstance.CurrentUser;
        return user == null ? "" : user.DisplayName;
    }

    private string ResolvePlayerName(IReadOnlyPlayer player)
    {
        string shortId = player.Id.Substring(0,_idLength);

        if (!player.Properties.TryGetValue(_nameKey, out PlayerProperty property))
        {
            return shortId;
        }
        
        return string.IsNullOrEmpty(property.Value) ? shortId : property.Value;
    }
}


















