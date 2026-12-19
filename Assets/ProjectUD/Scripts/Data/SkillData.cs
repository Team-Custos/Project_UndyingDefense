using UnityEngine;
using TargetType = SkillBase.TargetType;

public class SkillData : ScriptableObject
{
    [Header("■ Data")]
    [SerializeField] private new string name;
    [SerializeField] private Sprite icon;
    [SerializeField] private float coolTime;
    [SerializeField] private TargetType targetType;
    [SerializeField] private float range;      // 스킬 사용 가능 사거리
    [SerializeField] private int activeMental = 0;    // 스킬 사용에 필요한 정신력
    //[SerializeField] private AudioClip[] startSFX;
    //[SerializeField] private ParticleSystem startVFX;
    [SerializeField] private AudioClip[] attackSFX;     // 이름 수정 -> activateSFX
    [SerializeField] private float activateTime;

    [SerializeField] private GameObject startVFX;       // 스킬 시작 시 생성 될 VFX
    [SerializeField] private AudioClip startSFX;       // 스킬 시작 시 재생 될 SFX 


    [Header("■ Effect")]
    [SerializeField] protected GameObject effectPrefab;     // 스킬 적용 시 함께 적용 될 상태
    [SerializeField] protected float addEffectPercent;      // 상태 적용 확률


    public string Name => name;
    public float CoolTime => coolTime;
    public TargetType TargetType => targetType;
    //public AudioClip[] StartSFX => startSFX;
    //public ParticleSystem StartVFX => startVFX;
    public Sprite Icon => icon;
    public AudioClip[] AttackSFX => attackSFX;
    public float Range => range;
    public int ActiveMental => activeMental;
    public float ActivateTime => activateTime;

    public GameObject StartVFX => startVFX;
    public AudioClip StartSFX => startSFX;

    public GameObject EffectPrefab => effectPrefab;
    public float AddEffectPercent => addEffectPercent;
}
