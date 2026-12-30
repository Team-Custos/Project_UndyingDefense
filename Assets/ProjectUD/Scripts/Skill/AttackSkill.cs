using UnityEngine;
using AttackType = AttackData.AttackType;
using ArmorType = Unit.ArmorType;

public class AttackSkill : SkillBase
{
    [Header("■ Data")]
    [SerializeField] private AttackSkillData data;

    protected static ParticleSystem slashHitVFX;
    protected static ParticleSystem pierceHitVFX;
    protected static ParticleSystem crushHitVFX;
     
    public override SkillData Data => data;


    public void FanAttack(Unit unit, float radius, float angle) //부채꼴 공격
    {
        if (targets == null)
            targets = new Collider[maxTargetCount];


        int targetCount;

        // 모든 대상을 탐색할 때까지 배열 확장 후 재탐색
        while (true)
        {
            targetCount = Physics.OverlapSphereNonAlloc(unit.transform.position, radius, targets, unit.EnemyLayer);

            if (!TryExpandTargetBuffer(targetCount))
                break;
        }

        float half = angle * 0.5f;
        Vector3 forward = unit.transform.forward;

        if (targetCount <= 0)
        {
            Debug.Log("공격 대상 없음");
            return;
        }

        for (int i = 0; i < targetCount; i++)
        {
            if (!targets[i].TryGetComponent(out Unit target))
                continue;

            // unit을 기준으로 적이 있는 방향 계산
            Vector3 dir = target.transform.position - unit.transform.position;
            dir.y = 0f;

            // unit의 정면(forward)과 적을 향한 방향(dir) 사이의 각도를 측정
            float ang = Vector3.Angle(forward, dir);

            // 좌/우 angle/2 (half) 범위 안이면 타격
            if (ang <= half)
            {
                Attack(unit, target);
            }
        }
    }

    


    public void AreaAttack(Unit unit, Unit pivotTarget, float radius, float angle, GameObject vfx) //부채꼴 공격
    {
        if (targets == null)
            targets = new Collider[maxTargetCount];

        int targetCount;

        // 모든 대상을 탐색할 때까지 배열 확장 후 재탐색
        while (true)
        {
            targetCount = Physics.OverlapSphereNonAlloc(pivotTarget.transform.position, radius, targets, unit.EnemyLayer);

            if (!TryExpandTargetBuffer(targetCount))
                break;
        }

        float half = angle * 0.5f;
        Vector3 forward = unit.transform.forward;

        for (int i = 0; i < targetCount; i++)
        {
            if (!targets[i].TryGetComponent(out Unit target))
                continue;

            Vector3 dir = target.transform.position - unit.transform.position;
            dir.y = 0f;

            float ang = Vector3.Angle(forward, dir);

            // 좌/우 angle/2 범위 안이면 타격
            if (ang <= half)
            {
                Attack(unit, target);
            }
        }
    }

    public void AreaAttack(Unit unit, float radius) // 자기 중심 원형 공격
    {
        if (targets == null)
            targets = new Collider[maxTargetCount];

        int targetCount;

        while (true)
        {
            targetCount = Physics.OverlapSphereNonAlloc(unit.transform.position, radius, targets, unit.EnemyLayer);

            if (!TryExpandTargetBuffer(targetCount))
                break;
        }

        for (int i = 0; i < targetCount; i++)
        {
            if (targets[i].TryGetComponent(out Unit target))
            {
                Attack(unit, target);

            }
        }
    }

    public void AreaAttack(Unit unit, Unit pivotTarget, float radius) //원거리 원형 공격
    {
        if (targets == null)
            targets = new Collider[maxTargetCount];

        int targetCount;

        while (true)
        {
            targetCount = Physics.OverlapSphereNonAlloc(pivotTarget.transform.position, radius, targets, unit.EnemyLayer);

            if (!TryExpandTargetBuffer(targetCount))
                break;
        }

        for (int i = 0; i < targetCount; i++)
        {
            if (targets[i].TryGetComponent(out Unit target))
            {
                Attack(unit, target);

            }
        }
    }


