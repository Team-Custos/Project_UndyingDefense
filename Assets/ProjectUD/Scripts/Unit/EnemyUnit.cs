using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

public class EnemyUnit : Unit
{

    private enum State
    {
        COMAT_IDLE,
        Undead_SPAWN,
        RUN,
        GENERALSKILL,
        SPECIALSKILL,
        STUN,
        FORTRESSSKILL,
        DEAD,

        GeneralSkillReady,
        SpecialSkillReady,
        FortressSkillReady,
    }

    public enum TargetingType    //유닛의 타겟 선정 방식.
    {
        NEAR,           // 가까운 적
        LOWHP,          // HP가 낮은 적
        HIGHTIER        // 티어가 높은 적
    }


    private enum Mission
    {
        SIEGE,
        FIGHTER,
    }

    private EnemyUnitData data;
    private ObjectPoolWithList<EnemyUnit> pool;
    private EnemyUnitSpawner enemySpawner;
    //private AllyUnitSpawner allySpawner;

    private State state;
    //private AIStance aiStance;
    [SerializeField] private Mission mission;

    private Fortress fortress;
    private Vector3 fortressPos;

    // 시즈 모드 유닛을 향해 갈때 사용하는 변수
    //private Vector3 targetPos;
    //[SerializeField] private  bool hasTargetPos = false;

    private ExecutionEffect executionEffect;
    private bool hasExecutionMark = false;
    public bool HasExecutionMark => hasExecutionMark;

    //private bool isAttackinFortress = false;

    public override UnitData Data => data;
    public EnemyUnitSpawner EnemySpawner => enemySpawner;
    //public AllyUnitSpawner AllySpawner => allySpawner;

    [SerializeField] private AudioClip[] enemyDeadSFX;

    protected static GameObject coinDropVFX;

    protected static GameObject warCryVFX;

    //protected static AudioClip[] EnemyDeadSFX
    //{
    //    get
    //    {
    //        if (enemyDeadSFX == null)
    //        {
    //            enemyDeadSFX = Resources.LoadAll<AudioClip>("Sound/SFX/효과음/캐릭터/DeathSFX/EnemyDeath");
    //        }
    //        return enemyDeadSFX;
    //    }
    //}

    protected static GameObject CoinDropVFX
    {
        get
        {
            if (coinDropVFX == null)
            {
                coinDropVFX = Resources.Load<GameObject>("Prefabs/VFX/UnitDeath/vfx_coinReward");
            }
            return coinDropVFX;
        }
    }

    protected static GameObject WarCryVFX
    {
        get
        {
            if (warCryVFX == null)
            {
                warCryVFX = Resources.Load<GameObject>("Prefabs/VFX/WarCry/vfx_warCry");
            }
            return warCryVFX;
        }
    }


    public void Initialize(EnemyUnitData data, ObjectPoolWithList<EnemyUnit> pool, Fortress fortress, EnemyUnitSpawner enemySpawner)
    {
        this.data = data;
        this.pool = pool;
        this.fortress = fortress;
        this.enemySpawner = enemySpawner;
    }

    public void Initialize(Vector3 fortressPos)
    {
        Initialize();
        this.fortressPos = fortressPos;
    }

    public override void Initialize()
    {
        base.Initialize();
        navAgent.enabled = true;
        navAgent.avoidancePriority = 1;
        //isAttackinFortress = false;
    }



