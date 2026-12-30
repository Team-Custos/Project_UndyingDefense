using System.Collections.Generic;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 전투를 플레이하지 않고 로비 대화 연출(Main01~08)을 확인하는 에디터 창.
///
/// 메뉴: Tools > 대화 연출 테스트
///   [조건 테스트] 조건을 직접 켜고 끈 뒤 로비를 다시 로드해, 그 조건에서 연출이 나오는지 확인한다.
///   [대사 확인]   보고 싶은 연출을 골라 바로 재생한다.
///
/// 동작: PlayerPrefs 값을 저장하고 로비 씬을 새로 시작한다.
///       연출을 띄울지는 LobbyManager.DialogueEventInvoke()가 그대로 판단한다.
///
/// 주의: LobbyManager.DialogueEventInvoke()의 플래그 이름이나 조건을 바꾸면
///       아래 AchievedKeys, SeenKeys, Rules, Scenarios도 함께 수정해야 한다.
/// </summary>
public class DialogueTestWindow : EditorWindow
{
    private const string LobbyScenePath = "Assets/Scenes/Personal/LoPol/LobbyScene_LoPol.unity";
    private const string BackupKey = "UD_DialogueTest_Backup";              // EditorPrefs: 테스트 전 값
    private const string StartSceneFlag = "UD_DialogueTest_StartSceneSet";  // SessionState: 시작 씬을 바꿨는지

    // 게임 진행 순서대로 나열. 앞에서부터 N개를 1로 켜면 그 시점의 진행 상태가 된다.
    private static readonly string[] AchievedKeys =
    {
        "IsTutorialEnd", "TutorialWin",
        "IsUiryeongFinished", "UiryeongWin",
        "IsGeumsanFinished", "GeumsanWin",
        "HaengjuWin", "NamwonWin",
    };

    // Main01 ~ Main08을 이미 봤는지 저장하는 값. 이것도 앞에서부터 N개를 켠다.
    private static readonly string[] SeenKeys =
    {
        "FirstMainDialogue", "TutorialDialogue", "TutoWinDialogue", "UiryeongDialogue",
        "UiryeongWinDialogue", "GumsanWinDialogue", "HaengjuWinDialogue", "NamwonWinDialogue",
    };

    // 화면에 보여줄 이름. AchievedKeys와 순서가 같아야 한다.
    private static readonly string[] AchievedLabels =
    {
        "훈련장 종료", "훈련장 승리",
        "의령 종료", "의령 승리",
        "금산 종료", "금산 승리",
        "행주 승리", "남원 승리",
    };

    // 연출 하나가 나오기 위한 조건
    private class Rule
    {
        public readonly string dialogue;
        public readonly string[] on;    // 1이어야 하는 플래그
        public readonly string[] off;   // 0이어야 하는 플래그

        public Rule(string dialogue, string[] on, string[] off)
        {
            this.dialogue = dialogue;
            this.on = on;
            this.off = off;
        }
    }

    // LobbyManager.DialogueEventInvoke()의 if / else if를 같은 순서로 옮긴 표.
    // 조건표와 '예상'을 보여주는 데만 쓰고, 실제로 연출을 띄우는 데는 쓰지 않는다.
    private static readonly Rule[] Rules =
    {
        new Rule("Main01", new string[0],
            new[] { "IsTutorialEnd", "TutorialWin", "IsUiryeongFinished", "FirstMainDialogue" }),
        new Rule("Main02", new[] { "IsTutorialEnd" },
            new[] { "IsUiryeongFinished", "TutorialDialogue" }),
        new Rule("Main03", new[] { "IsTutorialEnd", "TutorialWin", "TutorialDialogue" },
            new[] { "TutoWinDialogue" }),
        new Rule("Main04", new[] { "IsTutorialEnd", "TutorialWin", "IsUiryeongFinished", "TutoWinDialogue" },
            new[] { "UiryeongDialogue" }),
        new Rule("Main05", new[] { "IsUiryeongFinished", "UiryeongWin", "UiryeongDialogue" },
            new[] { "UiryeongWinDialogue" }),
        new Rule("Main06", new[] { "IsGeumsanFinished", "GeumsanWin" },
            new[] { "GumsanWinDialogue" }),
        new Rule("Main07", new[] { "HaengjuWin" },
            new[] { "HaengjuWinDialogue" }),
        new Rule("Main08", new[] { "NamwonWin" },
            new[] { "NamwonWinDialogue" }),
    };

