using System.Collections.Generic;
using UltEvents;
using UnityEngine;
using AYellowpaper.SerializedCollections;
using Unity.VisualScripting;

public class EnemyUnitSpawner : MonoBehaviour
{
    [SerializeField] private InGameManager inGameManager;
    //[SerializeField] private UpgradeMenuUI upgradeMenuUI;     // 리팩토링으로 참조없음. 삭제!
    //[SerializeField] private IngameScreenUI ingameScreenUI;   // 리팩토링으로 참조없음. 삭제!
    [SerializeField] private WaveManager waveManager;
    [SerializeField] private WaveDataLoader waveDataLoader;
    [SerializeField] private AllyUnitSpawner allyUnitSpawner;
    [SerializeField] private SpawnGate[] spawnGates;

    private ObjectPoolWithList<UnitSpawnPoint> undeadSpawnPointPool;
    private ObjectPoolWithList<UnitSpawnPoint> enemySpawnPointPool;


    [Header("■ Components")]
    [SerializeField] private Fortress fortress;
    [SerializeField] private UnitDataLoader unitDataLoader;
    [SerializeField] private DurationEffectPool durationEffectPool;
    [SerializeField] private InstantEffectPool instantEffectPool;
    [SerializeField] private VFXObjectPool hitVFXPool;
    [SerializeField] private VFXObjectPool skillVFXPool;
    [SerializeField] private EffectImagePool effectImagePool;

    [Header("■ Options")]
    [SerializeField] private float spawnInterval = 1.5f;
    private float spawnTimer = 1.5f;

    private WaveData curWaveData;


    [SerializeField] private Transform spawnDirection;
    [SerializeField] private AudioClip enmeySpawnSfx;
    [SerializeField] private GameObject undeadSpawnPrefab;
    [SerializeField] private GameObject enemySpawnPrefab;




    private int spawnCount; // 총 스폰 횟수
    private int activateEnemyCount = 0;
    private int spawnDataIndex; // 현재 EnemySpawnData의 인덱스
    private int spawnDataEnemyCount; // 현재 EnemySpawnData의 스폰 횟수.
    private bool isSpawnEnd = true;
    private bool isWaitingForSpawn = false;
    private float bonusGoldPercent = 0f; // 적 처치시 추가 골드 획득 퍼센트


    private Dictionary<EnemyUnitData, ObjectPoolWithList<EnemyUnit>> poolDic =
        new Dictionary<EnemyUnitData, ObjectPoolWithList<EnemyUnit>>();

    public ObjectPoolWithList<UnitSpawnPoint> UndeadSpawnPointPool => undeadSpawnPointPool;

    public AllyUnitSpawner AllySpawner => allyUnitSpawner;
    public bool IsSpawnEnd => isSpawnEnd;
    public int ActivateEnemyCount => activateEnemyCount;

    public UltEvent<Unit> onUnitDead;

    private void Start()
    {
        undeadSpawnPointPool = new ObjectPoolWithList<UnitSpawnPoint>(CreateUndeadSpawnPoint);
        enemySpawnPointPool = new ObjectPoolWithList<UnitSpawnPoint>(CreateEnemySpawnPoint);
    }


    private void Update()
    {
        if(!isWaitingForSpawn)
            return;

        if (!isSpawnEnd)
        {
            if (!inGameManager.IsGameStart) // 게임 종료시 스폰 정지
                return;

            spawnTimer -= Time.deltaTime;
            if (spawnTimer <= 0)
            {

                //WaveData waveData = waveManager.GetWaveData(waveManager.CurWave);
                EnemyUnitData enemyData = waveDataLoader.GetEnemyUniData(waveManager.CurWave - 1, spawnDataEnemyCount);
                
                Vector3 pos = Vector3.zero;

                if (waveDataLoader.WaveDataList[waveManager.CurWave - 1][spawnDataEnemyCount].pos == "A")
                {
                    pos = spawnGates[0].SetSpawnPosition();

                    //randIndex = Random.Range(0, aSpawnPoints.Length);
                    //pos = aSpawnPoints[randIndex].position;
                }
                else
                {
                    pos = spawnGates[1].SetSpawnPosition();
                }
                    

                EnemyUnit enmey = SpawnEnemy(enemyData);


                UnitSpawnPoint spawnPoint = enemySpawnPointPool.Pool.Get();

                spawnPoint.transform.position = pos; 

                spawnPoint.gameObject.SetActive(true);
                spawnPoint.Initialize(enmey);

                //enemySpawnVfx.transform.position = pos;
                //enemySpawnVfx.gameObject.SetActive(true);
                //enemySpawnVfx.Play();

                spawnDataEnemyCount++;
                spawnCount++;

                

                if (waveDataLoader.WaveDataList[waveManager.CurWave - 1].Count <= spawnDataEnemyCount)
                {
                    spawnDataEnemyCount = 0;
                    //enemySpawnVfx.gameObject.SetActive(false);
                    isSpawnEnd = true;
                    spawnTimer = 0f;

                    for (int i = 0; i < spawnGates.Length; i++)
                    {
                        spawnGates[i].StopSpawnProgressSFX();
                        Debug.Log("스폰 진행음 종료");
                    }
                }
                else
                {
                    spawnTimer = waveDataLoader.WaveDataList[waveManager.CurWave - 1][spawnDataEnemyCount].interval;
                }




            }
        }
        else
        {
            if (activateEnemyCount <= 0)
            {
                waveManager.SetWaveEnd();
                isWaitingForSpawn = false;
            }

        }
    }

