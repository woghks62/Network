using System.Collections;
using Unity.Netcode;
using UnityEngine;

public class CoinSpanwer : NetworkBehaviour
{
    [SerializeField] private float _spawnAreaSize;
    [SerializeField] private Vector3 _gizmoOffset;
    [SerializeField] private NetworkObject _coinPrefab;
    [SerializeField] private float _spawnInterval;
    
    private Coroutine _spawnCoroutine;

    public override void OnNetworkSpawn() => StartSpawning();
    public override void OnNetworkDespawn() => StopSpawning();

    private void StartSpawning()
    {
        if(!IsServer) return;
        // 코루틴 시작 -> _spawnInterval 주기마다 Spawn
        if (_spawnCoroutine != null) return;
        StartCoroutine(SpawnCoinRoutine());
    }

    private void StopSpawning()
    {
        // 코루틴 정지
        if(!IsServer) return;
        if(_spawnCoroutine == null) return;
        StopCoroutine(SpawnCoinRoutine());
        _spawnCoroutine = null;
    }

    private IEnumerator SpawnCoinRoutine()
    {
        while (true)
        {
            yield return new WaitForSeconds(_spawnInterval);
            SpawnCoin();
        }
    }

    private void SpawnCoin()
    {
        float half = _spawnAreaSize / 2;
        float x = Random.Range(-half, half);
        float z = Random.Range(-half, half);
        Vector3 position = new Vector3(x, 0.5f, z);

        _coinPrefab.InstantiateAndSpawn(
            NetworkManager.Singleton,
            NetworkManager.ServerClientId,
            // 다시 로비로 넘어갈때 코인이 살아 있을 이유가 없으니 true
            true,
            false,
            false,
            position,
            Quaternion.identity
            );
    }
    
    private void OnDrawGizmos()
    {
        Gizmos.color = Color.orange;
        Vector3 center = transform.position + _gizmoOffset;
        Gizmos.DrawWireCube(center, new Vector3(_spawnAreaSize, 0.1f, _spawnAreaSize));
    }

    
    /*
    // 현재 게임 씬에 들어와도 서버는 이미 Lobby에서 시작되었기 때문에 호출이 안된
    private void Start() => BindNetworkEvets();
    private void OnDestroy() => UnbindNetworkEvets();

    private void BindNetworkEvets()
    {
        NetworkManager.Singleton.OnServerStarted += HandleServerStarted;
        NetworkManager.Singleton.OnServerStopped += HandleServerStopped;
    }

    private void UnbindNetworkEvets()
    {
        if (NetworkManager.Singleton == null) return;
        NetworkManager.Singleton.OnServerStarted -= HandleServerStarted;
        NetworkManager.Singleton.OnServerStopped -= HandleServerStopped;
    }
    
    private void HandleServerStarted()
    {
        // 코루틴 시작 -> _spawnInterval 주기마다 Spawn
        StartCoroutine(SpawnCoinRoutine());
    }

    private void HandleServerStopped(bool wasHost)
    {
        // 코루틴 정지
        StopCoroutine(SpawnCoinRoutine());
    }
    */
}
