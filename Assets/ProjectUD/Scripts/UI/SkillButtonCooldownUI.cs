using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Localization.Settings;
using UnityEngine.UI;

public class SkillButtonCooldownUI : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    private CommandSkill commandSkill;
    private CommandSkillData commandSkillData;
    [SerializeField] private IngameCommandSkillManager commandSkillManager;
    [SerializeField] private InGameManager inGameManager;
    [SerializeField] private ToolTipUI toolTipUI;

    [SerializeField] private Image cooldownImage;
    [SerializeField] private GameObject infoPanel;
    [SerializeField] private TextMeshProUGUI commandSkillNameText;
    [SerializeField] private TextMeshProUGUI commandSkillDescriptionText;
    [SerializeField] private TextMeshProUGUI commandSkilEffectText;
    [SerializeField] private TextMeshProUGUI commandSkillCoolText;
    [SerializeField] private Image skillIcon;
    [SerializeField] private GameObject alarmIcon;

    //ayo_0117
    [SerializeField] private Button skillButton;

    private float coolTime;
    private float cooldownCheck;
    private int index;
    private AudioClip useSFX; // 이 칸의 스킬 사용하면 나올 SFX

    private void Start()
    {
        if(commandSkillData == null)
            return;
        coolTime = commandSkillData.CoolTime;
        cooldownCheck = coolTime;

        //commandSkillNameText.text = commandSkillData.Name;
        //commandSkillCoolText.text = "쿨타임 " + commandSkillData.CoolTime.ToString() + "초";
        //commandSkillDescriptionText.text = commandSkillData.Description;
    }

    private void Update()
    {
        if(commandSkill != null)
            UpdateCooldownUI();
    }

    private void UpdateCooldownUI()
    {
        if (commandSkill.IsCoolDown) // 쿨타임 종료 -> 스킬 사용 가능
        {
            cooldownCheck = 0f;
            cooldownImage.fillAmount = 1f;
            cooldownImage.gameObject.SetActive(false);
            this.tag = "InteractiveUi";
        }
        else // 쿨타임 중 -> 스킬 사용 불가
        {
            //commandSkillManager.ResetButton();
            cooldownImage.gameObject.SetActive(true);
            cooldownCheck += Time.deltaTime;
            cooldownImage.fillAmount = 1f - (cooldownCheck / coolTime);
            this.tag = "UnInteractiveUi";
        }
    }


    public void SetSelectedCSkillDataUI(int i, CommandSkillData data, string name, string desc, string effect)
    {
        if(data == null)
        {
            // 빈칸이 넘어오면 초기화하고 슬롯 이미지 검은색으로 변경
            this.tag = "UnInteractiveUi";

            commandSkillData = null;
            skillIcon.sprite = null;
            skillIcon.color = new Color(1, 1, 1, 0);
            commandSkillNameText.text = string.Empty;
            commandSkillDescriptionText.text = string.Empty;
            commandSkilEffectText.text = string.Empty;
            coolTime = 0f;
            cooldownCheck = 0f;
            commandSkillCoolText.text = string.Empty;
            return;
        }

        this.tag = "InteractiveUi";

        index = i;
        commandSkillData = data;
        skillIcon.sprite = commandSkillData.Icon;
        commandSkillNameText.text = name;
        commandSkillDescriptionText.text = desc;
        commandSkilEffectText.text = effect;

        coolTime = commandSkillData.CoolTime;
        cooldownCheck = coolTime;

        //-- Localize 260829_ayo
        commandSkillCoolText.text = LocalizationSettings.StringDatabase.GetLocalizedString("CommonUI", "CON_skillCooltime",
            new object[] { new { num = commandSkillData.CoolTime } });
        //"쿨타임 " + commandSkillData.CoolTime.ToString() + "초";
    }

    //public void SetCommandSkill(CommandSkill skill)
    //{
    //    commandSkill = skill;
    //}

    // 스킬 사용 시 SFX 재생을 위해 이벤트 구독    // ayo_261227
    public void SetCommandSkill(CommandSkill skill, AudioClip slotUseSFX)
    {
        if (commandSkill != null)
            commandSkill.OnUsed -= PlayUseSFX;   // 이전 스킬 구독 해제

        commandSkill = skill;
        useSFX = slotUseSFX;

        if (commandSkill != null)
            commandSkill.OnUsed += PlayUseSFX;   // 이 칸에 든 스킬만 구독
    }

    private void PlayUseSFX()
    {
        SoundManager.Instance.PlayUISFX(useSFX);
    }

    private void OnDestroy()
    {
        if (commandSkill != null)
            commandSkill.OnUsed -= PlayUseSFX;
    }

    public void OnButtonClick()
    {
        // 훈련장을 위한 사용한 적이 있는지  체크
        if(alarmIcon != null && alarmIcon.activeSelf)
            alarmIcon.SetActive(false);

        // 스킬이 설정되지 않은 경우
        if (commandSkill == null)
        {
            Debug.Log("스킬이 설정되지 않았습니다.");
            //SoundManager.Instance.PlayUnableUIClickSFX();
            return;
        }
        // 스킬이 쿨타임 중인 경우
        if (!commandSkill.IsCoolDown)                               
        {
            //commandSkillManager.ResetButton();
            Debug.Log(commandSkill.name + "이 쿨타임 중...");         
            SoundManager.Instance.PlayUnableUIClickSFX();
            return;
        }

        //inGameManager.CancleOperateState(OperateState.CS_Area);
        //, commandSkill);

        // 스킬의 타겟 타입에 따라 OperateState를 변경
        switch (commandSkillData.TargetType)
        {
            case CommandSkill.TargetType.NONE:
                inGameManager.UpdateOperateState(OperateState.DEFAULT);
                break;

            case CommandSkill.TargetType.UNIT:
                inGameManager.UpdateOperateState(OperateState.CS_Target);
                break;

            case CommandSkill.TargetType.MOUSEPOSAREA:
                inGameManager.UpdateOperateState(OperateState.CS_Area);
                break;
        }

        // 스킬 사용 중인 스킬을 CommandSkillManager에 설정 (인덱스)
        commandSkillManager.SetBeingUsedCommandSkill(index);

        // 스킬 사용
        commandSkill.Activate();
        SoundManager.Instance.PlayUIClickSFX();

    }

    public void OnPointerExit(PointerEventData eventData)
    {
        infoPanel.SetActive(false);
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (commandSkillData != null)
        {
            infoPanel.SetActive(true);
            toolTipUI.SetPanelHeight();
        }
    }
}
