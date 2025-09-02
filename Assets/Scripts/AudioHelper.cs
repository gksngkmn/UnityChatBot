using UnityEngine;
using System;
using System.IO;

public static class AudioHelper
{
    public static AudioClip ToAudioClipFromWavData(byte[] data, string clipName = "clip")
    {
        if (data == null || data.Length < 44)
        {
            Debug.LogError($"WAV verisi çok kısa. Byte uzunluk: {data?.Length}");
            return null;
        }

        try
        {
            using (var ms = new MemoryStream(data))
            using (var reader = new BinaryReader(ms))
            {
                reader.BaseStream.Seek(22, SeekOrigin.Begin);
                ushort channels = reader.ReadUInt16();

                int sampleRate = reader.ReadInt32();

                reader.BaseStream.Seek(34, SeekOrigin.Begin);
                ushort bitsPerSample = reader.ReadUInt16();

                Debug.Log($"WAV HEADER => sampleRate: {sampleRate}, channels: {channels}, bitsPerSample: {bitsPerSample}");

                if (bitsPerSample != 16)
                {
                    Debug.LogError("Desteklenmeyen bit-depth (sadece 16-bit).");
                    return null;
                }

                // "data" chunk'ı bulun
                reader.BaseStream.Seek(12, SeekOrigin.Begin);
                while (new string(reader.ReadChars(4)) != "data")
                {
                    int chunkSize = reader.ReadInt32();
                    reader.BaseStream.Seek(chunkSize, SeekOrigin.Current);
                }

                int dataSize = reader.ReadInt32();
                Debug.Log($"Audio byte count: {dataSize}");

                byte[] rawData = reader.ReadBytes(dataSize);
                int totalSamples = rawData.Length / 2;
                float[] samples = new float[totalSamples];

                for (int i = 0; i < totalSamples; i++)
                {
                    short s = BitConverter.ToInt16(rawData, i * 2);
                    samples[i] = s / 32768f;
                }

                int samplesPerChannel = totalSamples / channels;
                var clip = AudioClip.Create(clipName, samplesPerChannel, channels, sampleRate, false);
                clip.SetData(samples, 0);

                Debug.Log($"AudioClip oluşturuldu: süresi = {clip.length:F2}s, sampleRate = {sampleRate}, channels = {channels}");
                return clip;
            }
        }
        catch (Exception e)
        {
            Debug.LogError("AudioHelper hata: " + e.Message);
            return null;
        }
    }
}