    private class Scenario
    {
        public readonly string title;
        public readonly string description;
        public readonly int achieved;   // AchievedKeys를 앞에서부터 몇 개 켤지
        public readonly int seen;       // SeenKeys를 앞에서부터 몇 개 켤지

        public Scenario(string title, string description, int achieved, int seen)
        {
            this.title = title;
            this.description = description;
            this.achieved = achieved;
            this.seen = seen;
        }
    }

    private static readonly Scenario[] Scenarios =
    {
        new Scenario("Main01  첫 진입",             "처음 로비에 들어왔을 때",                    0, 0),
        new Scenario("Main02  훈련장 패배",         "훈련장을 지고 나왔을 때",                    1, 1),
        new Scenario("Main02 → 03  훈련장 첫 승리", "한 번에 이겼을 때. 두 대화가 이어서 나옴",   2, 1),
        new Scenario("Main03  훈련장 재도전 승리",  "진 뒤에 다시 이겼을 때",                     2, 2),
        new Scenario("Main04  의령 패배",           "의령을 지고 나왔을 때",                      3, 3),
        new Scenario("Main04 → 05  의령 첫 승리",   "한 번에 이겼을 때. 두 대화가 이어서 나옴",   4, 3),
        new Scenario("Main05  의령 재도전 승리",    "진 뒤에 다시 이겼을 때",                     4, 4),
        new Scenario("Main06  금산 승리",           "금산을 이겼을 때",                           6, 5),
        new Scenario("Main07  행주 승리",           "행주산성을 이겼을 때",                       7, 6),
        new Scenario("Main08  남원 승리",           "남원성을 이겼을 때",                         8, 7),
    };

    // 테스트 전 값을 EditorPrefs에 JSON으로 보관하기 위한 형식
    [System.Serializable]
    private class Backup
    {
        public List<string> intKeys = new List<string>();   // 원래 저장돼 있던 키만 담는다
        public List<int> intValues = new List<int>();
        public bool hasStage;
        public string stage;
    }

    // 조건 테스트의 진행 단계
    private enum TestState { None, WaitingLobby, Watching, Done }

    // 플레이를 시작하면 스크립트가 다시 로드되므로, 유지할 값은 모두 SerializeField로 둔다.
    [SerializeField] private int tab;
    [SerializeField] private Vector2 scroll;
    [SerializeField] private bool showFlags;

    [SerializeField] private bool[] achieved;       // 체크박스 상태 (AchievedKeys 순서)
    [SerializeField] private bool[] seen;           // 체크박스 상태 (SeenKeys 순서)

    [SerializeField] private TestState state;
    [SerializeField] private int previousSceneHandle;   // 로드 전 씬. 새 로비와 구분하는 데 쓴다.
    [SerializeField] private int lobbySceneHandle;
    [SerializeField] private int lobbyFrame;
    [SerializeField] private bool[] testedSeen;         // 로드 직전의 본 기록
    [SerializeField] private string expected;
    [SerializeField] private List<string> played = new List<string>();  // 로드 후 실제로 실행된 연출
    [SerializeField] private bool dialogueOpened;
    [SerializeField] private string playedObject;

    [MenuItem("Tools/대화 연출 테스트")]
    private static void Open()
    {
        var window = GetWindow<DialogueTestWindow>("대화 연출 테스트");
        window.minSize = new Vector2(420f, 420f);
    }

    private void OnEnable()
    {
        // 창을 처음 열면 현재 저장된 값으로 체크박스를 채운다.
        if (achieved == null || achieved.Length != AchievedKeys.Length ||
            seen == null || seen.Length != SeenKeys.Length)
            LoadToggles();
    }

    // ---------- 화면 ----------

    private void OnGUI()
    {
        tab = GUILayout.Toolbar(tab, new[] { "조건 테스트", "대사 확인" });
        scroll = EditorGUILayout.BeginScrollView(scroll);

        if (tab == 0)
            DrawConditionTest();
        else
            DrawScenarios();

        EditorGUILayout.Space();

        bool canRestore = EditorPrefs.HasKey(BackupKey) && !EditorApplication.isPlayingOrWillChangePlaymode;
        using (new EditorGUI.DisabledScope(!canRestore))
        {
            if (GUILayout.Button("테스트 전 상태로 복원 (플레이를 멈춘 뒤)", GUILayout.Height(28f)))
            {
                RestoreBackup();
                LoadToggles();
                state = TestState.None;
            }
        }

        EditorGUILayout.Space();
        showFlags = EditorGUILayout.Foldout(showFlags, "현재 저장된 값 보기", true);
        if (showFlags)
            DrawFlags();

        EditorGUILayout.EndScrollView();
    }

