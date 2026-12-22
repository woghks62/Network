using System;
using TMPro;
using Unity.Netcode;
using UnityEngine;

public class PlayerStats : NetworkBehaviour
{
    [SerializeField] private int _defaultHealth;
    
    [SerializeField] private TextMeshProUGUI _scoreText;
    [SerializeField] private TextMeshProUGUI _healthText;
    
    private NetworkVariable<int> _score = new(0);
    private NetworkVariable<int> _health = new();

    
    public event Action OnDied;
    public int Score => _score.Value;
    public int Health => _health.Value;

    public override void OnNetworkSpawn()
    {
        InitStats();
        // Value 변화에 대한 기능 바인딩
        BindStatChanged();
        // 초기화
        InitDisplay();
    }

    public override void OnNetworkDespawn()
    {
        // 바인딩 풀기
        UnBindStatChanged();
    }

    private void InitStats()
    {
        ResetHealth();
    }

    public void ResetHealth()
    {
        if(!IsServer) return;
        _health.Value = _defaultHealth;
        //ShowHealth(_health.Value);
    }

    public void TakeDamage(int damage)
    {
        if(!IsServer) return;
        _health.Value = Mathf.Clamp(_health.Value - damage, 0, _defaultHealth);
        //ShowHealth(_health.Value);
        
        if(_health.Value > 0) return;
        OnDied?.Invoke();
    }

    public void AddScore(int amount)
    {
        if(!IsServer) return;
        
        _score.Value += amount;
    }

    private void BindStatChanged()
    {
        _score.OnValueChanged += HandleScoreChanged;
        _health.OnValueChanged += HandleHealthChanged;
    }

    private void UnBindStatChanged()
    {
        _score.OnValueChanged -= HandleScoreChanged;
        _health.OnValueChanged -= HandleHealthChanged;
    }

    private void HandleScoreChanged(int previous, int current)
    {
        ShowScore(current);
    }

    private void HandleHealthChanged(int previous, int current)
    {
        ShowHealth(current);
    }

    private void InitDisplay()
    {
        ShowScore(Score);    
        ShowHealth(Health);
    }
    
    private void ShowScore(int score)
    {
        _scoreText.text = $"Score: {score}";
    }

    private void ShowHealth(int health)
    {
        _healthText.text = $"Health: {health}";
    }
}
