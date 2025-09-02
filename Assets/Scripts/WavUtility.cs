using System;
using System.IO;
using UnityEngine;

public static class WavUtility
{
    const int HEADER_SIZE = 44;

    public static byte[] FromAudioClip(AudioClip clip)
    {
        MemoryStream stream = new MemoryStream();
        int length = 0;

        // write header placeholder
        for (int i = 0; i < HEADER_SIZE; i++)
            stream.WriteByte(0);

        float[] samples = new float[clip.samples];
        clip.GetData(samples, 0);

        short[] intData = new short[samples.Length];
        byte[] bytesData = new byte[samples.Length * 2];

        const float rescaleFactor = 32767;
        for (int i = 0; i < samples.Length; i++)
        {
            intData[i] = (short)(samples[i] * rescaleFactor);
            byte[] byteArr = BitConverter.GetBytes(intData[i]);
            byteArr.CopyTo(bytesData, i * 2);
        }

        
        length = bytesData.Length + HEADER_SIZE;

        stream.Seek(0, SeekOrigin.Begin);

        byte[] riff = System.Text.Encoding.UTF8.GetBytes("RIFF");
        stream.Write(riff, 0, 4);

        byte[] chunkSize = BitConverter.GetBytes(length - 8);
        stream.Write(chunkSize, 0, 4);

        byte[] wave = System.Text.Encoding.UTF8.GetBytes("WAVE");
        stream.Write(wave, 0, 4);

        byte[] fmt = System.Text.Encoding.UTF8.GetBytes("fmt ");
        stream.Write(fmt, 0, 4);

        byte[] subChunk1 = BitConverter.GetBytes(16);
        stream.Write(subChunk1, 0, 4);

        ushort audioFormat = 1;
        byte[] audioFormatBytes = BitConverter.GetBytes(audioFormat);
        stream.Write(audioFormatBytes, 0, 2);

        ushort numChannels = (ushort)clip.channels;
        byte[] numChannelsBytes = BitConverter.GetBytes(numChannels);
        stream.Write(numChannelsBytes, 0, 2);

        byte[] sampleRate = BitConverter.GetBytes(clip.frequency);
        stream.Write(sampleRate, 0, 4);

        byte[] byteRate = BitConverter.GetBytes(clip.frequency * clip.channels * 2);
        stream.Write(byteRate, 0, 4);

        ushort blockAlign = (ushort)(clip.channels * 2);
        stream.Write(BitConverter.GetBytes(blockAlign), 0, 2);

        ushort bps = 16;
        byte[] bitsPerSample = BitConverter.GetBytes(bps);
        stream.Write(bitsPerSample, 0, 2);

        byte[] datastring = System.Text.Encoding.UTF8.GetBytes("data");
        stream.Write(datastring, 0, 4);

        byte[] subChunk2 = BitConverter.GetBytes(bytesData.Length);
        stream.Write(subChunk2, 0, 4);

        stream.Write(bytesData, 0, bytesData.Length);

        return stream.ToArray();
    }

    public static void Save(string filepath, AudioClip clip)
    {
        var bytes = FromAudioClip(clip);
        File.WriteAllBytes(filepath, bytes);
    }
}
