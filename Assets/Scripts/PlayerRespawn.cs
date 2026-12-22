using System;
using Unity.Netcode;
using Unity.Netcode.Components;
using UnityEngine;

public class PlayerRespawn : NetworkBehaviour
{
    private PlayerStats _stats;
    private NetworkTransform _networkTransform;
    private Vector3 _spawnPosition;

    private void Awake() => CacheComponents();
    public override void OnNetworkSpawn() => BindStatEvents();
    public override void OnNetworkDespawn() => UnBindStatEvents();

    public void SetSpawnPosition(Vector3 position)
    {
        _spawnPosition = position;
    }

    private void BindStatEvents()
    {
        if (!IsServer) return;
        _stats.OnDied += HandleDied;
    }

    private void UnBindStatEvents()
    {
        if (!IsServer) return;
        _stats.OnDied -= HandleDied;
    }

    private void HandleDied()
    {
        Respawn();
    }

    private void Respawn()
    {
        _stats.ResetHealth();
        // 스폰 지점으로 옮기기
        TeleportRpc(_spawnPosition);
    }
    
    // RPC로 오너쪽에서 '_spawnPoint'으로 옮긴다.
    [Rpc(SendTo.Owner)]
    public void TeleportRpc(Vector3 position)
    {
        _networkTransform.Teleport(position, Quaternion.identity, transform.localScale);
    }
    
    
    private void CacheComponents()
    {
        _stats = GetComponent<PlayerStats>();
        _networkTransform = GetComponent<NetworkTransform>();
    }
}
