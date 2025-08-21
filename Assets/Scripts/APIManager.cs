using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.Networking;
using System.Collections;
using System.Text;

[System.Serializable]
public class ChoiceMessage {
    public string role;
    public string content;
}

[System.Serializable]
public class Choice {
    public ChoiceMessage message;
}

[System.Serializable]
public class OpenAIResponse {
    public Choice[] choices;
}

public class APIManager : MonoBehaviour {
    [Header("UI References")]
    public TMP_InputField userInput;
    public TMP_Text responseText;

    private string apiUrl = "https://api.openai.com/v1/chat/completions";
    private string apiKey = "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";

    public void OnSendButton() {
        string message = userInput.text;
        if (!string.IsNullOrEmpty(message)) {
            StartCoroutine(SendRequest(message));
        }
    }

    IEnumerator SendRequest(string userMessage) {
        string jsonData = "{\"model\":\"gpt-4o-mini\",\"messages\":[{\"role\":\"user\",\"content\":\"" + userMessage + "\"}]}";

        UnityWebRequest request = new UnityWebRequest(apiUrl, "POST");
        byte[] bodyRaw = Encoding.UTF8.GetBytes(jsonData);
        request.uploadHandler = new UploadHandlerRaw(bodyRaw);
        request.downloadHandler = new DownloadHandlerBuffer();
        request.SetRequestHeader("Content-Type", "application/json");
        request.SetRequestHeader("Authorization", "Bearer " + apiKey);

        yield return request.SendWebRequest();

        if (request.result == UnityWebRequest.Result.Success) {
            string result = request.downloadHandler.text;

            // JSON'u kendi sınıfımıza parse et
            OpenAIResponse response = JsonUtility.FromJson<OpenAIResponse>(result);

            if (response != null && response.choices.Length > 0) {
                responseText.text = response.choices[0].message.content;
            } else {
                responseText.text = "Cevap alınamadı.";
            }
        } else {
            responseText.text = "Hata: " + request.error;
        }
    }
}