    // 플레이 모드로 바뀌는 중이거나 컴파일 중에는 실행 버튼을 누르지 못하게 한다.
    private static bool IsBusy()
    {
        return EditorApplication.isCompiling ||
               EditorApplication.isPlayingOrWillChangePlaymode != EditorApplication.isPlaying;
    }

    // ---------- 조건 테스트 탭 ----------

    private void DrawConditionTest()
    {
        EditorGUILayout.HelpBox(
            "조건을 켜고 끈 뒤 로비를 다시 로드하면, 그 조건에서 연출이 나오는지 확인할 수 있습니다.",
            MessageType.Info);

        using (new EditorGUILayout.HorizontalScope())
        {
            DrawToggles("달성 조건", achieved, AchievedKeys);
            DrawToggles("대화를 본 기록", seen, SeenKeys);
        }

        using (new EditorGUILayout.HorizontalScope())
        {
            if (GUILayout.Button("모두 끄기"))
            {
                achieved = new bool[AchievedKeys.Length];
                seen = new bool[SeenKeys.Length];
            }
            if (GUILayout.Button("현재 저장된 값 불러오기"))
                LoadToggles();
        }

        using (new EditorGUI.DisabledScope(IsBusy()))
        {
            if (GUILayout.Button("이 조건으로 로비 다시 로드", GUILayout.Height(34f)))
            {
                RunConditionTest();
                GUIUtility.ExitGUI();
            }
        }

        DrawResult();
        DrawRules();
    }

    private static void DrawToggles(string title, bool[] values, string[] keys)
    {
        using (new EditorGUILayout.VerticalScope(GUILayout.MinWidth(190f)))
        {
            EditorGUILayout.LabelField(title, EditorStyles.boldLabel, GUILayout.MinWidth(0f));
            for (int i = 0; i < keys.Length; i++)
                values[i] = EditorGUILayout.ToggleLeft(
                    new GUIContent(LabelOf(keys[i]), keys[i]), values[i], GUILayout.MinWidth(0f));
        }
    }

    // 지금 체크한 값으로 연출마다 어떤 조건이 맞고 안 맞는지 보여준다.
    private void DrawRules()
    {
        EditorGUILayout.Space();
        EditorGUILayout.LabelField("연출별로 필요한 조건 (위에서부터 검사)", EditorStyles.boldLabel);

        var style = new GUIStyle(EditorStyles.label) { richText = true, wordWrap = true };
        string next = FindExpected();

        foreach (Rule rule in Rules)
        {
            using (new EditorGUILayout.HorizontalScope(EditorStyles.helpBox))
            {
                GUILayout.Label(rule.dialogue, EditorStyles.boldLabel, GUILayout.Width(54f));

                var sb = new StringBuilder();
                foreach (string key in rule.on) AppendCondition(sb, key, true);
                foreach (string key in rule.off) AppendCondition(sb, key, false);
                GUILayout.Label(sb.ToString(), style);

                // 조건이 맞아도 앞의 연출이 먼저 걸리면 이번 로드에서는 나오지 않는다.
                string mark = !IsSatisfied(rule) ? "" : rule.dialogue == next ? "나올 차례" : "앞 연출에 밀림";
                GUILayout.Label(mark, EditorStyles.boldLabel, GUILayout.Width(88f));
            }
        }
    }

    private void AppendCondition(StringBuilder sb, string key, bool required)
    {
        bool match = IsChecked(key) == required;
        string color = EditorGUIUtility.isProSkin
            ? (match ? "#8FD694" : "#FF8B8B")
            : (match ? "#1B6B22" : "#B00020");
        sb.Append($"<color={color}>{(match ? "✓" : "✗")} {LabelOf(key)} {(required ? "켜짐" : "꺼짐")}</color>    ");
    }