    public void AreaAttack(Unit unit, Unit pivotTarget, float radius, GameObject vfx) //원거리 원형 공격
    {
        if (targets == null)
            targets = new Collider[maxTargetCount];

        int targetCount;

        while (true)
        {
            targetCount = Physics.OverlapSphereNonAlloc(pivotTarget.transform.position, radius, targets, unit.EnemyLayer);

            if (!TryExpandTargetBuffer(targetCount))
                break;
        }

        for (int i = 0; i < targetCount; i++)
        {
            if (targets[i].TryGetComponent(out Unit target))
            {
                Attack(unit, target);
                target.AddVFX(vfx, target.transform);
            }
        }
    }





    public void AreaAttack(Unit unit, Unit pivotTarget, float AreaX, float AreaY, float AreaZ)//사각형 공격
    {
        if (targets == null)
            targets = new Collider[maxTargetCount];

        Vector3 center = pivotTarget.transform.position + Vector3.forward * AreaZ * 0.5f;

        Vector3 half = new Vector3(AreaX, AreaY, AreaZ);

        int targetCount;

        while (true)
        {
            targetCount = Physics.OverlapBoxNonAlloc(center, half, targets, Quaternion.identity, unit.EnemyLayer);

            if (!TryExpandTargetBuffer(targetCount))
                break;
        }

        for (int i = 0; i < targetCount; i++)
        {
            if (targets[i].TryGetComponent(out Unit target))
            {
                Attack(unit, target);
            }
        }

    }

    // 유닛이라보는 방향으로 사각형 공격
    public void AreaAttack(Unit unit, float AreaX, float AreaZ)
    {
        if (targets == null)
            targets = new Collider[maxTargetCount];

        // 1. 사각형 중심 계산 (사거리 AreaX의 절반만큼 전방으로)
        Vector3 center = unit.transform.position + unit.transform.forward * (AreaX * 0.5f);

        // 2. 사각형의 절반 크기 설정 (X에 좌우폭 AreaZ, Z에 사거리 AreaX)
        Vector3 half = new Vector3(AreaZ * 0.5f, 0.5f, AreaX * 0.5f);

        int targetCount;

        while (true)
        {
            targetCount = Physics.OverlapBoxNonAlloc(center, half, targets, unit.transform.rotation, unit.EnemyLayer);

            if (!TryExpandTargetBuffer(targetCount))
                break;
        }

        for (int i = 0; i < targetCount; i++)
        {
            if (targets[i].TryGetComponent(out Unit target))
            {
                Attack(unit, target);
            }
        }

    }

    public void AreaProjcetileAttack(Unit unit, float radius, float angle, float yPos,  GameObject projectilePrefab)
    {
        if (targets == null)
            targets = new Collider[maxTargetCount];


        int targetCount;

        while (true)
        {
            targetCount = Physics.OverlapSphereNonAlloc(unit.transform.position, radius, targets, unit.EnemyLayer);

            if (!TryExpandTargetBuffer(targetCount))
                break;
        }

        float half = angle * 0.5f;
        Vector3 forward = unit.transform.forward;

        if (targetCount <= 0)
        {
            Debug.Log("공격 대상 없음");
            return;
        }

        for (int i = 0; i < targetCount; i++)
        {
            if (!targets[i].TryGetComponent(out Unit target))
                continue;

            // unit을 기준으로 적이 있는 방향 계산
            Vector3 dir = target.transform.position - unit.transform.position;
            dir.y = 0f;

            // unit의 정면(forward)과 적을 향한 방향(dir) 사이의 각도를 측정
            float ang = Vector3.Angle(forward, dir);

            // 좌/우 angle/2 (half) 범위 안이면 타격
            if (ang <= half)
            {
                ShootProjectile(unit, target, yPos, projectilePrefab);
            }
        }
    }

    public void ShowVFX(Unit unit, Unit target, GameObject vfxPrefab)
    {
        Vector3 dir = (target.transform.position - transform.position).normalized;
        unit.AddVFX(vfxPrefab, dir, false);
    }


    public void ShowVFX(Unit unit, GameObject vfx)
    {
        unit.AddVFX(vfx, unit.transform, false);
    }

    public void ShowVFX(Unit unit, GameObject vfx, float angle)
    {
        unit.AddVFX(vfx, unit.transform.position, angle);
    }

    public void ApplyVFX(Unit unit, Unit target, GameObject vfxPrefab)
    {
        GameObject vfx = unit.GetVFX(vfxPrefab);
        Vector3 dir = (target.transform.position - unit.transform.position).normalized;

        vfx.transform.forward = dir;
        vfx.transform.position = unit.WeaponTransform.position;
        vfx.SetActive(true);
    }


