using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// 클릭하면 지정한 AudioClip을 SoundManager의 UI 채널로 재생.
/// - UI: 그대로 붙이면 동작
/// - 3D 오브젝트: Collider + 카메라에 Physics Raycaster + 씬에 EventSystem 필요
/// </summary>
public class ClickSFX : MonoBehaviour, IPointerClickHandler
{
    [SerializeField] private AudioClip clickClip;

    public void OnPointerClick(PointerEventData eventData)
    {
        if (SoundManager.Instance != null)
            SoundManager.Instance.PlayUISFX(clickClip);
    }
}
