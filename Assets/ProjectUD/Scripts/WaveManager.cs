using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Localization.Settings;
using UnityEngine.ResourceManagement.AsyncOperations;
using static StagePrefsData;

public class WaveManager : MonoBehaviour
{
    public enum waveSfx
    {
        sfx_waveWin,                //  웨이브 방어 성공
        sfx_wavePrepare,            //  웨이브 준비 단계 알림
        sfx_waveStart,              //  웨이브 시작 알림
        sfx_battleLose,             //  전투 패배
        sfx_battleWin               //  전투 승리
    }

    [SerializeField] private InGameManager inGameManager;
    [SerializeField] private EnemyUnitSpawner enemyUnitSpawner;
    [SerializeField] private IngameScreenUI ingameScreenUI;
    //[SerializeField] private UpgradeMenuUI upgradeMenuUI;     // 리팩토링으로 참조없음. 삭제!
    [SerializeField] private Fortress fortress;
    [SerializeField] private AudioClip[] waveSfxClip;
    [SerializeField] private WaveData[] waveDatas; // 웨이브 데이터
    [SerializeField] private DollyCamera dollyCamera;
    [SerializeField] private WaveDataLoader waveDataLoader;
    [SerializeField] private AllyUnitSpawner allyUnitSpawner;

    [Header("■ Wave Options")] // 웨이브에 사용되는 변수들
    [SerializeField] private bool isTutorial = false;
    private int curWave = 0; // 현재 웨이브
    private float waveTimer = 20f;
    private bool isWaveEnd = true;  // 웨이브가 끝났는지 여부
    private bool isWaveWait = true; // 웨이브 준비 상태
    private float waveDelay = 4.0f;
    private bool isFortressAttacked = false;

    //private AudioSource audioSource;
    //[SerializeField] private AudioClip waveActiveSFX; // 웨이브 진행음

    public bool IsWaveEnd => isWaveEnd;
    public int CurWave => curWave;
    public bool IsTutorial => isTutorial;

    [Header("StagePrefsData")]
    [SerializeField] private StagePrefsData stagePrefsData;

    private void Update()
    {
        if (isWaveWait)
            return;

        if (isWaveEnd) // 웨이브 대기 상태
        {
            waveDelay -= Time.deltaTime;

            if(waveDelay <= 0f)
            {
                waveTimer -= Time.deltaTime;
                ingameScreenUI.ShowTimer();

                //--Localize 260829 _ ayo
                string waveTimerText = LocalizationSettings.StringDatabase.
                    GetLocalizedString("IngameUI", "NTF_battleReadyTime",
                    new object[] { new { sec = (int)waveTimer, num = curWave + 1 } });
                ingameScreenUI.SetNoticeText(waveTimerText);
                //ingameScreenUI.SetNoticeText("웨이브 시작까지 " + (int)waveTimer + "초");

                if (waveTimer <= 0f)
                {
                    ingameScreenUI.HideTimer();
                    isWaveEnd = false;
                    curWave++;
                    enemyUnitSpawner.StartSpawn(waveDatas[curWave - 1]);

                    ingameScreenUI.SetWaveNumber(curWave, waveDatas.Length, false);
                    //--Localize
                    ingameScreenUI.ShowNotice(curWave + "차 침공 시작");
                    ShowWaveStart("NTF_battleWaveStart", curWave);
                    allyUnitSpawner.SetAlliesToIdle(isWaveEnd);

                    SoundManager.Instance.PlayUISFX(waveSfxClip[(int)waveSfx.sfx_waveStart]);
                    fortress.ResetFortressState();
                    waveTimer = 20f;
                    waveDelay = 4f;

                    //if(audioSource == null)
                    //    audioSource = SoundManager.Instance.GetAudioSource();

                    //SoundManager.Instance.PlayLoopSFX(waveActiveSFX, fortress.transform.position, audioSource);

                    // 웨이브 시작
                }
            }
        }
    }
    //--Localize Smart용 함수 추가
    public void ShowWaveStart(string key, int waveNum)
    {
        // string table = "IngameUI"; // 씌는 Table 이름
        // string key = "NTF_battleWaveStart";

        //LocalizationSettings.StringDatabase
        //    .GetLocalizedStringAsync("IngameUI", key, waveNum)
        //    .Completed += handle =>
        //    {
        //        //yourTextMeshPro.text = handle.Result;
        //        ingameScreenUI.ShowNotice(handle.Result);
        //    };
    }


    public void SetWaverTimerEnd()
    {
        waveTimer = 0.0f;
    }

    public void SetWaveEnd()
    {
        if (curWave >= waveDataLoader.WaveDataList.Count)//waveDatas.Length)
        {
            SoundManager.Instance.StopBGM();

            if (isTutorial)
                SetTutorialEnd();
            else
                inGameManager.SetMeritPoint(curWave, true);

            inGameManager.WinGame();
        }
        else
        {
            //--Localize
            ingameScreenUI.ShowNotice(LocalizationSettings.StringDatabase.
                    GetLocalizedString("IngameUI", "NTF_battleWaveWin", LocalizationSettings.SelectedLocale));
            //ingameScreenUI.ShowNotice("방어 성공");
            //---
            //---
            SoundManager.Instance.PlayUISFX(waveSfxClip[(int)waveSfx.sfx_waveWin]);

            inGameManager.SetGold(waveDatas[curWave - 1].Reward, true);
            //ingameScreenUI.SetspawnBtnPriceTextColor();
            //upgradeMenuUI.UpdateUpgradeCostTxt();               // 삭제 예정 코드_261021
            //upgradeMenuUI.UpdateCostTxtColor(inGameManager.inGameGold);     // 리팩토링 코드


            isWaveEnd = true;
            isFortressAttacked = false;

            // 웨이브 종료


            allyUnitSpawner.SetAlliesToIdle(isWaveEnd);

            EnterPreparePhase();  // 다음 웨이브 준비 단계 진입

            //SoundManager.Instance.StopLoopSFX(audioSource);
        }
    }

    private void SetTutorialEnd()   // 나중에 StagePrefsData로 메서드 옮기기
    {
        //PlayerPrefs.SetInt("IsTutorialEnd", 1);

        ////StageData stagedata = stagePrefsData.GetStageData("UNQ_gumsanCastle");
        //// 의령 전장 오픈
        //StageData stagedata = stagePrefsData.GetStageData("UNQ_uiryeong");
        //if (!stagedata.isOpen)
        //{
        //    stagedata.isOpen = true;
        //}
        //stagePrefsData.SaveStageData();
    }

    public void StartWave()
    {
        isWaveWait = false;
        EnterPreparePhase();      // 첫 웨이브
    }

    public void PlayLoseSfx()
    {
        SoundManager.Instance.PlayUISFX(waveSfxClip[(int)waveSfx.sfx_battleLose]);
    }

    private void EnterPreparePhase()
    {
        ingameScreenUI.SetWaveNumber(curWave + 1, waveDatas.Length, false);
    }
}