    protected override void Update()
    {
        //base.Update();

        if (isStop)
            return;
            
        intervalCheck -= Time.deltaTime;

        if (isDeferredState)
        {
            deferredStateDurationCheck -= Time.deltaTime;
            if (deferredStateDurationCheck <= 0f)
            {
                targetUnit = null;
                isDeferredState = false;
                deferredStateDurationCheck = deferredStateDuration;
                deferredStateObj.SetActive(false);
            }
        }

        switch (state)
        {
            case State.Undead_SPAWN:
                {
                    if (stateDuration <= 0f)
                        return;

                    if (stateDurationCheck < stateDuration)
                    {
                        stateDurationCheck += Time.deltaTime;
                    }
                    else
                    {
                        InitializeStateDuration();

                        state = State.COMAT_IDLE;
                    }

                    break;
                }
            case State.GeneralSkillReady:
            case State.SpecialSkillReady:
            case State.FortressSkillReady:
                {
                    if (targetUnit != null && targetUnit != this)
                        LookAt(targetUnit.transform.position);

                    if (stateDuration <= 0f)
                        return;

                    if (stateDurationCheck < stateDuration)
                    {
                        stateDurationCheck += Time.deltaTime;
                    }
                    else
                    {
                        skillEffectActivationTime -= stateDuration;

                        InitializeStateDuration();

                        if(state == State.FortressSkillReady)
                            UseFortressSkill();
                        else
                            UseSkill(currentSkill, targetUnit);

                    }

                    break;
                }

            case State.GENERALSKILL:
            case State.SPECIALSKILL:
                {
                    if (targetUnit != null && targetUnit != this)
                        LookAt(targetUnit.transform.position);

                    if (stateDuration <= 0f)
                        return;

                    SkillBase skill = currentSkill;
                    if (skill != null)
                    {
                        if (stateDurationCheck >= skillEffectActivationTime && !isSkillEffectAlreadyActivated)
                        {
                            isSkillEffectAlreadyActivated = true;
                            ActivateSkillEffect(skill, targetUnit);

                            // 효과 발동 이후, 현재 스킬의 대상이 아군 또는 자기 자신이면
                            SkillBase.TargetType skillTargetType = skill.GetTargetType();
                            if (skillTargetType == SkillBase.TargetType.ALLY ||
                                skillTargetType == SkillBase.TargetType.SELF)
                            {
                                // 대상을 초기화
                                targetUnit = null;
                            }
                        }
                    }

                    // 아직 공격 애니메이션의 길이를 받지 못했다면,
                    // 이번 Update에서는 아래의 타이머 증가 X
                    //if (stateDuration <= 0f)
                    //    return;

                    if (stateDurationCheck < stateDuration)
                    {
                        stateDurationCheck += Time.deltaTime;
                    }
                    else
                    {
                        // 스킬 발동이 종료된 후, 애니메이션이 조건없이 전환된다.
                        // 애니메이션 속도가 공격 속도의 영향을 받아 1f 아닌 경우가 존재하므로
                        // 애니메이션 속도는 1f로 초기화되어야 한다.
                        modelAnimator.SetFloat("animationSpeed", 1f);

                        InitializeStateDuration();



                        currentSkill = null;
                        state = State.COMAT_IDLE;
                    }

                    break;
                }

            case State.FORTRESSSKILL:
                {

                    if(stateDuration <= 0f)
                        return;

                    SkillBase skill = GetGeneralSkill();

                    if (skill != null)
                    {
                        if (stateDurationCheck >= skillEffectActivationTime && !isSkillEffectAlreadyActivated)
                        {
                            isSkillEffectAlreadyActivated = true;
                            ActivateFortressSkil();
                        }
                    }


                    if (stateDurationCheck < stateDuration)
                    {
                        stateDurationCheck += Time.deltaTime;
                    }
                    else
                    {
                        //isAttackinFortress = false;

                        modelAnimator.SetFloat("animationSpeed", 1f);
                        InitializeStateDuration();


                        state = State.COMAT_IDLE;
                    }

                    break;
                }

            //case State.BATTLECRY:
            case State.DEAD:
                {
                    if (stateDuration <= 0f)
                        return;

                    modelAnimator.SetBool("isRunning", false);

                    if (stateDurationCheck < stateDuration)
                    {
                        stateDurationCheck += Time.deltaTime;
                    }
                    else
                    {
                        InitializeStateDuration();

                        enemySpawner.onUnitDead?.Invoke(this);

                        gameObject.SetActive(false);
                        pool.Pool.Release(this);

                        state = State.COMAT_IDLE;
                    }
                    break;
                }

            case State.COMAT_IDLE:
                {
                    if (navAgent.enabled && navAgent.velocity.magnitude > 0f)
                    {
                        state = State.RUN;
                        modelAnimator.SetBool("isRunning", true);
                    }
                    else
                    {
                        if (targetUnit != null && targetUnit != this)
                            LookAt(targetUnit.transform.position);
                    }
                    UpdateMode();
                }
                break;
            case State.RUN:
                {
                    if (!navAgent.enabled || navAgent.velocity.magnitude <= 0f)
                    {
                        //if (navAgent.enabled)
                        //{
                        //    navAgent.enabled = false;
                        //    navObstacle.enabled = true;
                        //}

                        state = State.COMAT_IDLE;
                        modelAnimator.SetBool("isRunning", false);
                    }

                    UpdateMode();
                }
                break;
        }
    }

