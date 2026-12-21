using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerAttack : NetworkBehaviour
{
    [SerializeField] private float _fireCooldown;
    [SerializeField] private InputActionReference _attackAction;
    [SerializeField] private NetworkObject _projectilePrefab;
    [SerializeField] private Transform _muzzleTransform;
    public override void OnNetworkSpawn() => InitOwnerAttack();
    public override void OnNetworkDespawn() => ReleaseOwnerAttack();

    private float _nextFireTime;

    private void InitOwnerAttack()
    {
        if(!IsOwner) return;
        ActivateInputActions();
        BindInputEvents();
    }

    private void ReleaseOwnerAttack()
    {
        if(!IsOwner) return;
        DeactivateInputActions();
        UnbindInputEvents();
    }

    private void ActivateInputActions()
    {
        _attackAction.action.Enable();
    }

    private void DeactivateInputActions()
    {
        _attackAction.action.Disable();
    }

    private void BindInputEvents()
    {
        // 공격 키가 눌렸을 때의 기능 바인딩
        _attackAction.action.performed += HandleAttack;
    }

    private void UnbindInputEvents()
    {
        _attackAction.action.performed -= HandleAttack;
    }
    
    // '서버'만 발사체를 생성할 수 있다
    //      -> 키 입력에 대한 반응이되, 로직은 서버에서 처리
    private void HandleAttack(InputAction.CallbackContext obj)
    {
        FireRPC(_muzzleTransform.forward);
    }
    
    [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
    private void FireRPC(Vector3 direction)
    {
        //Debug.Log("FireRPC");
        // 연사 제한에 걸리면 발사 X
        if (!TryUseCooldown()) return;
        
        SpawnProjectile(direction);
    }

    private void SpawnProjectile(Vector3 direction)
    {
        //NetworkObject projectile = Instantiate(_projectilePrefab, direction, Quaternion.identity);
        //projectile.Spawn();

        NetworkObject projectile = _projectilePrefab.InstantiateAndSpawn(
            NetworkManager,
            NetworkManager.ServerClientId,
            false,
            false,
            false,
            _muzzleTransform.position,
            Quaternion.LookRotation(direction)
        );

        projectile.GetComponent<Projectile>().Init(OwnerClientId); 
    }
    
    private bool TryUseCooldown()
    {
        if(Time.time < _nextFireTime) return false;

        _nextFireTime = Time.time + _fireCooldown;
        return true;
    } 
}
