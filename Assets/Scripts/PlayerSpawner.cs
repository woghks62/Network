using System.Collections.Generic;
using Unity.Netcode;
using Unity.Networking.Transport;
using UnityEngine;
using UnityEngine.SceneManagement;

public class PlayerSpawner : NetworkBehaviour
{
    [SerializeField] private string _gameSceneName;
    [SerializeField] private NetworkObject _playerPrefab;
    [SerializeField] private Transform[] _spawnPoints;
    
    private Dictionary<ulong, int> _slotByClient = new();
    
    private Dictionary<ulong, NetworkObject> _spawnedObjects = new();

    public override void OnNetworkSpawn() => BindNetworkEvents();

    public override void OnNetworkDespawn() => UnBindNetworkEvents();

    private void BindNetworkEvents()
    {
        if(!IsServer) return;
        NetworkManager.SceneManager.OnLoadEventCompleted += HandleLoadEventCompleted;
        // 시작 이후 클라이언트가 난입을 하려면
        NetworkManager.OnConnectionEvent += HandleConnectionEvent;
    }

    private void UnBindNetworkEvents()
    {
        if(!IsServer) return;
        NetworkManager.SceneManager.OnLoadEventCompleted -= HandleLoadEventCompleted;
        NetworkManager.OnConnectionEvent -= HandleConnectionEvent;
    }

    private void HandleConnectionEvent(NetworkManager manager, ConnectionEventData data)
    {
        if (data.EventType == ConnectionEvent.ClientConnected)
        {
            SpawnPlayer(data.ClientId);
        }
        else if (data.EventType == ConnectionEvent.ClientDisconnected)
        {
            ReleaseSlot(data.ClientId);
        }
    }

    private void HandleLoadEventCompleted(string sceneName, LoadSceneMode loadSceneMode, List<ulong> clientCompleted, List<ulong> clientTimeOut)
    {
        if (sceneName != _gameSceneName) return;

        foreach (var clientId in clientCompleted)
        {
            SpawnPlayer(clientId);
        }
    }
    
    // 플레이어 스폰
    private void SpawnPlayer(ulong clientId)
    {
        if(_slotByClient.ContainsKey(clientId)) return;

        int slot = FindEmptySlot();

        if (slot == -1)
        {
            Debug.LogWarning($"PlayerSpawner : 빈 스폰지점 없음 - {clientId}");
            return;
        }
        
        _slotByClient.Add(clientId, slot);
        Transform point = _spawnPoints[slot];
        NetworkObject player = Instantiate(_playerPrefab, point.position, point.rotation);
        player.SpawnAsPlayerObject(clientId, false);
        player.GetComponent<PlayerRespawn>().SetSpawnPosition(point.position);
    }
    
    // 빈 슬롯 찾는 기능
    private int FindEmptySlot()
    {
        for (int i = 0; i < _spawnPoints.Length; i++)
        {
            // ..... 찾으면 return;
            if(!_slotByClient.ContainsValue(i)) return i;
        }

        return -1;
    }
    
    // 슬롯을 빈 공간으로 두는 기능
    private void ReleaseSlot(ulong clientId)
    {
        _slotByClient.Remove(clientId);
    }
}