    private void DrawResult()
    {
        if (state == TestState.None)
            return;

        if (state == TestState.WaitingLobby)
        {
            EditorGUILayout.HelpBox($"예상: {expected}\n로비가 시작되기를 기다리는 중입니다.", MessageType.None);
            return;
        }

        string first = played.Count > 0 ? played[0] : NoDialogue;
        var sb = new StringBuilder();
        sb.AppendLine($"예상: {expected}");
        sb.Append($"실제 결과: {first}");

        bool ok = first == expected;
        if (played.Count > 0)
        {
            // 본 기록만 바뀌고 대화창이 안 열렸다면 이벤트 연결이 빠진 것이다.
            sb.Append($"\n대화창: {(dialogueOpened ? "열림" : "열리지 않음")}, 재생한 대화 오브젝트: {playedObject}");
            ok &= dialogueOpened;
        }
        if (played.Count > 1)
            sb.Append($"\n이어서 나온 연출: {string.Join(", ", played.GetRange(1, played.Count - 1))}");

        EditorGUILayout.HelpBox(sb.ToString(), ok ? MessageType.Info : MessageType.Error);
    }

    private const string NoDialogue = "연출 없음";

    private static string LabelOf(string key)
    {
        int index = System.Array.IndexOf(AchievedKeys, key);
        if (index >= 0) return AchievedLabels[index];
        return $"{Rules[System.Array.IndexOf(SeenKeys, key)].dialogue} 봄";
    }

    private bool IsChecked(string key)
    {
        int index = System.Array.IndexOf(AchievedKeys, key);
        return index >= 0 ? achieved[index] : seen[System.Array.IndexOf(SeenKeys, key)];
    }

    private bool IsSatisfied(Rule rule)
    {
        foreach (string key in rule.on)
            if (!IsChecked(key)) return false;
        foreach (string key in rule.off)
            if (IsChecked(key)) return false;
        return true;
    }

    private string FindExpected()
    {
        foreach (Rule rule in Rules)
            if (IsSatisfied(rule)) return rule.dialogue;
        return NoDialogue;
    }

    private void LoadToggles()
    {
        achieved = System.Array.ConvertAll(AchievedKeys, IsOn);
        seen = System.Array.ConvertAll(SeenKeys, IsOn);
    }

    private void RunConditionTest()
    {
        SceneAsset lobby = FindLobby();
        if (lobby == null) return;

        SaveBackupOnce();
        WriteFlags(achieved, seen);

        expected = FindExpected();
        testedSeen = (bool[])seen.Clone();
        played.Clear();
        dialogueOpened = false;
        playedObject = "";
        previousSceneHandle = EditorApplication.isPlaying ? SceneManager.GetActiveScene().handle : 0;
        lobbySceneHandle = 0;
        state = TestState.WaitingLobby;
        Debug.Log($"[대화 연출 테스트] 조건 테스트 시작. 예상: {expected}");

        StartLobby(lobby);
    }

    // ---------- 실제 결과 확인 ----------

    // 창이 보이는 동안 Unity가 1초에 여러 번 호출한다.
    private void Update()
    {
        if (state != TestState.WaitingLobby && state != TestState.Watching)
            return;

        if (!EditorApplication.isPlaying)
        {
            // 플레이가 시작되는 중이면 기다리고, 멈췄다면 마지막 결과를 남기고 끝낸다.
            if (!EditorApplication.isPlayingOrWillChangePlaymode)
            {
                state = state == TestState.Watching ? TestState.Done : TestState.None;
                Repaint();
            }
            return;
        }

        Scene scene = SceneManager.GetActiveScene();

        if (state == TestState.WaitingLobby)
        {
            if (scene.path != LobbyScenePath || !scene.isLoaded || scene.handle == previousSceneHandle)
                return;

            if (lobbySceneHandle != scene.handle)
            {
                lobbySceneHandle = scene.handle;
                lobbyFrame = Time.frameCount;
            }
            // LobbyManager.Start()가 확실히 끝나도록 몇 프레임 기다린다.
            if (Time.frameCount < lobbyFrame + 3)
                return;
            state = TestState.Watching;
        }
        else if (scene.handle != lobbySceneHandle)
        {
            // 로비를 나가면 그 뒤에 바뀌는 값은 이 테스트의 결과가 아니다.
            state = TestState.Done;
            Repaint();
            return;
        }

        CollectPlayed();
    }

    // LobbyManager는 연출을 띄울 때 해당 본 기록을 1로 바꾼다. 로드 전과 비교해 어떤 연출이 실행됐는지 찾는다.
    private void CollectPlayed()
    {
        for (int i = 0; i < SeenKeys.Length; i++)
        {
            string dialogue = Rules[i].dialogue;
            if (testedSeen[i] || !IsOn(SeenKeys[i]) || played.Contains(dialogue))
                continue;

            played.Add(dialogue);
            if (played.Count == 1)
            {
                // DialogueUI는 로비에서 꺼진 채로 시작하고 대화를 띄울 때 켜진다.
                dialogueOpened = FindObjectOfType<DialogueUI>() != null;
                playedObject = CurrentDialogueObject();
            }
            Debug.Log($"[대화 연출 테스트] 실제로 나온 연출: {dialogue}");
        }
        Repaint();
    }

