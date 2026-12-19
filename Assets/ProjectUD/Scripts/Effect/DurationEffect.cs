using UnityEngine;
using UnityEngine.UI;

public enum EffectType
{
    BUFF,           // 버프
    CURSE,          // 저주
    CRIT,           // 치명
    ELEMENTAL,      // 원소 피해
    NONACT          // 행동 제어
}

public abstract class DurationEffect : MonoBehaviour
{
    [Header("■ Data")]
    [SerializeField] protected string id;
    [SerializeField] protected string effectName;
    [SerializeField] protected Sprite iconSprite;
    [SerializeField] protected AudioClip sfx;

    [Header("■ Options")]
    [SerializeField] protected float duration;

    protected float durationCheck;      // 지속 시간을 체크하는 변수
    protected GameObject prefab;
    protected Unit caster;      // 상태를 발동 시킨 유닛
    protected Unit target;
    protected ObjectPoolWithList<DurationEffect> pool;
    protected EffectImage effectImage;
    [SerializeField] private EffectType type;
    


    public string Id => id;
    public string Name => effectName;
    public GameObject Prefab => prefab;
    public Sprite IconSprite => iconSprite;
    public EffectType Type => type;

    public void Initialize(GameObject prefab, ObjectPoolWithList<DurationEffect> pool)
    {
        this.prefab = prefab;
        this.pool = pool;
    }


    public virtual void Initialize(Unit target) // 처음 효과가 유닛에 추가되었을 때
    {
        this.target = target;
        durationCheck = 0f;
    }

    public virtual void SetCaster(Unit caster) // 상태를 발동 시킨 유닛을 설정하는 함수.
    {
        this.caster = caster;
    }

    public virtual void Reapply(GameObject effectPrefab) // 효과를 재적용하는 함수.
    {
        durationCheck = 0f;
        PlayEffectSFX();
    }

    protected virtual void Update()
    {
        durationCheck += Time.deltaTime;
        if (durationCheck >= duration)
        {
            durationCheck = 0f;
            Remove();
        }


    }

    public virtual void Activate()
    {
        PlayEffectSFX();
    }
    public abstract void OnRemove();

    public virtual void Remove()  // 지속시간 또는 최대 스텍 달성시 제거
    {
        target.RemoveEffect(this);
        OnRemove();
        transform.SetParent(null);
        gameObject.SetActive(false);
    }


    public virtual bool IsSameType(GameObject effectPrefab)
    {
        return prefab == effectPrefab;
    }

    private void OnDisable()
    {
        if (pool == null)
            return;

        transform.localScale = Vector3.one; // 풀에 반환시 원래 크기로

        if (gameObject.activeInHierarchy)
            gameObject.SetActive(false);

        pool.List.Remove(this);
        pool.Pool.Release(this);
    }

    protected void PlayEffectSFX()
    {
        SoundManager.Instance.PlaySFX(sfx, transform.position);
    }
}
