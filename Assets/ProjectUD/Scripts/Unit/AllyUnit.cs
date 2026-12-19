using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UltEvents;

public class AllyUnit : Unit
{
    public enum Mode
    {
        SEIGE,
        FREE
    }

    public enum FreeModeState
    {
        MOVECOMMAND,
        COMBAT
    }

    public enum TargetingType    //아군 유닛의 타겟 선정 방식.
    {
        NEAR,           // 가까운 적
        LOWHP,          // HP가 낮은 적
        HIGHTIER        // 티어가 높은 적
    }

    private enum State
    {
        IDLE,           // 기본 대기 상태
        COMAT_IDLE,     // 전투 대기 상태
        RUN,
        GENERALSKILL,
        SPECIALSKILL,
        STUN,
        DEAD,
        GeneralSkillReady,
        SpecialSkillReady,
        UPGRADE
    }

    private AllyUnitData data;
    private ObjectPoolWithList<AllyUnit> pool;
    private WaveManager waveManager;

    private Mode mode;

    private bool isChange = false;
    private bool isUpgrade = false;
    private int upgradeIndex = -1;
    public Mode ModeType => mode;

    private State state;
    private FreeModeState freeModeState;

    public bool IsChange => isChange;
    public bool IsUpgrade => isUpgrade;

    public bool IsInCombat { get; set; }  // 아군 유닛이 전투 중인지(웨이브 진행 중인지) 확인
    public AllyUnitSpawner Spawner => spawner;
    public WaveManager WaveManager => waveManager;

    public override UnitData Data => data;

    private AllyUnitSpawner spawner;

    private float changeDuration = 3.0f;        // 모드 변경 시간
    private float upgradeDuraiton = 3.0f;


    [SerializeField] private NavMeshObstacle navObstacle;
    [SerializeField] private GameObject siegeModeVFx;
    [SerializeField] private GameObject changeEffet;
    //[SerializeField] private GameObject defaultSiegeEffect;
    //[SerializeField] private GameObject activeSiegeEffect;
    [SerializeField] private UnitGrid unitGrid;
    [SerializeField] private AudioClip[] allyDeadSFX;
    //private AllyUnit clearCuresUnit;  // 저주 상태 해제 유닛

    public UnitGrid UnitGrid => unitGrid;

    private Vector3 commandDestination;  // 이동명령 목적지

    //[SerializeField] private float siegeEffectInterval = 0.3f;

    //private bool isSiegeActivated = true;
    private bool isAvailableToSiege = false; // 시즈 모드 가능한지 확인

    public override void Start()
    {
        base.Start();
    }



    public override void Initialize() // 유닛 소환시
    {
        base.Initialize();
        collider.enabled = true;

        //SetIdleState(waveManager.IsWaveEnd);

        isChange = false;
        isUpgrade = false;

        IsInCombat = !waveManager.IsWaveEnd;

        changeDuration = 3f;
        upgradeDuraiton = 3f;
        upgradeIndex = -1;

        navObstacle.enabled = true;
        navAgent.enabled = false;

        mode = Mode.SEIGE;
        siegeModeVFx.SetActive(true);

        navAgent.avoidancePriority = 2;

        navObstacle.carvingMoveThreshold = moveThresholdOnStop;


    }


    public void Initialize(AllyUnitData data, ObjectPoolWithList<AllyUnit> pool, AllyUnitSpawner spawner, WaveManager waveManager)
    {
        this.data = data;
        this.pool = pool;
        this.spawner = spawner;
        this.waveManager = waveManager;
    }


    protected override void Update()
    {
        if (isStop)
            return;

        //if (navObstacle.enabled)
        //    navObstacle.transform.rotation = Quaternion.identity;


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

        if (isChange)
        {
            ChangeMode();
            return;
        }


        if (isUpgrade)
        {
            UpgradeUnit();
            return;
        }

        switch (state)
        {
            case State.UPGRADE:
                {
                    if (stateDuration <= 0f)
                        return;

                    if (stateDurationCheck < stateDuration)
                    {
                        stateDurationCheck += Time.deltaTime;
                        Debug.Log("업그레이드 상태");
                    }
                    else
                    {
                        SetIdleState();
                        InitializeStateDuration();
                    }

                    break;
                }

            case State.GeneralSkillReady:
            case State.SpecialSkillReady:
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
                        UseSkill(currentSkill, targetUnit);
                    }

                    break;
                }