    // DialogueManager가 지금 재생 중인 SpeakingArray의 이름. protected 필드라 리플렉션으로 읽는다.
    private static string CurrentDialogueObject()
    {
        FieldInfo field = typeof(DialogueManager).GetField("currentSpeakingArray",
            BindingFlags.Instance | BindingFlags.NonPublic);
        if (field == null) return "확인할 수 없음";

        foreach (DialogueManager manager in FindObjectsOfType<DialogueManager>())
        {
            var current = field.GetValue(manager) as SpeakingArray;
            if (current != null) return current.name;
        }
        return "없음";
    }

    // ---------- 대사 확인 탭 ----------

    private void DrawScenarios()
    {
        EditorGUILayout.HelpBox(
            "버튼을 누르면 필요한 조건이 자동으로 저장되고, 로비가 새로 시작되면서 해당 대화가 나옵니다.",
            MessageType.Info);

        using (new EditorGUI.DisabledScope(IsBusy()))
        {
            foreach (Scenario scenario in Scenarios)
            {
                if (GUILayout.Button(new GUIContent(scenario.title, scenario.description), GUILayout.Height(28f)))
                {
                    RunScenario(scenario);
                    GUIUtility.ExitGUI();
                }
                EditorGUILayout.LabelField(scenario.description, EditorStyles.miniLabel);
            }
        }
    }

    private void RunScenario(Scenario scenario)
    {
        SceneAsset lobby = FindLobby();
        if (lobby == null) return;

        state = TestState.None;     // 이전 조건 테스트의 결과와 섞이지 않게 한다.
        SaveBackupOnce();
        WriteScenario(scenario);
        Debug.Log($"[대화 연출 테스트] {scenario.title}");
        StartLobby(lobby);
    }

    private void DrawFlags()
    {
        EditorGUILayout.LabelField("달성 플래그", EditorStyles.boldLabel);
        foreach (string key in AchievedKeys)
            EditorGUILayout.LabelField(key, PlayerPrefs.GetInt(key).ToString());

        EditorGUILayout.LabelField("본 대화", EditorStyles.boldLabel);
        foreach (string key in SeenKeys)
            EditorGUILayout.LabelField(key, PlayerPrefs.GetInt(key).ToString());

        EditorGUILayout.LabelField("전장 (ID, 해금, 종료, 기록)", EditorStyles.boldLabel);
        EditorGUILayout.TextArea(PlayerPrefs.GetString("stage"));
    }

    // 플레이 중에 값이 바뀌어도 '현재 저장된 값'이 갱신되도록 주기적으로 다시 그린다.
    private void OnInspectorUpdate()
    {
        if (showFlags)
            Repaint();
    }

    // ---------- 실행 ----------

    private static SceneAsset FindLobby()
    {
        var lobby = AssetDatabase.LoadAssetAtPath<SceneAsset>(LobbyScenePath);
        if (lobby == null)
            EditorUtility.DisplayDialog("대화 연출 테스트",
                "로비 씬을 찾을 수 없습니다.\n" + LobbyScenePath + "\n씬을 옮겼다면 LobbyScenePath를 수정해 주세요.", "확인");
        return lobby;
    }

    private static void StartLobby(SceneAsset lobby)
    {
        if (EditorApplication.isPlaying)
        {
            Time.timeScale = 1f;    // 전투 일시정지 중에 눌러도 연출이 멈추지 않게 한다.
            EditorSceneManager.LoadSceneInPlayMode(LobbyScenePath, new LoadSceneParameters(LoadSceneMode.Single));
        }
        else
        {
            // 지금 열어 둔 씬은 그대로 두고, 플레이만 로비에서 시작한다.
            EditorSceneManager.playModeStartScene = lobby;
            SessionState.SetBool(StartSceneFlag, true);
            EditorApplication.isPlaying = true;
        }
    }

    private static void WriteScenario(Scenario scenario)
    {
        var achievedValues = new bool[AchievedKeys.Length];
        for (int i = 0; i < achievedValues.Length; i++) achievedValues[i] = i < scenario.achieved;

        var seenValues = new bool[SeenKeys.Length];
        for (int i = 0; i < seenValues.Length; i++) seenValues[i] = i < scenario.seen;

        WriteFlags(achievedValues, seenValues);
    }

