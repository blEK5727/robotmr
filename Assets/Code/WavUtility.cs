using System;
using UnityEngine;

public static class WavUtility {
    public static byte[] FromAudioClip(AudioClip clip) {
        float[] samples = new float[clip.samples * clip.channels];
        clip.GetData(samples, 0);
        int hz  = clip.frequency;
        int ch  = clip.channels;
        int len = samples.Length * 2;
        byte[] wav = new byte[44 + len];

        Buffer.BlockCopy(System.Text.Encoding.UTF8.GetBytes("RIFF"), 0, wav, 0,  4);
        BitConverter.GetBytes(36 + len).CopyTo(wav, 4);
        Buffer.BlockCopy(System.Text.Encoding.UTF8.GetBytes("WAVE"), 0, wav, 8,  4);
        Buffer.BlockCopy(System.Text.Encoding.UTF8.GetBytes("fmt "), 0, wav, 12, 4);
        BitConverter.GetBytes(16).CopyTo(wav, 16);
        BitConverter.GetBytes((short)1).CopyTo(wav,  20);
        BitConverter.GetBytes((short)ch).CopyTo(wav, 22);
        BitConverter.GetBytes(hz).CopyTo(wav,         24);
        BitConverter.GetBytes(hz * ch * 2).CopyTo(wav,28);
        BitConverter.GetBytes((short)(ch * 2)).CopyTo(wav, 32);
        BitConverter.GetBytes((short)16).CopyTo(wav,  34);
        Buffer.BlockCopy(System.Text.Encoding.UTF8.GetBytes("data"), 0, wav, 36, 4);
        BitConverter.GetBytes(len).CopyTo(wav, 40);

        for (int i = 0; i < samples.Length; i++) {
            short s = (short)(Mathf.Clamp(samples[i], -1f, 1f) * 32767f);
            wav[44 + i * 2]     = (byte)(s & 0xff);
            wav[44 + i * 2 + 1] = (byte)((s >> 8) & 0xff);
        }
        return wav;
    }
}