    private void UpdateMode()
    {
        if (isDeferredState)
            return;


        switch (mission)
        {
            case Mission.SIEGE:
                {
                    float distance = Vector3.Distance(transform.position, fortressPos);
                    float range = GeneralSkill.Data.Range;

                    if (distance <= range)
                    {
                        if(intervalCheck <= 0f)
                        {
                            SkillBase generalSkill = GetGeneralSkill();
                            if (generalSkill != null)
                                ReadyToUseFortressSkill();
                        }

                        
                        return;
                    }

                    NavMesh.CalculatePath(transform.position, fortressPos, navAgent.areaMask, path);

                    if (path.status != NavMeshPathStatus.PathComplete)
                    {
                        SearchReachableTargets(unitStats.sightRange, enemyLayer);
                        if (targets.Count > 0)
                        {
                            if (intervalCheck > 0f)
                                return;

                            if(currentSkill == null)
                                currentSkill = GetAvailableSkill();

                             if (currentSkill != null)
                             {
                                 SkillBase.TargetType skillTargetType = currentSkill.GetTargetType(); // 스킬 대상 종류 확인

                                 switch (skillTargetType)
                                 {
                                     case SkillBase.TargetType.NONE:
                                         {
                                            ReadyToUseSkill(currentSkill, null);
                                            //UseSkill(currentSkill, null);
                                             break;
                                         }
                                    case SkillBase.TargetType.SELF:
                                        {
                                            targetUnit = this;
                                            ReadyToUseSkill(currentSkill, this);
                                            //UseSkill(currentSkill, this);
                                            break;
                                        }
                                    case SkillBase.TargetType.ALLY:     // 탐색 -> 스킬 발동 or 이동
                                         {
                                             if (targetUnit is AllyUnit)
                                                 targetUnit = null;  // 공격 스킬 대상 초기화

                                             if (IsTargetValid(targetUnit, allyLayer)) // 기존 대상 유효
                                             {
                                                 if (IsTargetInAttackRange(targetUnit, currentSkill.Data.Range))
                                                 {
                                                    ReadyToUseSkill(currentSkill, targetUnit);
                                                    //UseSkill(currentSkill, targetUnit);
                                                 }
                                                 else
                                                 {
                                                     if (!IsPathBlocked(targetUnit))
                                                     {
                                                         MoveToTargetUnit(targetUnit);
                                                     }
                                                     else
                                                     {
                                                         SetDeferredState();
                                                     }
                                                 }
                                             }
                                             else    // 처음 탐색
                                             {
                                                SearchReachableTargets(unitStats.sightRange, allyLayer);
                                                targetUnit = SearchTargetInTargets(currentSkill);
                                                //hasTargetPos = false;

                                                if (targetUnit != null)
                                                 {
                                                     if (IsTargetInAttackRange(targetUnit, currentSkill.Data.Range))
                                                     {
                                                        ReadyToUseSkill(currentSkill, targetUnit);
                                                        //UseSkill(currentSkill, targetUnit);
                                                    }
                                                     else
                                                     {
                                                         MoveToTargetUnit(targetUnit);
                                                     }
                                                 }
                                             }

                                             break;
                                         }
                                     case SkillBase.TargetType.ENEMY:
                                         {
                                             if (IsTargetValid(targetUnit, enemyLayer))
                                             {
                                                 if (!IsTargetInRange(targetUnit, unitStats.sightRange))
                                                 {
                                                     // 범위 밖에 있음 -> 판단 유예 상태로
                                                     SetDeferredState();
                                                    Debug.Log("시야 범위 밖");
                                                     return;
                                                 }

                                                 if (IsTargetInAttackRange(targetUnit, currentSkill.Data.Range)) // 스킬 사거리내 존재
                                                 {
                                                    ReadyToUseSkill(currentSkill, targetUnit);
                                                    //UseSkill(currentSkill, targetUnit);
                                                 }
                                                 else // 스킬 사거리 < 대상과 거리 < 시야 사거리
                                                 {
                                                     if (IsPathBlocked(targetUnit))   // 이동 가능 여부 확인
                                                     {
                                                        Debug.Log("이동 불가");
                                                        SetDeferredState();
                                                     }
                                                     else
                                                     {
                                                         MoveToTargetUnit(targetUnit);
                                                     }
                                                 }
                                             }
                                             else      // 새 대상 탐색
                                             {
                                                //hasTargetPos = false;
                                                //SearchReachableTargets(unitStats.sightRange, enemyLayer); // 이동 가능한 대상 탐색
                                                targetUnit = SearchTargetInTargets(currentSkill);
                                                if (targetUnit != null)
                                                {
                                                    if (IsTargetInAttackRange(targetUnit, currentSkill.Data.Range))
                                                    {
                                                        ReadyToUseSkill(currentSkill, targetUnit);
                                                        //UseSkill(currentSkill, targetUnit);
                                                    }
                                                    else
                                                    {
                                                        MoveToTargetUnit(targetUnit);
                                                    }
                                                }
                                                else
                                                {
                                                    currentSkill = null;
                                                    ForceMoveTo(fortressPos);
                                                    //hasTargetPos = false;
                                                }

                                             }

                                             break;
                                         }
                                 }
                             }
                             else
                                SetDeferredState();

                        }
                        else
                        {
                            ForceMoveTo(fortressPos);
                        }
                    }
                    else
                    {   // 길 뚫림

                        targetUnit = null;

                        if (navAgent.isStopped)
                            navAgent.isStopped = false;

                        navAgent.SetPath(path);
                    }

                    
                    break;
                }

            case Mission.FIGHTER:
                {
                    SearchReachableTargets(unitStats.sightRange, enemyLayer);
                    if (targets.Count > 0)
                    {
                        if (intervalCheck > 0f)
                            return;

                        if (currentSkill == null)
                            currentSkill = GetAvailableSkill();

                        if (currentSkill != null)
                        {
                            SkillBase.TargetType skillTargetType = currentSkill.GetTargetType(); // 스킬 대상 종류 확인

                            switch (skillTargetType)
                            {
                                case SkillBase.TargetType.NONE:
                                    {
                                        ReadyToUseSkill(currentSkill, null);
                                        //UseSkill(currentSkill, null);
                                        break;
                                    }
                                case SkillBase.TargetType.SELF:
                                    {
                                        targetUnit = this;
                                        ReadyToUseSkill(currentSkill, this);
                                        //UseSkill(currentSkill, this);
                                        break;
                                    }
                                case SkillBase.TargetType.ALLY:     // 탐색 -> 스킬 발동 or 이동
                                    {
                                        if (targetUnit is AllyUnit)
                                            targetUnit = null;  // 공격 스킬 대상 초기화

                                        if (IsTargetValid(targetUnit, allyLayer)) // 기존 대상 유효
                                        {
                                            if (IsTargetInAttackRange(targetUnit, currentSkill.Data.Range))
                                            {
                                                ReadyToUseSkill(currentSkill, targetUnit);
                                                //UseSkill(currentSkill, targetUnit);
                                            }
                                            else
                                            {
                                                if (!IsPathBlocked(targetUnit))
                                                {
                                                    MoveToTargetUnit(targetUnit);
                                                }
                                                else
                                                {
                                                    SetDeferredState();
                                                }
                                            }
                                        }
                                        else    // 처음 탐색
                                        {
                                            SearchReachableTargets(unitStats.sightRange, allyLayer);
                                            targetUnit = SearchTargetInTargets(currentSkill);
                                            //hasTargetPos = false;

                                            if (targetUnit != null)
                                            {
                                                if (IsTargetInAttackRange(targetUnit, currentSkill.Data.Range))
                                                {
                                                    ReadyToUseSkill(currentSkill, targetUnit);
                                                    //UseSkill(currentSkill, targetUnit);
                                                }
                                                else
                                                {
                                                    MoveToTargetUnit(targetUnit);
                                                }
                                            }
                                        }

                                        break;
                                    }
                                case SkillBase.TargetType.ENEMY:
                                    {
                                        if (IsTargetValid(targetUnit, enemyLayer))
                                        {
                                            if (!IsTargetInRange(targetUnit, unitStats.sightRange))
                                            {
                                                // 범위 밖에 있음 -> 판단 유예 상태로
                                                SetDeferredState();
                                                return;
                                            }

                                            if (IsTargetInAttackRange(targetUnit, currentSkill.Data.Range)) // 스킬 사거리내 존재
                                            {
                                                ReadyToUseSkill(currentSkill, targetUnit);
                                                //UseSkill(currentSkill, targetUnit);
                                            }
                                            else // 스킬 사거리 < 대상과 거리 < 시야 사거리
                                            {
                                                if (IsPathBlocked(targetUnit))   // 이동 가능 여부 확인
                                                {
                                                    SetDeferredState();
                                                }
                                                else
                                                {
                                                    MoveToTargetUnit(targetUnit);
                                                }
                                            }
                                        }
                                        else      // 새 대상 탐색
                                        {
                                            //hasTargetPos = false;
                                            SearchReachableTargets(unitStats.sightRange, enemyLayer); // 이동 가능한 대상 탐색
                                            targetUnit = SearchTargetInTargets(currentSkill);
                                            if (targetUnit != null)
                                            {
                                                if (IsTargetInAttackRange(targetUnit, currentSkill.Data.Range))
                                                {
                                                    ReadyToUseSkill(currentSkill, targetUnit);
                                                    //UseSkill(currentSkill, targetUnit);
                                                }
                                                else
                                                {
                                                    MoveToTargetUnit(targetUnit);
                                                }
                                            }
                                            else
                                            {
                                                currentSkill = null;
                                                ForceMoveTo(fortressPos);
                                            }

                                        }

                                        break;
                                    }
                            }
                        }
                        else
                        {
                            Debug.Log("스킬 선택 실패");
                            SetDeferredState();
                        }
                    }
                    else
                    {
                        if (targetUnit != null)
                            targetUnit = null;

                        float distance = Vector3.Distance(transform.position, fortressPos);  // 성까지 거리 계산
                        float range = GeneralSkill.Data.Range;

                        if (distance <= range)   // 사거리 내 도달
                        {
                            if (intervalCheck <= 0f)
                            {
                                SkillBase generalSkill = GetGeneralSkill();
                                if (generalSkill != null)
                                    ReadyToUseFortressSkill();
                            }

                        }
                        else
                        {
                            ForceMoveTo(fortressPos);
                        }
                    }


                    break;
                }
        }

    }

