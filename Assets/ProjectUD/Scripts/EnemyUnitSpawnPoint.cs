using System.Collections;
using System.Collections.Generic;
using UnityEngine;

//public class EnemyUnitSpawnPoint : UnitSpawnPoint
//{
//    private EnemyUnit unit;
//    private ObjectPoolWithList<EnemyUnitSpawnPoint> pool;
//    //public void Initialize(EnemyUnit unit)
//    //{
//    //    base.Initialize();
//    //    this.unit = unit;
//    //}

//    public void Initialize(ObjectPoolWithList<EnemyUnitSpawnPoint> pool)
//    {
//        this.pool = pool;
//    }

//    //protected override void SpawnUnit()
//    //{
//    //    unit.transform.position = transform.position;

//    //    unit.Initialize();
//    //    unit.gameObject.SetActive(true);
//    //    unit.SetUndeadState();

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