    public void SelfDestruct(Unit unit, float radius, float hpToTrigger, GameObject BoomEffectPrefab)
    {
        if (unit.IsDead)
            return;

        if (unit.Hp <= unit.UnitStats.maxHp * hpToTrigger * 0.01f && unit.Hp >= 0f)
        {
            if(BoomEffectPrefab != null)
            {
                unit.AddVFX(BoomEffectPrefab.GetComponent<ParticleSystem>());
            }

            if (targets == null)
                targets = new Collider[maxTargetCount];
            int targetCount = Physics.OverlapSphereNonAlloc(unit.transform.position, radius, targets, unit.EnemyLayer);
            for (int i = 0; i < targetCount; i++)
            {
                if (targets[i].TryGetComponent(out Unit target))
                {
                    Attack(unit, target);
                }
            }
            //unit.TakeDamage(9999);
            unit.Die();
        }
    }

    // 유닛 대상 투사체 공격
    public void ShootProjectile(Unit unit, Unit target, GameObject projectilePrefab)
    {
        if (target == null)
            return;

        GameObject projectile = Instantiate(projectilePrefab, unit.transform.position + Vector3.up, unit.transform.rotation);

        float distance = Vector3.Distance(unit.transform.position, target.transform.position);

        if (projectile.TryGetComponent<ArrowCtrl>(out ArrowCtrl arrowCtrl))
        {
            arrowCtrl.SetTarget(target);
            arrowCtrl.SetEvent(() => {
                Attack(unit, target);
            });
            //arrowCtrl.CalculateTime(distance);
            //arrowCtrl.Shoot((target.transform.position - unit.transform.position).normalized);
        }
        if (projectile.TryGetComponent<GranadeCtrl>(out GranadeCtrl granadeCtrl))
        {
            Vector3 targetPos = target.transform.position;
            //projectile.transform.position = this.transform.position;

            granadeCtrl.SetData(data);
            granadeCtrl.SetTargetLayer(unit.EnemyLayer);
            granadeCtrl.SetTargetPos(targetPos);
            granadeCtrl.JumpTowards();
        }
    }

    // 투사체 발사 위치 높이 조정 -> 특정 위치(ex 무기 위치) 에서 발사 가능하게 수정(ex yPos -> transform) 될 수도...
    public void ShootProjectile(Unit unit, Unit target, float yPos, GameObject projectilePrefab)
    {
        if (target == null)
            return;

        GameObject projectile = Instantiate(projectilePrefab, unit.transform.position + Vector3.up * yPos, unit.transform.rotation);

        float distance = Vector3.Distance(unit.transform.position, target.transform.position);

        if (projectile.TryGetComponent<ArrowCtrl>(out ArrowCtrl arrowCtrl))
        {
            arrowCtrl.SetTarget(target);
            arrowCtrl.SetEvent(() => {
                Attack(unit, target);
            });
            //arrowCtrl.CalculateTime(distance);
            //arrowCtrl.Shoot((target.transform.position - unit.transform.position).normalized);
        }
        if (projectile.TryGetComponent<GranadeCtrl>(out GranadeCtrl granadeCtrl))
        {
            Vector3 targetPos = target.transform.position;
            //projectile.transform.position = this.transform.position;

            granadeCtrl.SetData(data);
            granadeCtrl.SetTargetLayer(unit.EnemyLayer);
            granadeCtrl.SetTargetPos(targetPos);
            granadeCtrl.JumpTowards();
        }
    }

    // 성 대상 투사체 공격
    public void ShootProjectile(Unit unit, Fortress fortress, GameObject projectilePrefab)
    {
        GameObject projectile = Instantiate(projectilePrefab, unit.transform.position + Vector3.up, unit.transform.rotation);

        float distance = Vector3.Distance(unit.transform.position, fortress.transform.position);

        if (projectile.TryGetComponent<ArrowCtrl>(out ArrowCtrl arrowCtrl))
        {
            arrowCtrl.SetTarget(fortress);
            arrowCtrl.SetEvent(() => {
                AttackFortress(unit, fortress);
            });
            //arrowCtrl.CalculateTime(distance);
            //arrowCtrl.Shoot((fortress.transform.position - unit.transform.position).normalized);
        }

    }