            case State.GENERALSKILL:
            case State.SPECIALSKILL:
                {

                    if (navAgent.enabled)
                        modelAnimator.SetBool("isRunning", false);

                    if (targetUnit != null && targetUnit != this)
                        LookAt(targetUnit.transform.position);


                    #region 261002_기존 코드
                    //if (state == State.SPECIALSKILL)
                    //{
                    //    if (targetUnit != null && targetUnit != this)
                    //        LookAt(targetUnit.transform.position);
                    //    SkillBase skill = GetSpecialSkill();
                    //    if (skill != null)
                    //    {
                    //        // 만약에 현재 시간이 효과 발동 시점보다 지났고,
                    //        // 스킬 효과 발동을 아직 안했다면

                    //        if (stateDurationCheck >= skillEffectActivationTime && !isSkillEffectAlreadyActivated)
                    //        {
                    //            isSkillEffectAlreadyActivated = true;
                    //            ActivateSkillEffect(skill, targetUnit);

                    //            SkillBase.TargetType skillTargetType = skill.GetTargetType();
                    //            if(skillTargetType ==  SkillBase.TargetType.ALLY ||
                    //                skillTargetType == SkillBase.TargetType.SELF)
                    //            {
                    //                targetUnit = null;
                    //            }    
                    //        }
                    //    }
                    //}

                    //if (state == State.GENERALSKILL)
                    //{
                    //    if (targetUnit != null)
                    //        LookAt(targetUnit.transform.position);
                    //    SkillBase skill = GetGeneralSkill();

                    //    if (skill != null)
                    //    {
                    //        if (stateDurationCheck >= skillEffectActivationTime && isSkillEffectAlreadyActivated)
                    //        {
                    //            isSkillEffectAlreadyActivated = true;
                    //            ActivateSkillEffect(skill, targetUnit);
                    //        }
                    //    }
                    //}
                    #endregion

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
                        currentSkill = null; // 사용한 스킬 초기화 후 스킬 선택 단계로 진입
                        SetIdleState();
                    }
                }
                break;
            case State.DEAD:
                {
                    if (stateDuration <= 0f)
                        return;

                    if (stateDurationCheck < stateDuration)
                    {
                        stateDurationCheck += Time.deltaTime;
                    }
                    else
                    {
                        spawner.onUnitDead?.Invoke(this);

                        InitializeStateDuration();

                        gameObject.SetActive(false);
                        pool.Pool.Release(this);
                    }
                }
                break;
            case State.IDLE:
            case State.COMAT_IDLE:
                {
                    if (navAgent.enabled && navAgent.velocity.magnitude > 0f) // 이동
                    {
                        navAgent.isStopped = false;
                        state = State.RUN;
                        //modelAnimator.SetFloat("moveAnimationSpeed", navAgent.speed / 3f);
                        modelAnimator.SetBool("isRunning", true);

                    }
                    else
                    {
                        if(state == State.IDLE)
                        {
                            Vector3 direction = Vector3.left;
                            Quaternion rot = Quaternion.LookRotation(direction);
                            transform.rotation = Quaternion.Slerp(transform.rotation, rot, Time.deltaTime * 10.0f);
                            modelAnimator.SetBool("isRunning", false);

                            if (stateDuration > 0f)
                            {
                                if (stateDurationCheck < stateDuration)
                                {
                                    stateDurationCheck += Time.deltaTime;
                                }
                                else
                                {
                                    stateDurationCheck = 0f;
                                    stateDuration = 0f;

                                    SetRandomStateAnimationClip("Idle");
                                }
                            }


                        }
                        else if(state ==State.COMAT_IDLE)
                        {
                            if (targetUnit != null && targetUnit != this)
                                LookAt(targetUnit.transform.position);
                        }

                    }

                    UpdateMode();
                }
                break;
            case State.RUN:
                {
                    navAgent.isStopped = false;

                    if (!navAgent.enabled || navAgent.velocity.magnitude <= 0f)
                    {
                        SetIdleState();
                        modelAnimator.SetBool("isRunning", false);
                    }

                    UpdateMode();
                }
                break;
        }
    }


    private void UpdateMode()
    {
        //if (isDeferredState)
        //    return;

        // 척살 명령 유닛이 존재하는지 확인 -> 척살 유닛 = 대상 유닛
        if (executionUnit != null)
        {
            targetUnit = executionUnit;
            executionUnit = null;
        }

        switch (mode)
        {
            case Mode.SEIGE:
                {
                    if (!navObstacle.enabled)
                        Debug.Log("obstacle 꺼져있음");

                    if (state == State.IDLE || isDeferredState)
                        return;

                    //if(interval <= 0f && currentSkill == null)
                    //    currentSkill = GetAvailableSkill();

                    if (intervalCheck > 0f)
                        return;

                    // 스킬이 선택되어 있으면 스킬 재 선택 X
                    // 스킬이 선택되어 있지 않으면(스킬 사용, 모드 전환) 스킬 선택 
                    if(currentSkill == null)
                        currentSkill = GetAvailableSkill();

                    if(currentSkill != null)            // 스킬 선택 성공
                    {
                        SkillBase.TargetType skillTargetType = currentSkill.GetTargetType(); // 스킬 대상 종류 확인

                        switch (skillTargetType)
                        {
                            case SkillBase.TargetType.NONE: // 바로 발동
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
                            case SkillBase.TargetType.ALLY:
                                {
                                    if (targetUnit is EnemyUnit)
                                        targetUnit = null;  // 공격 스킬 대상 초기화

                                    targetUnit = base.SearchTarget(currentSkill.Data.Range, allyLayer, currentSkill);
                                    if (targetUnit != null)
                                    {
                                        ReadyToUseSkill(currentSkill, targetUnit);
                                        //UseSkill(currentSkill, targetUnit);
                                        //targetUnit = null;
                                    }
                                    else
                                    {
                                        targetUnit = base.SearchTarget(unitStats.sightRange, allyLayer, currentSkill);
                                        if (targetUnit != null)  // 시야 범위내 대상 발견
                                        {
                                            if (!IsTargetInRange(targetUnit, currentSkill.Data.Range))
                                            {
                                                //Rotation(targetUnit.transform);
                                                SetDeferredState();
                                            }
                                            else
                                            {
                                                ReadyToUseSkill(currentSkill, targetUnit);
                                                //UseSkill(currentSkill, targetUnit);
                                                //targetUnit = null;
                                            }
                                        }
                                        else
                                        {
                                            currentSkill = null;
                                        }
                                    }
                                    break;
                                }
                            case SkillBase.TargetType.ENEMY:
                                {
                                    if (IsTargetValid(targetUnit, enemyLayer)) // 살아는 있음
                                    {
                                        if (!IsTargetInRange(targetUnit, currentSkill.Data.Range))  // 범위내에 없음
                                        {
                                            //Rotation(targetUnit.transform);
                                            SetDeferredState();
                                        }
                                        else
                                        {
                                            //UseSkill(currentSkill, targetUnit);
                                            ReadyToUseSkill(currentSkill, targetUnit);
                                        }
                                    }
                                    else
                                    {
                                        targetUnit = SearchTarget(currentSkill.Data.Range, enemyLayer, currentSkill);
                                        if (targetUnit != null)
                                        {
                                            //UseSkill(currentSkill, targetUnit);
                                            ReadyToUseSkill(currentSkill, targetUnit);
                                        }
                                        else
                                        {
                                            targetUnit = SearchTarget(unitStats.sightRange, enemyLayer, currentSkill);
                                            if (targetUnit != null)
                                            {
                                                if (!IsTargetInRange(targetUnit, currentSkill.Data.Range))  // 범위내에 없음
                                                {
                                                    //Rotation(targetUnit.transform);
                                                    SetDeferredState();
                                                }
                                                else
                                                {
                                                    //UseSkill(currentSkill, targetUnit);
                                                    ReadyToUseSkill(currentSkill, targetUnit);
                                                }
                                            }
                                            else
                                            {
                                                currentSkill = null;
                                            }
                                        }
                                    }

                                    break;
                                }

                        }
                    }
                    else
                        SetDeferredState();                // 스킬 선택 실패 시 판단 유예 상태로


                    break;
                }
            case Mode.FREE:
                {
                    if (!navAgent.enabled)
                        break;

                    switch (freeModeState)
                    {
                        case FreeModeState.MOVECOMMAND:
                            {
                                MoveTo(commandDestination);

                                if (navAgent.remainingDistance < navAgent.stoppingDistance) // 이동 명령 목적지 도착
                                {
                                    freeModeState = FreeModeState.COMBAT;
                                    SetIdleState();
                                }

                                break;
                            }
                        case FreeModeState.COMBAT:
                            {
                                if (state == State.IDLE || waveManager.IsWaveEnd)
                                {
                                    targetUnit = null;
                                    navAgent.isStopped = true;
                                    return;
                                }

                                if (isDeferredState)
                                    return;

                                if (intervalCheck > 0f)
                                    return;

                                if(currentSkill == null)
                                    currentSkill = GetAvailableSkill();

                                if (currentSkill != null) // 사용 가능한 스킬이 존재할 경우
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
                                        case SkillBase.TargetType.ALLY:
                                            {
                                                if(targetUnit is EnemyUnit)
                                                    targetUnit = null;  // 공격 스킬 대상 초기화

                                                if (IsTargetValid(targetUnit, allyLayer)) // 기존 대상 유효
                                                {
                                                    if(IsTargetInAttackRange(targetUnit, currentSkill.Data.Range))
                                                    {
                                                        ReadyToUseSkill(currentSkill, targetUnit);
                                                        //UseSkill(currentSkill, targetUnit);
                                                        //targetUnit = null;
                                                    }
                                                    else
                                                    {
                                                        if(!IsPathBlocked(targetUnit))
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
                                                    SearchReachableTargets(unitStats.sightRange, allyLayer); // 이동 가능한 대상 탐색
                                                    targetUnit = SearchTargetInTargets(currentSkill);

                                                    if (targetUnit != null)
                                                    {
                                                        if (IsTargetInAttackRange(targetUnit, currentSkill.Data.Range) || targetUnit == this)
                                                        {
                                                            ReadyToUseSkill(currentSkill, targetUnit);
                                                            //UseSkill(currentSkill, targetUnit);
                                                            //targetUnit = null;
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
                                                // 기존 대상 유효성 확인
                                                if (IsTargetValid(targetUnit, enemyLayer)) 
                                                {
                                                    if(!IsTargetInRange(targetUnit, unitStats.sightRange))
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
                                                    targetUnit = SearchExecutionTarget(unitStats.sightRange);
                                                    if (targetUnit != null && !IsPathBlocked(targetUnit))
                                                        return;

                                                    SearchReachableTargets(unitStats.sightRange, enemyLayer); // 이동 가능한 대상 탐색
                                                    targetUnit = SearchTargetInTargets(currentSkill);
                                                    if(targetUnit != null)
                                                    {
                                                        if(IsTargetInAttackRange(targetUnit, currentSkill.Data.Range))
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
                                                    }

                                                }

                                                break;
                                            }
                                    }
                                }
                                else
                                    SetDeferredState();

                                break;


                            }
                    }

                    break;
                }
        }

    }

    // 전투 상황인지 확인 후 대기 상태로 전환
    public void SetIdleState()
    {    
        CancelSkill();

        if(!IsInCombat)
        {
            targetUnit = null;
            state = State.IDLE;
            modelAnimator.SetBool("isInCombat", false);
            SetRandomStateAnimationClip("Idle");
        }
        else
        {
            state = State.COMAT_IDLE;
            modelAnimator.SetBool("isInCombat", true);
        }
    }

    public void ChangeMode()
    {
        modelAnimator.SetBool("isRunning", false);

        changeDuration -= Time.deltaTime;
        currentSkill = null;    // 모드 변경 시 보유 스킬 초기화 => 스킬 선택 단계로 유도

        switch (mode)
        {
            case Mode.SEIGE:     // 프리로 변경
                {
                    if (changeDuration > 0)      // 변경 중
                    {
                        if (!changeEffet.activeSelf)
                            changeEffet.SetActive(true);

                        if (selectedUnitManager != null)
                            selectedUnitManager.OnSelectedUnitOrderProgress(this, 1 - (changeDuration / 3.0f));

                    }
                    else    // 변경 끝
                    {
                        unitGrid.ClearTile();
                        navObstacle.enabled = false;

                        NavMesh.CalculatePath(transform.position, transform.position, navAgent.areaMask, path);
                        if (path.status == NavMeshPathStatus.PathComplete)
                        {
                            SetIdleState();

                            mode = Mode.FREE;
                            freeModeState = FreeModeState.COMBAT;

                            navAgent.enabled = true;

                            changeEffet.SetActive(false);


                            changeDuration = 3f;
                            isChange = false;
                            //if (selectedUnitUI != null)
                            //{
                            //    selectedUnitUI.ShowAllyUI(this);
                            //    selectedUnitUI.HideUnitDuration();
                            //}
                            if (selectedUnitManager != null)
                                selectedUnitManager.OnSelectedUnitModeChanged(this);
                        }
                    }
                }
                break;

            case Mode.FREE:    // 시즈로 변경
                {
                    if (!isAvailableToSiege)
                    {
                        Tile targetTile = unitGrid.GetAvailableTile();

                        if (targetTile != null)
                        {
                            transform.position = targetTile.transform.position;

                            navAgent.enabled = false;

                            navObstacle.transform.rotation = Quaternion.Euler(0, 90, 0);
                            navObstacle.enabled = true;

                            // carve 회전 조정
                            //Vector3 direction = Vector3.left;
                            //Quaternion rot = Quaternion.LookRotation(direction);

                            //navObstacle.transform.rotation = Quaternion.Euler(0, 90, 0);

                        }
                        else // 주변 이동 가능 타일이 없으면 변경 취소
                        {
                            mode = Mode.FREE;
                            isChange = false;
                            break;
                        }
                        isAvailableToSiege = true;
                    }

                    if (isAvailableToSiege)
                    {
                        if (changeDuration > 0)
                        {
                            if (!changeEffet.activeSelf)
                                changeEffet.SetActive(true);

                            //if (selectedUnitUI != null)
                            //{
                            //    selectedUnitUI.ShowUnitDuration(1 - (changeDuration / 3.0f));
                            //}
                            if (selectedUnitManager != null)
                                selectedUnitManager.OnSelectedUnitOrderProgress(this, 1 - (changeDuration / 3.0f));
                        }
                        else
                        {
                            SetIdleState();
                            changeEffet.SetActive(false);

                            isAvailableToSiege = false;
                            mode = Mode.SEIGE;
                            siegeModeVFx.SetActive(true);

                            changeDuration = 3f;
                            isChange = false;

                            //if (selectedUnitUI != null)
                            //{
                            //    selectedUnitUI.ShowAllyUI(this);
                            //    selectedUnitUI.HideUnitDuration();
                            //}
                            if (selectedUnitManager != null)
                                selectedUnitManager.OnSelectedUnitModeChanged(this);
                        }
                    }
                }
                break;
        }
    }

    public void ChangeOrder()
    {
        isChange = true;
        SetIdleState();
        siegeModeVFx.SetActive(false);

        //if (selectedUnitUI != null)
        //    selectedUnitUI.HideAllyUI();
    }

    private void UpgradeUnit()
    {
        if (isDead) return;

        //SetIdleState(waveManager.IsWaveEnd);
        modelAnimator.SetBool("isRunning", false);

        upgradeDuraiton -= Time.deltaTime;

        if (upgradeDuraiton > 0)
        {
            if (navAgent.enabled)
                navAgent.isStopped = true;

            if (!changeEffet.activeSelf)
                changeEffet.SetActive(true);


            //if (selectedUnitUI != null)
            //{
            //    selectedUnitUI.ShowUnitDuration(1 - (upgradeDuraiton / 3.0f));
            //}
            if (selectedUnitManager != null)
                selectedUnitManager.OnSelectedUnitOrderProgress(this, 1 - (upgradeDuraiton / 3.0f));
        }
        else
        {
            UnitData upgradeUnitData = data.UpgradeUnits[upgradeIndex];

            GameObject obj = upgradeUnitData.Prefab;

            AllyUnit upgradeUnit = spawner.CreateUpgradeUnit(obj, (AllyUnitData)upgradeUnitData, transform, unitGrid.TargetTile);
            upgradeUnit.mode = mode;

            if (mode == Mode.SEIGE)
            {
                upgradeUnit.navAgent.enabled = false;

                upgradeUnit.navObstacle.transform.rotation = Quaternion.Euler(0, 90, 0);
                upgradeUnit.navObstacle.enabled = true;
                upgradeUnit.siegeModeVFx.SetActive(true);
            }
            else
            {
                upgradeUnit.navAgent.enabled = true;
                upgradeUnit.navObstacle.enabled = false;
                upgradeUnit.freeModeState = FreeModeState.COMBAT;
                upgradeUnit.siegeModeVFx.SetActive(false);
            }

            upgradeUnit.state = State.UPGRADE;
            upgradeUnit.modelAnimator.SetTrigger("Upgrade");

            RemoveAllEffect();

            if (isSelected)
            {
                isSelected = false;
                upgradeUnit.isSelected = true;


                if (selectedUnitManager != null)
                    selectedUnitManager.OnSelectedUnitUpgraded(this, upgradeUnit);

            }

            upgradeIndex = -1;
            upgradeDuraiton = 3f;
            isUpgrade = false;

            if (SpecialAbility != null)
                SpecialAbility.Remove();

            pool.Pool.Release(this);
            gameObject.SetActive(false);
        }
    }


    public void UpgradeOrder(int index)
    {
        SetIdleState();
        isUpgrade = true;
        upgradeIndex = index;

        siegeModeVFx.SetActive(false);

        //if (selectedUnitUI != null)
         //   selectedUnitUI.HideAllyUI();
        //if (selectedUnitUI != null)
        //    selectedUnitUI.HideAllyUI();
    }

    public void UpdateCommandDestination(Vector3 pos)
    {
        freeModeState = FreeModeState.MOVECOMMAND;
        commandDestination = pos;
    }


    public void SetExecutionUnit(Unit target)
    {
        executionUnit = target;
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
            //if (navAgent.enabled)
            //    navAgent.isStopped = false;
            SetIdleState();
        }

        //if (navAgent.enabled)
        //    navAgent.isStopped = false;

    }

    // 척살 명령 대상 우선 탐색 후 기존 탐색
    public override Unit SearchTarget(float range, LayerMask targetLayer, SkillBase skill)
    {
        Unit unit = null;
        unit = SearchExecutionTarget(range);
        if(unit != null)
        {
            return unit;
        }
        else
        {
            unit = base.SearchTarget(range, targetLayer, skill);
            return unit;
        }
    }


    private EnemyUnit SearchExecutionTarget(float range)    // 척살 명령 지정된 적 탐색
    {
        EnemyUnit result = null;
        int targetCount = Physics.OverlapSphereNonAlloc(transform.position, range, collidersInRange, enemyLayer);
        if (targetCount > 0)
        {
            for (int i = 0; i < targetCount; i++)
            {
                EnemyUnit unit = collidersInRange[i].GetComponent<EnemyUnit>();

                if (unit.HasExecutionMark)
                {
                    if (unit.IsDead || !unit.gameObject.activeInHierarchy)
                        continue;
                    else
                        result = unit;
                }
            }
        }
        return result;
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
        else if (skill == SpecialSkill)
        {
            state = State.SPECIALSKILL;
            SetRandomStateAnimationClip("SpecialSkill");
            modelAnimator.SetTrigger("SpecialSkill");
        }

        //modelAnimator.SetTrigger("UseSkill");

        //Debug.Log($"스킬 발동 시점 : {skillActivateTime}");
    }

    public override void ReadyToUseSkill(SkillBase skill, Unit target)
    {
        base.ReadyToUseSkill(skill, target);

        //if(state == State.RUN)
        //{
        //    modelAnimator.SetBool("isRunning", false);
        //}

        if (skill == GeneralSkill)
        {
            state = State.GeneralSkillReady;
            modelAnimator.SetTrigger("ReadyGeneralSkill");
        }
        else if (skill == SpecialSkill)
        {
            modelAnimator.SetTrigger("ReadySpecialSkill");
            state = State.SpecialSkillReady;
        }

    }


    public override void Die()
    {
        if (isDead) return;

        isDead = true;

        //spawner.SearchImmortalityUnit(this);


        if (state == State.STUN)
        {
            base.RemoveStun();
        }

        state = State.DEAD;


        navObstacle.enabled = false;

        // 체인지 또는 업그레이드 중 사망 시
        if (isChange)
        {
            changeDuration = 3.0f;
            changeEffet.SetActive(false);
            isChange = false;
        }

        if (isUpgrade)
        {
            upgradeDuraiton = 3.0f;
            changeEffet.SetActive(false);
            isUpgrade = false;
        }


        executionUnit = null;
        base.Die();

        AddVFX(UnitDeathVFX.GetComponent<ParticleSystem>());

        unitGrid.ClearTile();
        siegeModeVFx.SetActive(false);


        SoundManager.Instance.PlaySFX(this.transform.position, allyDeadSFX);
    }


    public override void SetDeferredState()
    {
        base.SetDeferredState();
        SetIdleState();
    }

    public override void CancelSkill()
    {
        base.CancelSkill();

        if (state == State.SpecialSkillReady)
        {
            modelAnimator.SetTrigger("SpecialSkill");
        }
        else if (state == State.GeneralSkillReady)
        {
            modelAnimator.SetTrigger("GeneralSkill");
        }

    }

    public override void SetSpawnState(string stateName)
    {
        SetIdleState();
    }
}
