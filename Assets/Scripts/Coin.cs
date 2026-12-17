using System.Collections;
using Unity.Netcode;
using UnityEngine;

public class Coin : NetworkBehaviour
{
    [SerializeField] private float _lifeTime;
    [SerializeField] private float _rotateSpeed;

    public override void OnNetworkSpawn() => StartLifetime();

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