    public override void UseSkill(SkillBase skill, Unit target)
    {
        base.UseSkill(skill, target);

        if (skill == GeneralSkill)
        {
            state = State.GENERALSKILL;
            SetRandomStateAnimationClip("GeneralSkill");
            modelAnimator.SetTrigger("GeneralSkill");
        }
        else if(skill == SpecialSkill)
        {
            state = State.SPECIALSKILL;
            SetRandomStateAnimationClip("SpecialSkill");
            modelAnimator.SetTrigger("SpecialSkill");
            //PlayAnimation("SpecialSkill", attackSpeedMult);
        }
    }

    public override void ReadyToUseSkill(SkillBase skill, Unit target)
    {
        base.ReadyToUseSkill(skill, target);

        if(state == State.RUN)
        {
            modelAnimator.SetBool("isRunning", false);
        }

        if (skill == GeneralSkill)
        {
            state = State.GeneralSkillReady;
            modelAnimator.SetTrigger("ReadyGeneralSkill");
        }
        else if (skill == SpecialSkill)
        {
            state = State.SpecialSkillReady;
            modelAnimator.SetTrigger("ReadySpecialSkill");
        }
    }

    private void ReadyToUseFortressSkill()
    {
        base.ReadyToUseSkill(GeneralSkill, null);

        transform.LookAt(fortress.transform.position);

        if (state == State.RUN)
        {
            modelAnimator.SetBool("isRunning", false);
            state = State.COMAT_IDLE;
        }

        targetUnit = null;

        Debug.Log(state);

        //isAttackinFortress = true;

        modelAnimator.SetTrigger("ReadyGeneralSkill");
        state = State.FortressSkillReady;

    }

