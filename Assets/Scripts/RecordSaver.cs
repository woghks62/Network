using System.Threading.Tasks;
using Firebase;
using Firebase.Auth;
using Firebase.Database;
using TMPro;
using Unity.Services.Matchmaker.Models;
using UnityEngine;

public class RecordSaver : MonoBehaviour
{
    [SerializeField] private string _userPath = "users";
    [SerializeField] private TextMeshProUGUI _recordText;

    public async void Save(MatchResult result)
    {
        FirebaseUser user = FirebaseAuth.DefaultInstance.CurrentUser;
        
        try
        {
            PlayerRecord rec = await LoadRecordAsync(user.UserId);
            rec.AddResult(user.DisplayName, result);
            // 저장 기능 수행
            await SaveRecordAsync(user.UserId, rec);
            ShowRecord(rec);
            
            Debug.Log($"RecordSaver : 전적 저장 - {rec.Wins}승 / {rec.Losses}패");
        }
        catch (DatabaseException e)
        {
            Debug.LogError($"RecordSaver : 전적 저장 실패 - {e.InnerException?.Message ?? e.Message}");
        }
        catch (FirebaseException e)
        {
            Debug.LogError($"RecordSaver : 전적 저장 실패 - {e.Message}");
        }
    }

    private async Task<PlayerRecord> LoadRecordAsync(string userId)
    {
        DataSnapshot snapshot = await GetUserReference(userId).GetValueAsync();
        if (!snapshot.Exists) return new PlayerRecord();
        
        return JsonUtility.FromJson<PlayerRecord>(snapshot.GetRawJsonValue());
    }
    
    private async Task SaveRecordAsync(string userId, PlayerRecord rec)
    {
        // Json으로 변환
        string json = JsonUtility.ToJson(rec);
        // 래퍼런스에 접근 -> Json 기준으로 저장
        await GetUserReference(userId).SetRawJsonValueAsync(json);
    }

    private void ShowRecord(PlayerRecord rec)
    {
        _recordText.text = $"{rec.Wins} Wins / {rec.Losses} Losses";
    }

    private DatabaseReference GetUserReference(string userId)
    {
        return FirebaseDatabase.DefaultInstance.GetReference(_userPath).Child(userId);
    }
}
