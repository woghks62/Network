using System;
using Firebase.Auth;
using Firebase.Database;
using UnityEngine;

public class DatabaseExample : MonoBehaviour
{
    [ContextMenu("DatabaseTest/Save")]
    private async void Save()
    {
        try
        {
            DatabaseReference dataRef = GetWinsReference();
            await dataRef.SetValueAsync(3);
            Debug.Log("DatabaseExample : 저장 완료");
        }
        catch (Exception e)
        {
            Debug.LogError($"DatabaseExample : 저장 실패 - {e.InnerException?.Message}");
        }
    }

    [ContextMenu("DatabaseTest/Load")]
    private async void Load()
    {
        try
        {
            DatabaseReference dataRef = GetWinsReference();
            DataSnapshot snapshot = await dataRef.GetValueAsync();

            if (!snapshot.Exists)
            {
                Debug.Log("저장된 값 없음");
                return;
            }

            int wins = Convert.ToInt32(snapshot.Value);
            Debug.Log($"DatabaseExample : 로드 완료 - Wins : {wins}");
        }
        catch (Exception e)
        {
            Debug.LogError($"DatabaseExample : 로드 실패 - {e.InnerException?.Message}");
        }
    }

    private DatabaseReference GetWinsReference()
    {
        string userId = FirebaseAuth.DefaultInstance.CurrentUser.UserId;
        DatabaseReference dataRef =
            FirebaseDatabase.DefaultInstance
                .GetReference("users")
                .Child(userId)
                .Child("_wins");

        return dataRef;
    }
}