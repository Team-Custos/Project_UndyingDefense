using UnityEngine;

//public class AllyUnitSpawnPoint : UnitSpawnPoint
//{
//    private AllyUnit unit;      // 소환 될 아군 유닛 
//    private ObjectPoolWithList<AllyUnitSpawnPoint> pool;  // 오브 젝트 풀링 시 사용되는 pool -> 초기화 시 spawer에서 등록


//    // 공통 초기화 후, 소환될 아군 유닛 등록
//    //public void Initialize(AllyUnit unit)
//    //{
//    //    base.Initialize();
//    //    this.unit = unit;
//    //}

//    // 최초 생성 시 spawer애서 호출 후 풀 등록
//    public void Initialize(ObjectPoolWithList<AllyUnitSpawnPoint> pool)
//    {
//        this.pool = pool;
//    }

//    // 부모 클래스에서 abstract로 선언한 SpawnUnit()을
//    // 자식 클래스에서 구현
//    //protected override void SpawnUnit()
//    //{
//    //    unit.transform.position = transform.position;

//    //    unit.Initialize();
//    //    unit.gameObject.SetActive(true);
//    //    unit.SetIdleState(unit.WaveManager.IsWaveEnd);
//    //}


//    private void OnDisable()
//    {
//        if (pool == null)
//            return;

//        if (gameObject.activeInHierarchy)
//            gameObject.SetActive(false);

//        pool.Pool.Release(this);
//        pool.List.Remove(this);
//    }
//}