    private void UseFortressSkill()  // 성 공격 상태
    {

        state = State.FORTRESSSKILL;
       

        modelAnimator.SetTrigger("GeneralSkill");

        //SkillBase skill = GetGeneralSkill();

        //skill.ActivateStartTimeEvent(this);
    }

    private void ActivateFortressSkil()
    {
        base.GeneralSkill.Activate(this, fortress);
        //isSkillEffectAlreadyActivated = true;
    }

    public override void TakeDamage(float Damage, Unit attacker)
    {
        base.TakeDamage(Damage, attacker);

        //if (HpPercent * 100f <= angerTriggerPercent && !isDead)
        //{
        //    if (aiStance == AIStance.AGGRESSIVE && behaviorPriority != BehaviorPriority.Combat)
        //    {
        //        behaviorPriority = BehaviorPriority.Combat;
        //        //modelAnimator.SetTrigger("Rage");
        //        AddVFX(WarCryVFX.GetComponent<ParticleSystem>());
        //    }
        //}

    }

    //public override void GetProvoked(Unit ProvokedTarget)
    //{
    //    Debug.Log(gameObject.name + " Has Provoked to " + ProvokedTarget.name);
    //    mode = Mode.COMBAT;
    //    targetUnit = ProvokedTarget;
    //}

