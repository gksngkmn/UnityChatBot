using UnityEngine;
using UnityEngine.Networking;
using TMPro;
using System.Collections;
using System;

public class MicRecorder : MonoBehaviour
{
    public TextMeshProUGUI outputText;  // AI cevabı buraya yazılacak
    public AudioSource audioSource;     // Sesli cevabı oynatacak

    private AudioClip recording;
    private string micDevice;
    private bool isRecording = false;

    // 📌 Seçilen kategori burada tutulacak
    private string selectedDiscipline = "general"; 
    // Varsayılan "general", UI'dan kullanıcı butona basınca değişecek

    // 🎯 UI Butonları burayı çağıracak
    public void SetDiscipline(string discipline)
    {
        selectedDiscipline = discipline.ToLower();
        Debug.Log("📌 Kategori seçildi: " + selectedDiscipline);
    }

    // 🎙️ Basınca kayıt başlasın
    public void StartRecording()
    {
        if (Microphone.devices.Length > 0)
        {
            micDevice = Microphone.devices[0];
            recording = Microphone.Start(micDevice, false, 10, 16000);
            isRecording = true;
            Debug.Log("🎙️ Kayıt başladı...");
        }
        else
        {
            Debug.LogError("❌ Mikrofon bulunamadı!");
        }
    }

    // 🛑 Bırakınca kaydı gönder
    public void StopRecording()
    {
        if (!isRecording) return;

        Microphone.End(micDevice);
        isRecording = false;
        Debug.Log("🛑 Kayıt durdu, backend'e gönderiliyor...");

        byte[] wavData = WavUtility.FromAudioClip(recording); 
        StartCoroutine(SendToChat(wavData));
    }

    IEnumerator SendToChat(byte[] wavData)
    {
        WWWForm form = new WWWForm();
        form.AddBinaryData("file", wavData, "recording.wav", "audio/wav");

        // 📌 KATEGORİYİ BACKEND'E EKLE
        form.AddField("discipline", selectedDiscipline);

        // ⚠️ SUNUCU ADRESİNİ KENDİNE GÖRE AYARLA
        UnityWebRequest req = UnityWebRequest.Post("http://127.0.0.1:8000/chat", form);


        yield return req.SendWebRequest();

        if (req.result == UnityWebRequest.Result.Success)
        {
            ChatResponse resp = JsonUtility.FromJson<ChatResponse>(req.downloadHandler.text);

            // 📝 AI cevabını yazdır
            outputText.text = resp.response_text;

            // 🔊 Ses çal
            byte[] audioBytes = Convert.FromBase64String(resp.response_audio_base64);
            AudioClip audioClip = AudioHelper.ToAudioClipFromWavData(audioBytes, "response");

            if (audioClip == null)
            {
                Debug.LogError("❌ AudioClip oluşturulamadı.");
            }
            else
            {
                audioSource.clip = audioClip;
                audioSource.Play();
                Debug.Log("🎧 Ses çalınıyor...");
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
