using UnityEngine;
using UnityEngine.Networking;
using TMPro;
using System.Collections;
using System;

 
public class MicRecorder : MonoBehaviour
{
    public TMP_InputField inputField;   // Konuşma sonrası metin buraya
    public TextMeshProUGUI outputText;  // AI cevabı buraya
    public AudioSource audioSource;     // Sesli cevabı oynatacak

    private AudioClip recording;
    private string micDevice;
    private bool isRecording = false;

    // 🎙️ Basınca kayıt başlasın
    public void StartRecording()
    {
        if (Microphone.devices.Length > 0)
        {
            micDevice = Microphone.devices[0];
            recording = Microphone.Start(micDevice, false, 10, 16000);
            isRecording = true;
        }
    }

    // 🛑 Bırakınca kaydı gönder
    public void StopRecording()
    {
        if (!isRecording) return;
        Microphone.End(micDevice);
        isRecording = false;

        byte[] wavData = WavUtility.FromAudioClip(recording); // WavUtility lazım
        StartCoroutine(SendToChat(wavData));
    }

    IEnumerator SendToChat(byte[] wavData)
{
    // Multipart form-data için form oluştur
    WWWForm form = new WWWForm();
    form.AddBinaryData("file", wavData, "recording.wav", "audio/wav");

    UnityWebRequest req = UnityWebRequest.Post("http://127.0.0.1:8000/chat", form);

    yield return req.SendWebRequest();

        if (req.result == UnityWebRequest.Result.Success)
        {
            ChatResponse resp = JsonUtility.FromJson<ChatResponse>(req.downloadHandler.text);

            // Metinleri UI’ye yaz
            inputField.text = resp.input_text;
            outputText.text = resp.response_text;

            // Base64 decode edip ses çal
            // Base64 decode edip ses çal
            byte[] audioBytes = Convert.FromBase64String(resp.response_audio_base64);
            Debug.Log($"🔍 Base64 çözülmüş ses verisi boyutu: {audioBytes.Length} byte");

            AudioClip audioClip = AudioHelper.ToAudioClipFromWavData(audioBytes, "response");

            if (audioClip == null)
            {
                Debug.LogError("❌ AudioClip oluşturulamadı.");
            }
            else
            {
                Debug.Log($"🎧 Ses yüklendi: length = {audioClip.length}, freq = {audioClip.frequency}, channels = {audioClip.channels}");
                audioSource.clip = audioClip;
                Debug.Log("🎧 AudioClip atandı.");
                audioSource.Play();
            }
        }

        else
        {
            Debug.LogError("Chat API hatası: " + req.error);
        }
}

}

[Serializable]
public class ChatResponse
{
    public string input_text;
    public string response_text;
    public string response_audio_base64;
}
