using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ImmortalityAbility : SpecialAbility
{
    [SerializeField] private float range = 5f;                      // 능력 범위
    [SerializeField] private float healPercent = 10f;         // 회복 되는 Hp 양

    private AllyUnitSpawner allySpawner;

    public override void Initialize(Unit unit)
    {
        base.Initialize(unit);

        EnemyUnit enemy = unit as EnemyUnit;
        if (enemy != null)
        {
            //allySpawner = enemy.AllySpawner;
            allySpawner = enemy.EnemySpawner.AllySpawner;
            allySpawner.onUnitDead += Immortality;

        }

    }

    private void Immortality(Unit target)
    {
        float distance = Vector3.Distance(unit.transform.position, target.transform.position);

        if (distance <= range)
        {
            float hpAmount = target.Maxhp * healPercent * 0.01f;

            unit.RecoveryHp(hpAmount);
            unit.ActivateRecovery();
            Debug.Log("회복량 : " + hpAmount);
            SoundManager.Instance.PlaySFX(audioClip, unit.transform.position);
        }
    }
}
