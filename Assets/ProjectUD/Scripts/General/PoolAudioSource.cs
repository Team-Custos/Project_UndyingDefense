using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PoolAudioSource : MonoBehaviour
{
    private SoundManager soundManager;
    [SerializeField] private AudioSource audioSource;

    public AudioSource Audio => audioSource;

    public void Initialize(SoundManager soundManager)
    {
        this.soundManager = soundManager;
        enabled = false;
    }

    private void Update()
    {
        if (!audioSource.loop && !audioSource.isPlaying)     // 오디오 재생 종료
        {
            enabled = false;
            audioSource.clip = null;
            soundManager.ReturnAudioSource(audioSource);
        }
    }

    public void Activate()
    {
        enabled = true;
    }
}
