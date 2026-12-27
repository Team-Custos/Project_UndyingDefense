using UnityEngine;

public class FearEffect : DurationEffect
{
    [SerializeField] private GameObject weakenEffectPrefab;

    [Header("■ Fear Options")]
    [SerializeField] private float damageTakenPercent;
    [SerializeField] private int mental;

    public override void Activate()
    {
        target.AddDamageTakenMult(damageTakenPercent);
        target.AddMental(mental);

        base.Activate();

        effectImage = target.ApplyEffectImage(iconSprite, false, 0);
    }

    public override void OnRemove()
    {
        target.AddDamageTakenMult(-damageTakenPercent);
        target.AddMental(-mental);

        if (effectImage != null)
        {
            target.RemoveEffectImage(effectImage);
            effectImage = null;
        }
    }

    public override bool IsSameType(GameObject effectPrefab)
    {
        return prefab == effectPrefab || weakenEffectPrefab == effectPrefab;
    }
    public override void Reapply(GameObject effectPrefab)
    {
        base.Reapply(effectPrefab);

        if (effectImage != null)
        {
            target.ReapplyEffectImage(effectImage, false, 0);
        }
    }

}