    public void ShootProjectile(Unit unit, Fortress fortress, float yPos, GameObject projectilePrefab)
    {
        GameObject projectile = Instantiate(projectilePrefab, unit.transform.position + Vector3.up * yPos, unit.transform.rotation);

        float distance = Vector3.Distance(unit.transform.position, fortress.transform.position);

        if (projectile.TryGetComponent<ArrowCtrl>(out ArrowCtrl arrowCtrl))
        {
            arrowCtrl.SetTarget(fortress);
            arrowCtrl.SetEvent(() => {
                AttackFortress(unit, fortress);
            });
            //arrowCtrl.CalculateTime(distance);
            //arrowCtrl.Shoot((fortress.transform.position - unit.transform.position).normalized);
        }

    }


    public void Attack(Unit unit, Unit target)
    {
        // 대상이 죽은 상태거나 비활성화 상태이면(승급 등으로인해) 데미지, 상태 발동 X
        if (target.IsDead || !target.gameObject.activeInHierarchy)
            return;

        float calcDamage = data.Damage;
        float calcCrit = (unit.CritPercent + target.CritVulnerability + data.BonusCritPercent) * 0.01f;

        if (!unit.HasIgnoreDefenseType)
        {
            float randomValue = Random.value * 100f;

            if(randomValue > data.IgnoreDefenseTypePercent)
            {
                if (IsBlocked(target.Armortype))
                {
                    float calcBlockRate = 1f - (0.5f * target.BlockPercent);
                    calcDamage *= calcBlockRate;

                    calcCrit -= 0.5f;

                    if (calcCrit < 0f)
                        calcCrit = 0f;
                }
            }

        }

        calcDamage *= Mathf.Max(0f, unit.AtkMult);      // 공격력 계산
        calcDamage *= Mathf.Max(0f, target.DamageTakenMult);    // 피해량 계산

        //Debug.Log("피해량" + target.DamageTakenMult);
        //Debug.Log("데미지" + calcDamage);


        // 베기, 찌르기, 때리기 경우에만 치명타 계산
        if (data.Info.Type == AttackType.SLASH ||
            data.Info.Type == AttackType.PIERCE ||
            data.Info.Type == AttackType.CRUSH)
        {
            if (unit.HasIgnoreDefenseType)
                Debug.Log("치명타 발생 확률 : " + calcCrit);

            if (Random.Range(0f, 1f) <= calcCrit)
            {
                AddCritVFX(unit, target);
                AddCritSFX(target.transform.position);
                ActivateCriticalEffect(unit, target);
            }
            else
            {
                AddHitVFX(unit, target);
                AddHitSFX(target.transform.position);
            }
        }

        if (unit.HasIgnoreDefenseType)
            Debug.Log(calcDamage);

        target.TakeDamage(calcDamage, unit);

        if(unit.SpecialAbility != null && unit.SpecialAbility.ActiveCondition == SpecialAbility.ActiveType.ATTACK)
        {
            unit.SpecialAbility.Damage = calcDamage;
            unit.ActivateSpecialAbility(SpecialAbility.ActiveType.ATTACK, null);
        }


        if (target.IsDead)
        {
            //Debug.Log("회복 전 체력 : " + unit.Hp);
            unit.ActivateSpecialAbility(SpecialAbility.ActiveType.KILL, null);
            //Debug.Log("회복 후 체력 :" + unit.Hp);
        }

        // 부여 할 상태가 있으면 확률 계산 후 부여
        if (data.EffectPrefab != null)
            ActivateEffect(unit, target);

    }

    public void AttackFortress(Unit unit, Fortress fortress)
    {
        fortress.TakeDamage(unit.Data.Tier);
    }


    private void ActivateCriticalEffect(Unit unit, Unit target)
    {
        if (data.Info.CritEffectPrefab == null)
            return;

        target.AddEffect(data.Info.CritEffectPrefab, target, Vector3.zero);

        //Effect critEffect = null;
        //switch(data.AttackType)
        //{
        //    case AttackType.SLASH:
        //        critEffect = SlashCritEffect;
        //        break;
        //    case AttackType.PIERCE:
        //        critEffect = PierceCritEffect;
        //        break;
        //    case AttackType.CRUSH:
        //        critEffect = CrushCritEffect;
        //        break;
        //}

        //if (target.HasEffect<StunEffect>())
        //{
        //    Debug.Log("Stun 적용중");
        //    return;
        //}
    }

