using System.Collections;
using Unity.Netcode;
using UnityEngine;

public class Projectile : NetworkBehaviour
{
    [SerializeField] private float _speed;
    [SerializeField] private float _lifeTime;
    [SerializeField] private int _damage;
    
    private ulong _shooterClientID;

    public override void OnNetworkSpawn() => StartLifetime();
    
    public void Update() => MoveForward();

    private void OnTriggerEnter(Collider other) => TryHit(other);

    public void Init(ulong shooterId)
    {
        _shooterClientID = shooterId;
    }

    private void TryHit(Collider other)
    {
        if(!IsServer || !IsSpawned) return;
        if(other.isTrigger) return;
        
        if (other.TryGetComponent(out PlayerStats stats))
        {
            if(stats.OwnerClientId == _shooterClientID) return;
            stats.TakeDamage(_damage);
            Debug.Log($"{_shooterClientID} 공격-> {stats.OwnerClientId}");
            // 효과 출력 client에서 해도 된다
            // 지금은 서버에서만 호출되기 때문에 Client들은 이펙트가 보이지 않는다
            // 그래서 Rpc를 통해 호출
            other.GetComponent<PlayerHitEffect>().PlayEffectRpc();
        }
        
        NetworkObject.Despawn();
    }

    private void MoveForward()
    {
        if(!IsServer) return;
        transform.position += transform.forward * _speed * Time.deltaTime;
    }

    private void StartLifetime()
    {
        if (!IsServer) return;
        // 코루틴으로 일정 시간 후 파괴하기
        StartCoroutine(DespawnAfterlifetime());
    }

    private IEnumerator DespawnAfterlifetime()
    {
        yield return new WaitForSeconds(_lifeTime);
        if(!IsSpawned) yield break;
        NetworkObject.Despawn();
    }
    
}
