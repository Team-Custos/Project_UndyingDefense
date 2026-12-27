using UnityEngine;

public class TenacityEffect : DurationEffect
{
    [Header("■ Tenacity Options")]
    [SerializeField] private float intervalPercent;

    public override void Activate()
    {
        base.Activate();
        //target.ChangeInterval(intervalPercent);
        target.AddAttackSpeedMult(intervalPercent);
        effectImage = target.ApplyEffectImage(iconSprite, false, 0);
    }

    public override void OnRemove()
    {
        target.AddAttackSpeedMult(-intervalPercent);


        if (effectImage != null)
        {
            target.RemoveEffectImage(effectImage);
            effectImage = null;
        }

        //if (effectImageObj != null)
        //{
        //    target.effectImageList.Remove(effectImage);
        //    effectImagePool.ReturnEffectImage(effectImageObj);
        //    effectImage.ResetTarget();
        //    effectImageObj = null;
        //    effectImage = null;

        //}
    }

    public override void Reapply(GameObject effectPrefab)
    {
        base.Reapply(effectPrefab);
        if(effectImage != null)
        {
            target.ReapplyEffectImage(effectImage, false, 0);
        }
    }
}
