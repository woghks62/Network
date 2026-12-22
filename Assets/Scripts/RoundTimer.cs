using System.Collections;
using System.Collections.Generic;
using TMPro;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;

public class RoundTimer : NetworkBehaviour
{
    [SerializeField] private string _gameSceneName;
    [SerializeField] private string _resultSceneName;
    [SerializeField] private TextMeshProUGUI _timerText;
    [SerializeField] private int _roundSeconds;

    // 서버만 남은 시간 줄이기
    private NetworkVariable<int> _remaioningSeconds = new(0);
    private Coroutine _countdownRoutine;

    public override void OnNetworkSpawn()
    {
        // 아래 서버인지 체크하는 조건문 들어가면 안됨 클라이언트에서 시간 변화가 안타나남
        // if(!IsServer) return;
        
        // 바로 시작이 아니라 -> '특정 조건'이 만족되면 타이머 시작
        // 남은 시간 변하면 -> UI 반영해주기 위해 이벤트 구독 처리
        BindValueEvents();
        InitServerTimer();
        // UI에 시간 초기값 넣어주기
        InitDisplay();
    }

    public override void OnNetworkDespawn()
    {
        StopCountdown();
        UnbindValueEvents();
        UnbindSceneEvents();
    }

    private void InitServerTimer()
    {
        if(!IsServer) return;
        _remaioningSeconds.Value = _roundSeconds;
        // 씬 로드 완료 이벤트 구독
        BindSceneEvents();
    }

    private void BindSceneEvents()
    {
        NetworkManager.SceneManager.OnLoadEventCompleted += HandleLoadEventCompleted;
    }

    private void UnbindSceneEvents()
    {
        if(!IsServer) return;
        if(NetworkManager.SceneManager == null) return;
        NetworkManager.SceneManager.OnLoadEventCompleted -= HandleLoadEventCompleted;
    }

    private void HandleLoadEventCompleted(string sceneName, LoadSceneMode loadSceneMode, List<ulong> clientsCompleted, List<ulong> clientTimeOut)
    {
        if(sceneName != _gameSceneName) return;
        // 카운트다운 코루틴 실행
        StartCountdown();
    }

    private void StartCountdown()
    {
        if(_countdownRoutine != null) return;
        _countdownRoutine = StartCoroutine(CountdownRoutine());
    }

    private void StopCountdown()
    {
        if(_countdownRoutine == null) return;
        StopCoroutine(_countdownRoutine);
        _countdownRoutine = null;
    }
    
    private void BindValueEvents()
    {
        _remaioningSeconds.OnValueChanged += HandleRemainingSecondsChange;
    }

    private void UnbindValueEvents()
    {
        _remaioningSeconds.OnValueChanged -= HandleRemainingSecondsChange;
    }

    private void HandleRemainingSecondsChange(int prev, int curr)
    {
        ShowRemainingSeconds(curr);
    }

    private void ShowRemainingSeconds(int sec)
    {
        _timerText.text = $"Time : {sec}";
    }
    
    private void InitDisplay()
    {
        ShowRemainingSeconds(_remaioningSeconds.Value);
    }

    // 코루틴은 미세하게 오차가 발생함
    // 일단은 코루틴으로 진행
    private IEnumerator CountdownRoutine()
    {
        WaitForSeconds wait = new(1f);

        while (_remaioningSeconds.Value > 0)
        {
            yield return wait;
            _remaioningSeconds.Value--;
        }
        
        _countdownRoutine = null;
        // 결과 씬 로드
        LoadResultScene();
    }

    private void LoadResultScene()
    {
        SceneEventProgressStatus status = NetworkManager.SceneManager.LoadScene(_resultSceneName, LoadSceneMode.Single);
        
        if(status == SceneEventProgressStatus.Started) return;
        Debug.LogWarning($"RoundTimer : 결과 씬 로드 실패 - {status}");
    }
    
    
    
    
    
    
    
    
    
    
    
    
    
    
    
}
