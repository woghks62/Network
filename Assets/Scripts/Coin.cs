using System.Collections;
using Unity.Netcode;
using UnityEngine;

public class Coin : NetworkBehaviour
{
    [SerializeField] private float _lifeTime;
    [SerializeField] private float _rotateSpeed;

    private void OnTriggerEnter(Collider other) => TryCollect(other);
    
    public override void OnNetworkSpawn() => StartLifetime();

    private void TryCollect(Collider other)
    {
        if (!IsServer || !IsSpawned) return;
        if (!other.TryGetComponent(out PlayerStats stat)) return;
        stat.AddScore(1);
        NetworkObject.Despawn();
    }
    
    private void Update()
    {
        gameObject.transform.Rotate(Vector3.up, Time.deltaTime * _rotateSpeed);    
    }
    
    private void StartLifetime()
    {
        if(!IsServer) return;
        StartCoroutine(DespawnAfterLifeTime());
    }
    
    private IEnumerator DespawnAfterLifeTime()
    {
        yield return new WaitForSeconds(_lifeTime);
        NetworkObject.Despawn();
    }
    
    /*
    // 기존대로라면
    private void Start()
    {
        StartCoroutine(DespawnAfterLifeTime());
    }

    private IEnumerator DespawnAfterLifeTime()
    {
        yield return new WaitForSeconds(_lifeTime);
        Destroy(gameObject);
    }
    */
}