    private static void WriteFlags(bool[] achievedValues, bool[] seenValues)
    {
        for (int i = 0; i < AchievedKeys.Length; i++)
            PlayerPrefs.SetInt(AchievedKeys[i], achievedValues[i] ? 1 : 0);

        for (int i = 0; i < SeenKeys.Length; i++)
            PlayerPrefs.SetInt(SeenKeys[i], seenValues[i] ? 1 : 0);

        PlayerPrefs.SetString("stage", BuildStageData());
        PlayerPrefs.SetInt("SetBeginningStage", 1);     // StagePrefsData가 초기 데이터로 덮어쓰지 않게 한다.
        PlayerPrefs.Save();
    }

    // StagePrefsData.SaveStageData()와 같은 "ID,해금,종료,기록" 형식으로 만든다.
    private static string BuildStageData()
    {
        var sb = new StringBuilder();
        AppendStage(sb, "UNQ_uiryeong", IsOn("TutorialWin"), IsOn("IsUiryeongFinished"));
        AppendStage(sb, "UNQ_gumsanCastle", IsOn("UiryeongWin"), IsOn("IsGeumsanFinished"));
        AppendStage(sb, "UNQ_namhanFortress", IsOn("GeumsanWin"), IsOn("HaengjuWin"));
        AppendStage(sb, "UNQ_namwonCastle", IsOn("HaengjuWin"), IsOn("NamwonWin"));
        AppendStage(sb, "UNQ_tutorial", false, IsOn("IsTutorialEnd"));  // 훈련장은 게임에서도 해금 값을 쓰지 않는다.
        return sb.ToString();
    }

    private static void AppendStage(StringBuilder sb, string id, bool isOpen, bool isEnd)
    {
        sb.Append($"{id},{(isOpen ? 1 : 0)},{(isEnd ? 1 : 0)},0\n");
    }

    private static bool IsOn(string key)
    {
        return PlayerPrefs.GetInt(key) == 1;
    }

    // ---------- 백업과 복원 ----------

    private static IEnumerable<string> AllIntKeys()
    {
        foreach (string key in AchievedKeys) yield return key;
        foreach (string key in SeenKeys) yield return key;
        yield return "SetBeginningStage";
    }

    // 연속으로 여러 연출을 눌러도 맨 처음 값만 보관한다.
    private static void SaveBackupOnce()
    {
        if (EditorPrefs.HasKey(BackupKey))
            return;

        var backup = new Backup
        {
            hasStage = PlayerPrefs.HasKey("stage"),
            stage = PlayerPrefs.GetString("stage"),
        };
        foreach (string key in AllIntKeys())
        {
            if (!PlayerPrefs.HasKey(key)) continue;
            backup.intKeys.Add(key);
            backup.intValues.Add(PlayerPrefs.GetInt(key));
        }
        EditorPrefs.SetString(BackupKey, JsonUtility.ToJson(backup));
    }

    private static void RestoreBackup()
    {
        var backup = JsonUtility.FromJson<Backup>(EditorPrefs.GetString(BackupKey));

        foreach (string key in AllIntKeys())
        {
            int index = backup.intKeys.IndexOf(key);
            if (index >= 0) PlayerPrefs.SetInt(key, backup.intValues[index]);
            else PlayerPrefs.DeleteKey(key);
        }

        if (backup.hasStage) PlayerPrefs.SetString("stage", backup.stage);
        else PlayerPrefs.DeleteKey("stage");

        PlayerPrefs.Save();
        EditorPrefs.DeleteKey(BackupKey);
        Debug.Log("[대화 연출 테스트] 테스트 전 상태로 복원했습니다.");
    }

    // ---------- 플레이 종료 후 정리 ----------

    // 스크립트가 다시 로드될 때마다 등록되므로, 플레이 중에 창을 닫아도 정리된다.
    [InitializeOnLoadMethod]
    private static void RegisterCleanup()
    {
        EditorApplication.playModeStateChanged += state =>
        {
            if (state != PlayModeStateChange.EnteredEditMode || !SessionState.GetBool(StartSceneFlag, false))
                return;

            // 되돌리지 않으면 이후 일반 플레이 버튼도 계속 로비에서 시작한다.
            EditorSceneManager.playModeStartScene = null;
            SessionState.EraseBool(StartSceneFlag);
        };
    }
}