    private void AddHitVFX(Unit unit, Unit target)
    {
        GameObject hitVFX = data.Info.HitVFX;
        if (hitVFX != null)
        {
            //target.AddVFX(hitVFX, unit.transform);
            target.AddVFX(hitVFX, target);
        }

        //ParticleSystem hitVFX = null;
        //switch (data.AttackType)
        //{
        //    case AttackType.SLASH:
        //        hitVFX = SlashHitVFX;
        //        break;
        //    case AttackType.PIERCE:
        //        hitVFX = PierceHitVFX;
        //        break;
        //    case AttackType.CRUSH:
        //        hitVFX = CrushHitVFX;
        //        break;
        //}

        // target.AddVFX(hitVFX, unit.transform.position);
    }

    private void AddCritVFX(Unit unit, Unit target)
    {
        if(data.Info == null)
            return;

        GameObject critVFX = data.Info.CritVFX;
        if (critVFX != null)
        {
            //target.AddVFX(critVFX, unit.transform);
            target.AddVFX(critVFX, target);
        }

        //ParticleSystem critVFX = null;
        //switch (data.AttackType)
        //{
        //    case AttackType.SLASH:
        //        critVFX = SlashCritVFX;
        //        break;
        //    case AttackType.PIERCE:
        //        critVFX = PierceCritVFX;
        //        break;
        //    case AttackType.CRUSH:
        //        critVFX = CrushCritVFX;
        //        break;
        //}
        //target.AddVFX(critVFX, unit.transform.position);
    }
    public void AddHitSFX(Vector3 pos)
    {
        AudioClip[] audios = data.Info.HitSFXClip;

        if(audios.Length > 0)
        {
            AudioClip audio = audios[Random.Range(0, audios.Length)];
            SoundManager.Instance.PlaySFX(audio, pos);
        }
        
    }

    public void AddCritSFX(Vector3 pos)
    {
        SoundManager.Instance.PlaySFX(data.Info.CritSFXClip, pos);
    }

    private bool IsBlocked(ArmorType armorType)
    {
        if(armorType == ArmorType.NONE)
            Debug.Log("방어 타입 없음");

        if (data.Info == null)
            return false;

        return
            (data.Info.Type == AttackType.SLASH && armorType == ArmorType.STEELPLATED) ||
            (data.Info.Type == AttackType.PIERCE && armorType == ArmorType.ANTIPIERCING) ||
            (data.Info.Type == AttackType.CRUSH && armorType == ArmorType.PADDED);
    }

    // 상태 부여 확률 계산
    //private float CalculateAddEffectPercent(Unit unit, Unit target)
    //{
    //    float percent = 0f;

    //    DurationEffect effect = data.InduseEffectPrefab.GetComponent<DurationEffect>();

    //    if (effect.Type == EffectType.CURSE)
    //        percent = CalculateAddCurseEffectPercent(unit.Mental, target.Mental);     // 저주 상태는 멘탈 차이에 따라 발동  
    //    else
    //        percent = data.AddStatusPercent;       // 저주 상태가 아닌 경우는 스킬 자체 확률에 따라 발동

    //    Debug.Log($"{data.name} 상태 부여 확률 : {percent}%");

    //    return percent;
    //}


    // 소환(설치) 형 스킬 -> 생성 위치, 생성 할 객체
    public void GenerateSkill(Vector3 pos, GameObject obj)
    {
        GameObject skillObj = Instantiate(obj, pos, Quaternion.identity);
    }
    public void GenerateSkill(Unit unit, Unit pivotUnit, GameObject obj)
    {
        // 소환물 소환()
        // 소환물을 지정한 위치에 소환
        // 지정된 위치 = 대상의 위치 -> targetUnit or 특정 위치 

        // 스킬 데이터에 있는-> 데미지, 속성

        GameObject skillObj = Instantiate(obj, pivotUnit.transform.position, Quaternion.identity);
        ThunderCloud thunderCloud = skillObj.GetComponent<ThunderCloud>();
        if(thunderCloud != null)
        {
            thunderCloud.Initialize(unit);
        }
    }

    public void SummonThunderCloud(Unit unit, Unit pivotUnit, GameObject obj)
    {
        pivotUnit.AddVFX(obj, pivotUnit.transform);



    }


}