    public override void RemoveProvoked()
    {
        targetUnit = null;
    }

    public override void GetStun()
    {
        if (state == State.RUN)
        {
            modelAnimator.SetBool("isRunning", false);
        }
        if (navAgent.enabled)
        {
            navAgent.isStopped = true;
        }

        base.GetStun();

        state = State.STUN;
    }
    public override void RemoveStun()
    {
        base.RemoveStun();

        if (!isDead)
        {
            state = State.COMAT_IDLE;
            navAgent.isStopped = false;
            //if (mode == Mode.MOVE)
            //{
            //    modelAnimator.SetBool("isRunning", true);
            //    
            //}


        }
        //    state = State.IDLE;

        //if (navAgent.enabled)
        //    navAgent.isStopped = false;
    }


    public override void Die()
    {
        if (isDead) return;

        isDead = true;

        if (state == State.STUN)
        {
            base.RemoveStun();
        }

        if(hasExecutionMark)
        {
            hasExecutionMark = false;
            executionEffect.OnTargetDead();
            executionEffect = null;
        }

        //hasTargetPos = false;
        state = State.DEAD;

        base.Die();



        SoundManager.Instance.PlaySFX(this.transform.position, enemyDeadSFX);

        AddVFX(UnitDeathVFX.GetComponent<ParticleSystem>());
        AddVFX(CoinDropVFX.GetComponent<ParticleSystem>());

        enemySpawner.OnEnemyDead(data, this);
    }



