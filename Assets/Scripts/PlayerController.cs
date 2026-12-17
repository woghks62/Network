using System;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerController : NetworkBehaviour
{
    [SerializeField] private InputActionReference _moveAction;
    [SerializeField] private float _moveSpeed;
    [SerializeField] private Color _myColor;
    [SerializeField] private Renderer _renderer;
    
    private Vector2 _moveInput;

    public override void OnNetworkSpawn()=> InitOwnerPlayer();

    private void Update() => Move();

    public override void OnNetworkDespawn() => ReleaseOwnerPlayer();
    
    private void InitOwnerPlayer()
    {
        // 자신의 플레이어가 아니면 return
        if(!IsOwner) return;
        // 컬러 변경
        ApplyOwnerColor();
        // 인풋이벤트 활성화 + 바인드
        ActivateInputActions();
        BindInputEvents();
    }
    
    private void ReleaseOwnerPlayer()
    {
        // 자신의 플레이어가 아니면 return
        if(!IsOwner) return;
        // 인풋이벤트 언바인트 + 비활성화
        UnbindInputEvents();
        DeactivateInputActions();
    }

    private void BindInputEvents()
    {
        _moveAction.action.performed += HandleMoveInput;
        _moveAction.action.canceled += HandleMoveInput;
    }

    private void UnbindInputEvents()
    {
        _moveAction.action.performed -= HandleMoveInput;
        _moveAction.action.canceled -= HandleMoveInput;
    }

    private void HandleMoveInput(InputAction.CallbackContext ctx)
    {
        _moveInput = ctx.ReadValue<Vector2>();
    }

    private void Move()
    {
        if(!IsOwner) return;
        Vector3 direction = new Vector3(_moveInput.x, 0, _moveInput.y).normalized;
        transform.position += direction * _moveSpeed * Time.deltaTime;
    }
    
    private void ActivateInputActions()
    {
        _moveAction.action.Enable();
    }

    private void DeactivateInputActions()
    {
        _moveAction.action.Disable();
    }
    
    private void ApplyOwnerColor()
    {
        _renderer.material.color = _myColor;
    }
}