    //private UnitSpawnPoint CreateSpawnPoint()
    //{
    //    GameObject obj = Instantiate(spawnPointPrefab);
    //    obj.SetActive(false);
    //    UnitSpawnPoint spawnPoint = obj.GetComponent<UnitSpawnPoint>();
    //    spawnPoint.Initialize(spawnPointPool);

    //    return spawnPoint;
    //}

    private EnemyUnit CreateEnemyUnit(EnemyUnitData data)
    {
        GameObject obj = Instantiate(data.Prefab);
        obj.SetActive(false);
        if (obj.TryGetComponent(out EnemyUnit enemy))
        {
            Unit unit = enemy.GetComponent<Unit>();

            UnitStats unitStats = unitDataLoader.GetUnitDataById(unit.UnitId);
            unit.SetUnitStats(unitStats);

            enemy.Initialize(data, poolDic[data], fortress, this);
            enemy.SetDurationEffectPool(durationEffectPool);
            enemy.SetInstantEffectPool(instantEffectPool);
            enemy.SetEffectImagePool(effectImagePool);
            enemy.SetHitVFXPool(hitVFXPool, skillVFXPool);
            return enemy;
        }
        else
        {
            return null;
        }
    }

    //public void SpawnEnemy(EnemyUnitData data, Vector3 pos)
    //{
    //    if (!poolDic.ContainsKey(data))
    //        poolDic.Add(data, new ObjectPoolWithList<EnemyUnit>(() => CreateEnemyUnit(data)));

    //    EnemyUnit enemyUnit = poolDic[data].Pool.Get();
    //    poolDic[data].List.Add(enemyUnit);

    //    Unit unit = enemyUnit.GetComponent<Unit>();

    //    enemyUnit.transform.position = pos;
    //    enemyUnit.transform.forward = spawnDirection.forward;
    //    enemyUnit.Initialize(fortress.GetPosition(spawnCount));
    //    enemyUnit.gameObject.SetActive(true);
    //    SoundManager.Instance.PlaySFX(enmeySpawnSfx, enemyUnit.transform.position);

    //    activateEnemyCount++;
    //}

    public EnemyUnit SpawnEnemy(EnemyUnitData data)
    {
        if (!poolDic.ContainsKey(data))
            poolDic.Add(data, new ObjectPoolWithList<EnemyUnit>(() => CreateEnemyUnit(data)));

        EnemyUnit enemyUnit = poolDic[data].Pool.Get();
        poolDic[data].List.Add(enemyUnit);

        Unit unit = enemyUnit.GetComponent<Unit>();
        enemyUnit.transform.forward = spawnDirection.forward;
        enemyUnit.Initialize(fortress.GetPosition(spawnCount));
        enemyUnit.gameObject.SetActive(false);
        SoundManager.Instance.PlaySFX(enmeySpawnSfx, enemyUnit.transform.position);


        activateEnemyCount++;

        return enemyUnit;
    }

    public void OnEnemyDead(EnemyUnitData enmeyUnitData, EnemyUnit enemyUnit)
    {
        poolDic[enmeyUnitData].List.Remove(enemyUnit);
        activateEnemyCount--;


        float bonusGold = enmeyUnitData.Gold * (1f + bonusGoldPercent);

        inGameManager.SetGold(bonusGold, true);
        //ingameScreenUI.SetspawnBtnPriceTextColor();
        //upgradeMenuUI.UpdateUpgradeCostTxt();       // 삭제 예정 코드
        //upgradeMenuUI.UpdateCostTxtColor(inGameManager.inGameGold);         // 리팩토링 코드


    }

    public void OnEnemyDead()
    {
        activateEnemyCount--;

        //if (totalMonCount <= 0 && isSpawnEnd)
        //{
        //    isSpawnEnd = false;
        //    isWaveEnd = true;

        //    //inGameManager.SetGold(waveData[curWave - 1].Reward, true);

        //    curWave++;
        //}
    }


    public void StartSpawn(WaveData waveData)
    {
        curWaveData = waveData;
        isSpawnEnd = false;
        isWaitingForSpawn = true;

        for(int i = 0; i < spawnGates.Length; i++)
        {
            spawnGates[i].PlaySpawnProgressSFX();
            Debug.Log("스폰 진행음 재생");
        }
    }

    public void StopActivateEnemy()
    {
        foreach (var kvp in poolDic)
        {
            foreach (var enemyUnit in kvp.Value.List)
            {
                if (enemyUnit != null)
                    enemyUnit.StopUnit();
            }
        }
    }



    // 적 처치시 얻는 골드 변화량 적용 함수
    //public void AddGoldBonusPercent(float percent)
    //{
    //    bonusGoldPercent += percent * 0.01f;
    //}

    private UnitSpawnPoint CreateUndeadSpawnPoint()
    {
        GameObject obj = Instantiate(undeadSpawnPrefab);
        obj.SetActive(false);
        UnitSpawnPoint spawnPoint = obj.GetComponent<UnitSpawnPoint> ();
        spawnPoint.Initialize(undeadSpawnPointPool);

        return spawnPoint;
    }

    private UnitSpawnPoint CreateEnemySpawnPoint()
    {
        GameObject obj = Instantiate(enemySpawnPrefab);
        obj.SetActive(false);
        UnitSpawnPoint spawnPoint = obj.GetComponent<UnitSpawnPoint>();
        spawnPoint.Initialize(enemySpawnPointPool);

        return spawnPoint;
    }

}