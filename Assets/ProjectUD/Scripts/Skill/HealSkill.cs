using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class HealSkill : SkillBase
{
    [Header("■ Data")]
    [SerializeField] private HealSkillData data; // 스킬 데이터
    public override SkillData Data => data; // 스킬 데이터


    public void AreaSkill(Unit unit, Unit pivotTarget, float radius) //원형 공격
    {
        if (targets == null)
            targets = new Collider[maxTargetCount];

        int targetCount;

        while (true)
        {
            targetCount = Physics.OverlapSphereNonAlloc(
                pivotTarget.transform.position, radius,
                targets, unit.EnemyLayer);

            if (!TryExpandTargetBuffer(targetCount))
                break;
        }

        for (int i = 0; i < targetCount; i++)
        {
            if (targets[i].TryGetComponent(out Unit target))
            {
                ActivateSkill(target);
            }
        }
    }

    public void ActivateSkill(Unit target)
    {
        target.TakeDamage(-1 * (target.UnitStats.maxHp * 0.01f * data.HealAmountPercent), null);
    }
}