    public  Unit SearchNearestTarget(float range)
    {

        Unit result = null;
        float nearest = float.MaxValue;

        NavMeshPath bestPath = null;

        int count = Physics.OverlapSphereNonAlloc(transform.position, range, collidersInRange, enemyLayer);

        for (int i = 0; i < count; i++)
        {
            Unit target = collidersInRange[i].GetComponent<Unit>();
            if (target.IsDead || !target.gameObject.activeInHierarchy)
                continue;

            Vector3 pos = target.transform.position;

            bool onNav = NavMesh.SamplePosition(pos, out NavMeshHit hit, 0.1f, navAgent.areaMask);

            if (onNav)
            {
                NavMeshPath temp = new NavMeshPath();
                NavMesh.CalculatePath(transform.position, hit.position, navAgent.areaMask, temp);

                if (temp.status == NavMeshPathStatus.PathComplete)
                {
                    float len = CalculatePathLength(temp);
                    if (len < nearest)
                    {
                        nearest = len;
                        result = target;
                        bestPath = temp;  
                    }
                }
            }
            else
            {
                Vector3 direction = (transform.position - pos).normalized;

                for (int j = 0; j < 6; j++)
                {
                    Vector3 dir = Quaternion.AngleAxis(60f * j, Vector3.up) * direction;
                    Vector3 cand = target.transform.GetNearPosition(dir, NearbyDistance);

                    if (!NavMesh.SamplePosition(cand, out NavMeshHit hit2, 0.5f, navAgent.areaMask))
                        continue;

                    NavMeshPath temp = new NavMeshPath();
                    NavMesh.CalculatePath(transform.position, hit2.position, navAgent.areaMask, temp);
                    //Debug.Log(hit2.position);

                    if (temp.status != NavMeshPathStatus.PathComplete)
                        continue;

                    float len = CalculatePathLength(temp);
                    if (len < nearest)
                    {
                        nearest = len;
                        result = target;
                        bestPath = temp;
                        //Debug.Log(11111111);
                    }
                }
            }
        }

        if (bestPath != null && bestPath.status == NavMeshPathStatus.PathComplete)
        {
            path = bestPath;
        }

        return result;
    }

    public void SetExecution(ExecutionEffect executionEffect, bool executed, GameObject effect)
    {
        hasExecutionMark = executed;

        if (!executed)   // 제거
        {
            effect.SetActive(false);
            this.executionEffect = null;
            hasExecutionMark = false;
        }
        else
        {
            int count = Physics.OverlapSphereNonAlloc(transform.position, 20f, collidersInRange, enemyLayer);
            if (count > 0)
            {
                Debug.Log($"척살 명령 적용 수 : {count}");
                for (int i = 0; i < count; i++)
                {
                    AllyUnit target = collidersInRange[i].GetComponent<AllyUnit>();
                    if (target.IsDead || !target.gameObject.activeInHierarchy)
                        continue;

                    //target.SetTargetUnit(this);
                    target.SetExecutionUnit(this);
                }
            }


            this.executionEffect = executionEffect;
            effect.transform.SetParent(effectParent);
            effect.transform.position = heightPos.position + Vector3.up * 1.5f;
            effect.SetActive(true);
            executionEffect.ActivateExecution();
            hasExecutionMark = true;
        }
    }

    public override void SetDeferredState()
    {
        base.SetDeferredState();
        state = State.COMAT_IDLE;
    }

    private void SetUndeadState()
    {
        modelAnimator.SetTrigger("UndeadSpawn");
        //modelAnimator.Play("UndeadSpawn", 0, 0f);
        state = State.Undead_SPAWN;
    }

    public override void SetSpawnState(string state)
    {
        switch (state)
        {
            // 일반 소환
            case "COMAT_IDLE":
                this.state = State.COMAT_IDLE;

                modelAnimator.SetBool("isRunning", false);
                break;

            // 언데드 소환
            case "Undead_SPAWN":
                SetUndeadState();
                break;

            default:
                Debug.LogWarning($"잘못된 적군 소환 상태 : {state}");
                break;
        }
    }
}
