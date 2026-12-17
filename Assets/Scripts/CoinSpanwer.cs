using System.Collections;
using Unity.Netcode;
using UnityEngine;

public class CoinSpanwer : MonoBehaviour
{
    [SerializeField] private float _spawnAreaSize;
    [SerializeField] private Vector3 _gizmoOffset;
    [SerializeField] private NetworkObject _coinPrefab;
    [SerializeField] private float _spawnInterval;
    
    private Coroutine _spawnCoroutine;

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
        float y = Random.Range(-half, half);
        
        NetworkObject coin = Instantiate(_coinPrefab, new Vector3(x, 0.5f, y), Quaternion.identity);
        coin.Spawn();
    }
    
    private void OnDrawGizmos()
    {
        Gizmos.color = Color.orange;
        Vector3 center = transform.position + _gizmoOffset;
        Gizmos.DrawWireCube(center, new Vector3(_spawnAreaSize, 0.1f, _spawnAreaSize));
    }

    
}
