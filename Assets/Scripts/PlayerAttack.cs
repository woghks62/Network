using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerAttack : NetworkBehaviour
{
    [SerializeField] private float _fireCooldown;
    [SerializeField] private InputActionReference _attackAction;
    [SerializeField] private NetworkObject _projectilePrefab;

    public override void OnNetworkSpawn() => InitOwnerAttack();
    public override void OnNetworkDespawn() => ReleaseOwnerAttack();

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
        
    }
}
