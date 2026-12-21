using Unity.Netcode;
using UnityEngine;

public class PlayerHitEffect : NetworkBehaviour
{
    [SerializeField] private ParticleSystem particles;
    
    [Rpc(SendTo.ClientsAndHost)]
    public void PlayEffectRpc()
    {
        // 파티클을 활성화
        // 코루틴이나 애니메이션으로 색깔 변경
        particles.Play();
    }
}
