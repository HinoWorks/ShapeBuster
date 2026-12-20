using UnityEngine;

/// <summary>
/// BGM の音源に付ける増幅。AudioSource の音量は 1 で頭打ちになるので、1 を超える音量（SO_SoundData で 1.5 まで）は、
/// 音源の音量を gain で割って下げておき、ここで gain 倍に戻す。SoundManager が BGM の子の GameObject に付ける。
/// </summary>
[RequireComponent(typeof(AudioSource))]
public class BgmGain : MonoBehaviour
{
    public float gain = 1f;

    void OnAudioFilterRead(float[] data, int channels)
    {
        float g = gain;
        if (g == 1f) return;
        for (int i = 0; i < data.Length; i++)
            data[i] *= g;
    }
}
