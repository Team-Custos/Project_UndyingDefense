using System;
using UnityEngine;


// 유닛 소환 로직을 공통 시키기 위한 클래스
public class UnitSpawnPoint : MonoBehaviour
{
    private Unit unit;

    [SerializeField] private float spawnTime = 3f;          // 유닛 소환시 걸리는 시간
    private float timeCheck;
    private bool isUnitSpawned;

    [SerializeField] private ParticleSystem ps;             // 소환 시 재생 될 파티클 -> 파티클 재생이 종료되면 비활성화
    [SerializeField] private AudioClip spawnSFX;            // 소환 효과음

    [SerializeField] private string spawnUnitState;
    private ObjectPoolWithList<UnitSpawnPoint> pool;

    public AudioClip SpawnSFX => SpawnSFX;


    // 소환 시 공통 변수 초기화
    public void Initialize(Unit unit)
    {
        isUnitSpawned = false;
        timeCheck = 0f;
        this.unit = unit;
    }

    public void Initialize(ObjectPoolWithList<UnitSpawnPoint> pool)
    {
        this.pool = pool;
    }

    private void Update()
    {
        if(!isUnitSpawned)
        {
            if (timeCheck < spawnTime)
            {
                timeCheck += Time.deltaTime;
            }
            else
            {   // 시간 경과 완료 -> 유닛 소환

                isUnitSpawned = true;

                SpawnUnit();
            }
        }

        if (ps.isStopped)
        {
            gameObject.SetActive(false);
        }

    }


    private void SpawnUnit()
    {
        unit.transform.position = transform.position;
        unit.Initialize();
        unit.gameObject.SetActive(true);
        unit.SetSpawnState(spawnUnitState);

        //SoundManager.Instance.PlaySFX(spawnSFX, unit.transform.position);
    }

    public void PlaySpawnSFX()
    {
        if(spawnSFX != null)
            SoundManager.Instance.PlaySFX(spawnSFX, transform.position);
    }


    private void OnDisable()
    {
        if (pool == null)
            return;

        if (gameObject.activeInHierarchy)
            gameObject.SetActive(false);

        pool.Pool.Release(this);
        pool.List.Remove(this);
    }
}
