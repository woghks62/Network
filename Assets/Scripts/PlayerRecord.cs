using UnityEngine;

[System.Serializable]
public class PlayerRecord
{
    [SerializeField] private string _name;
    [SerializeField] private int _wins;
    [SerializeField] private int _losses;
    
    public string Name => _name;
    public int Wins => _wins;
    public int Losses => _losses;

    public void AddResult(string playerName, MatchResult result)
    {
        _name = playerName;
        if (result == MatchResult.Win) _wins++;
        if(result == MatchResult.Lose) _losses++;
    }
}
