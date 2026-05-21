using System.Collections;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

public class NetworkManager : MonoBehaviour
{
    private string url = "https://webhook.site/fe8b24ed-2204-4205-8cb5-e5634520e58b";

    public IEnumerator SendExperiment(ExperimentDTO dto)
    {
        string json = JsonUtility.ToJson(dto);
        byte[] body = Encoding.UTF8.GetBytes(json);

        UnityWebRequest request = new UnityWebRequest(url, "POST");

        request.uploadHandler = new UploadHandlerRaw(body);
        request.downloadHandler = new DownloadHandlerBuffer();

        request.SetRequestHeader("Content-Type", "application/json");
        request.SetRequestHeader("Authorization", "Bearer mock_token_123");

        yield return request.SendWebRequest();

        if (request.result == UnityWebRequest.Result.Success)
            Debug.Log("SEND OK: " + request.downloadHandler.text);
        else
            Debug.LogError("SEND ERROR: " + request.error);
    }
}