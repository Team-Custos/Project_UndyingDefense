using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class SpawnGate : MonoBehaviour
{
    [SerializeField] private Transform[] spawnPoints;

    private AudioSource spawnProgressAudio;
    [SerializeField] private AudioClip spawnProgressSfx;


    private void Start()
    {
        spawnProgressAudio = SoundManager.Instance.GetAudioSource();
    }

    public void PlaySpawnProgressSFX()
    {
        SoundManager.Instance.PlayLoopSFX(spawnProgressSfx, transform.position, spawnProgressAudio);
    }

    public void StopSpawnProgressSFX()
    {
        SoundManager.Instance.StopLoopSFX(spawnProgressAudio);
    }

    public Vector3 SetSpawnPosition()
    {
        int randomIndex = Random.Range(0, spawnPoints.Length);

        Vector3 spawnPos = spawnPoints[randomIndex].position;
        return spawnPos;
    }

    private void OnDestroy()
    {
        if (spawnProgressAudio == null || SoundManager.Instance == null)
            return;

        StopSpawnProgressSFX();

        spawnProgressAudio.loop = false;

        spawnProgressAudio.GetComponent<PoolAudioSource>().Activate();

    }
}
