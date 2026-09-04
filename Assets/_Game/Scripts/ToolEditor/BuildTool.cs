#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;
using UnityEditor.Build.Reporting;
using System.IO;
using System.Linq;

/// <summary>
/// Unity Build Tool - Editor Only
/// Supports 3 build modes: APK Release, AAB Release, APK Development
/// </summary>
public class BuildTool : EditorWindow
{
    // ─── Keystore passwords ───────────────────────────────────────────
    private string keystorePass = "123456";
    private string keyaliasPass = "123456";

    // ─── APK Release settings ─────────────────────────────────────────
    private bool apk_debugEnabled = true;   // SRDebugger + GameManager.enableLog
    private bool apk_isMarketing  = false;  // ManagerAds.isMaketing

    // ─── AAB Release settings ─────────────────────────────────────────
    private string currentVersion     = "";
    private int    currentVersionCode = 1;
    private bool   abb_bumpVersion    = true;

    // ─── APK Development settings ─────────────────────────────────────
    private bool dev_isMarketing = false;
    private bool dev_enableLog   = true;   // GameManager.enableLog – default ON so logs show in Editor

    // ─── Path Settings ────────────────────────────────────────────────
    private bool   showPathSettings = false;

    // SRDebugger asset path
    private string srDebuggerPath = "Assets/StompyRobot/SRDebugger/usr/Resources/SRDebugger/Settings.asset";

    // ManagerAds: full scene path (e.g. Assets/Scenes/Loading.unity)
    private string managerAdsScenePath = "Assets/Scenes/Loading.unity";

    // GameManager: full scene path (may be different from ManagerAds scene)
    private string gameManagerScenePath = "Assets/Scenes/Main.unity";

    // ─── Path verification state ──────────────────────────────────────
    private enum VerifyState { None, OK, Fail }
    private VerifyState srVerifyState          = VerifyState.None;
    private VerifyState managerAdsVerifyState  = VerifyState.None;
    private VerifyState gameManagerVerifyState = VerifyState.None;

    // ─── Dirty-scene guard ────────────────────────────────────
    private bool managerAdsSceneDirty = false;
    private bool gameManagerSceneDirty = false;

    // Guard flag – prevents verify re-entry caused by CloseScene triggering a GUI repaint
    private bool isVerifying = false;

    // ─── Build output directory ───────────────────────────────────────
    private string buildOutputDir = "";   // set in LoadPrefs; default = <ProjectRoot>/<ProductName>/

    // ─── UI state ─────────────────────────────────────────────────────
    private int selectedTab = 0;
    private readonly string[] tabNames = { "APK Release", "AAB Release", "APK Dev (Profile)" };
    private Vector2 scrollPos;

    // ─── Style cache ──────────────────────────────────────────────────
    private GUIStyle headerStyle;
    private GUIStyle sectionStyle;
    private GUIStyle warningStyle;
    private GUIStyle okStyle;
    private GUIStyle failStyle;
    private bool stylesInitialized = false;

    // ─── EditorPrefs keys ─────────────────────────────────────────────
    private const string PREF_SR_PATH            = "BuildTool_SRDebuggerPath";
    private const string PREF_MANAGER_ADS_SCENE  = "BuildTool_ManagerAdsScenePath";
    private const string PREF_GAME_MANAGER_SCENE = "BuildTool_GameManagerScenePath";
    // Per-project key (hashed) so different projects don't share the same output dir
    private string PREF_OUTPUT_DIR => "BuildTool_OutputDir_" + Application.dataPath.GetHashCode();

    // ══════════════════════════════════════════════════════════════════
    // INIT
    // ══════════════════════════════════════════════════════════════════

    [MenuItem("Tools/Build Tool")]
    public static void ShowWindow()
    {
        var window = GetWindow<BuildTool>("Build Tool");
        window.minSize = new Vector2(460, 620);
        window.LoadPrefs();
        window.LoadCurrentPlayerSettings();
    }

    private void LoadPrefs()
    {
        srDebuggerPath       = EditorPrefs.GetString(PREF_SR_PATH,            srDebuggerPath);
        managerAdsScenePath  = EditorPrefs.GetString(PREF_MANAGER_ADS_SCENE,  managerAdsScenePath);
        gameManagerScenePath = EditorPrefs.GetString(PREF_GAME_MANAGER_SCENE, gameManagerScenePath);

        // Default output dir: <ProjectRoot>/<ProductName>/  (spaces stripped)
        string defaultOut = Path.GetFullPath(Path.Combine(
            Application.dataPath, "../",
            string.Concat(Application.productName.Split(Path.GetInvalidFileNameChars()))));
        buildOutputDir = EditorPrefs.GetString(PREF_OUTPUT_DIR, defaultOut);
    }

    private void SavePrefs()
    {
        EditorPrefs.SetString(PREF_SR_PATH,            srDebuggerPath);
        EditorPrefs.SetString(PREF_MANAGER_ADS_SCENE,  managerAdsScenePath);
        EditorPrefs.SetString(PREF_GAME_MANAGER_SCENE, gameManagerScenePath);
        EditorPrefs.SetString(PREF_OUTPUT_DIR,         buildOutputDir);
    }

    private void LoadCurrentPlayerSettings()
    {
        currentVersion     = PlayerSettings.bundleVersion;
        currentVersionCode = PlayerSettings.Android.bundleVersionCode;
    }

    private void InitStyles()
    {
        if (stylesInitialized) return;

        headerStyle = new GUIStyle(EditorStyles.boldLabel)
        {
            fontSize  = 14,
            alignment = TextAnchor.MiddleCenter
        };
        headerStyle.normal.textColor = new Color(0.2f, 0.6f, 1f);

        sectionStyle = new GUIStyle(EditorStyles.helpBox)
        {
            padding = new RectOffset(10, 10, 8, 8)
        };

        warningStyle = new GUIStyle(EditorStyles.label);
        warningStyle.normal.textColor = new Color(1f, 0.6f, 0f);

        okStyle = new GUIStyle(EditorStyles.label);
        okStyle.normal.textColor = new Color(0.2f, 0.85f, 0.2f);

        failStyle = new GUIStyle(EditorStyles.label);
        failStyle.normal.textColor = new Color(1f, 0.2f, 0.2f);

        stylesInitialized = true;
    }

    // ══════════════════════════════════════════════════════════════════
    // MAIN GUI
    // ══════════════════════════════════════════════════════════════════

    private void OnGUI()
    {
        InitStyles();
        scrollPos = EditorGUILayout.BeginScrollView(scrollPos);

        EditorGUILayout.Space(8);
        EditorGUILayout.LabelField("⚙  Unity Build Tool", headerStyle, GUILayout.Height(28));
        EditorGUILayout.Space(4);
        DrawHorizontalLine();

        // ── Keystore ──────────────────────────────────────────────────
        EditorGUILayout.Space(6);
        EditorGUILayout.BeginVertical(sectionStyle);
        EditorGUILayout.LabelField("🔑 Keystore / Signing", EditorStyles.boldLabel);
        EditorGUILayout.Space(2);
        keystorePass = EditorGUILayout.PasswordField("Keystore Password", keystorePass);
        keyaliasPass = EditorGUILayout.PasswordField("Key Alias Password", keyaliasPass);
        EditorGUILayout.EndVertical();

        EditorGUILayout.Space(6);

        DrawPathSettings();

        EditorGUILayout.Space(6);

        selectedTab = GUILayout.Toolbar(selectedTab, tabNames, GUILayout.Height(28));
        EditorGUILayout.Space(6);

        switch (selectedTab)
        {
            case 0: DrawAPKReleaseTab(); break;
            case 1: DrawAABReleaseTab(); break;
            case 2: DrawAPKDevTab();     break;
        }

        EditorGUILayout.EndScrollView();
    }

    // ══════════════════════════════════════════════════════════════════
    // PATH SETTINGS PANEL
    // ══════════════════════════════════════════════════════════════════

    private void DrawPathSettings()
    {
        EditorGUILayout.BeginVertical(sectionStyle);
        showPathSettings = EditorGUILayout.Foldout(
            showPathSettings, "🗂  Path & Asset Settings", true, EditorStyles.foldoutHeader);

        if (!showPathSettings) { EditorGUILayout.EndVertical(); return; }

        EditorGUILayout.Space(6);

        // ── SRDebugger ────────────────────────────────────────────────
        DrawSectionLabel("SRDebugger Settings Asset");
        DrawPathRow(ref srDebuggerPath, "asset", () => srVerifyState = VerifyState.None);
        DrawVerifyRow("✔ Verify SRDebugger", VerifySRDebugger, srVerifyState, null);
        EditorGUILayout.HelpBox(
            "SRDebugger field names used:\n" +
            "• LoadingMode        (0=Disabled, 1=Automatic)\n" +
            "• DefaultTriggerMode (0=Off, 1=Standard)\n" +
            "• TriggerMode / EnableTrigger (older versions)\n\n" +
            "Open the .asset in Debug Inspector to verify field names.",
            MessageType.None);

        EditorGUILayout.Space(8);

        // ── ManagerAds scene ──────────────────────────────────────────
        DrawSectionLabel("ManagerAds Scene Path  (.unity)");
        DrawPathRow(ref managerAdsScenePath, "unity", () => managerAdsVerifyState = VerifyState.None);
        DrawVerifyRow("✔ Verify ManagerAds", VerifyManagerAds, managerAdsVerifyState,
            "Scene & ManagerAds component found");
        EditorGUILayout.HelpBox(
            "ManagerAds field used: isMaketing  (bool)\n" +
            "C# Reflection is used as fallback if SerializedObject lookup fails.",
            MessageType.None);

        EditorGUILayout.Space(8);

        // ── GameManager scene ─────────────────────────────────────────
        DrawSectionLabel("GameManager Scene Path  (.unity)");
        DrawPathRow(ref gameManagerScenePath, "unity", () => gameManagerVerifyState = VerifyState.None);
        DrawVerifyRow("✔ Verify GameManager", VerifyGameManager, gameManagerVerifyState,
            "Scene & GameManager component found");
        EditorGUILayout.HelpBox(
            "GameManager field used: enableLog  (bool, default true)\n" +
            "This is the logging middleware — turning it off suppresses ALL Debug.Log,\n" +
            "including in the Editor. C# Reflection is used as fallback.",
            MessageType.None);

        EditorGUILayout.Space(8);

        // ── Build output directory ─────────────────────────────────────
        DrawSectionLabel("Build Output Directory");
        DrawOutputDirRow();
        EditorGUILayout.HelpBox(
            "Files are saved directly into this folder with auto-generated names.\n" +
            $"Default: <ProjectRoot>/{string.Concat(Application.productName.Split(Path.GetInvalidFileNameChars()))}/",
            MessageType.None);

        EditorGUILayout.Space(4);
        EditorGUILayout.EndVertical();
    }

    private void DrawOutputDirRow()
    {
        EditorGUILayout.BeginHorizontal();
        EditorGUI.BeginChangeCheck();
        string newVal = EditorGUILayout.TextField(buildOutputDir);
        if (EditorGUI.EndChangeCheck() && newVal != buildOutputDir)
        {
            buildOutputDir = newVal;
            SavePrefs();
        }
        if (GUILayout.Button("Browse", GUILayout.Width(60)))
        {
            string picked = EditorUtility.OpenFolderPanel("Select build output folder",
                Directory.Exists(buildOutputDir) ? buildOutputDir : Application.dataPath, "");
            if (!string.IsNullOrEmpty(picked) && picked != buildOutputDir)
            {
                buildOutputDir = picked;
                SavePrefs();
            }
        }
        EditorGUILayout.EndHorizontal();
    }

    private void DrawSectionLabel(string label)
    {
        EditorGUILayout.LabelField(label, EditorStyles.boldLabel);
    }

    /// <summary>Text field + Browse button for a path variable.</summary>
    private void DrawPathRow(ref string pathVar, string fileExt, System.Action onChanged)
    {
        EditorGUILayout.BeginHorizontal();
        EditorGUI.BeginChangeCheck();
        string newVal = EditorGUILayout.TextField(pathVar);
        if (EditorGUI.EndChangeCheck() && newVal != pathVar)
        {
            pathVar = newVal;
            onChanged?.Invoke();
            SavePrefs();
        }

        if (GUILayout.Button("Browse", GUILayout.Width(60)))
        {
            string picked = EditorUtility.OpenFilePanel("Select file", "Assets", fileExt);
            if (!string.IsNullOrEmpty(picked))  // only act if user didn't cancel
            {
                if (picked.StartsWith(Application.dataPath))
                    picked = "Assets" + picked.Substring(Application.dataPath.Length);
                if (picked != pathVar)           // only reset state if path actually changed
                {
                    pathVar = picked;
                    onChanged?.Invoke();
                    SavePrefs();
                }
            }
        }
        EditorGUILayout.EndHorizontal();
    }

    /// <summary>Verify button + inline OK/Fail label.</summary>
    private void DrawVerifyRow(string label, System.Action verifyAction,
                               VerifyState state, string okText)
    {
        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button(label, GUILayout.Height(22)))
            verifyAction?.Invoke();

        switch (state)
        {
            case VerifyState.OK:
                EditorGUILayout.LabelField($"✅ {okText ?? "Found!"}", okStyle);
                break;
            case VerifyState.Fail:
                EditorGUILayout.LabelField("❌ Not found", failStyle);
                break;
        }
        EditorGUILayout.EndHorizontal();
    }

    // ══════════════════════════════════════════════════════════════════
    // VERIFY METHODS
    // ══════════════════════════════════════════════════════════════════

    private void VerifySRDebugger()
    {
        var asset = AssetDatabase.LoadAssetAtPath<ScriptableObject>(srDebuggerPath);
        if (asset != null) { srVerifyState = VerifyState.OK; return; }

        // Auto-search fallback
        string[] guids = AssetDatabase.FindAssets("t:SRDebuggerSettings");
        if (guids.Length == 0) guids = AssetDatabase.FindAssets("SRDebuggerSettings");
        if (guids.Length > 0)
        {
            srDebuggerPath = AssetDatabase.GUIDToAssetPath(guids[0]);
            SavePrefs();
            srVerifyState = VerifyState.OK;
            return;
        }
        srVerifyState = VerifyState.Fail;
    }

    private void VerifyManagerAds()
    {
        if (isVerifying) return;
        isVerifying = true;
        try
        {
            managerAdsSceneDirty = false;

            if (!File.Exists(Path.Combine(Directory.GetCurrentDirectory(),
                             managerAdsScenePath.Replace('/', Path.DirectorySeparatorChar))))
            {
                managerAdsVerifyState = VerifyState.Fail;
                return;
            }

            // Check if already open to avoid closing a scene the user has open
            bool wasAlreadyOpen = false;
            UnityEngine.SceneManagement.Scene scene = default;
            for (int i = 0; i < UnityEngine.SceneManagement.SceneManager.sceneCount; i++)
            {
                var s = UnityEngine.SceneManagement.SceneManager.GetSceneAt(i);
                if (s.path == managerAdsScenePath) { scene = s; wasAlreadyOpen = true; break; }
            }
            if (!wasAlreadyOpen)
                scene = UnityEditor.SceneManagement.EditorSceneManager.OpenScene(
                    managerAdsScenePath, UnityEditor.SceneManagement.OpenSceneMode.Additive);

            ManagerAds found = null;
            foreach (var go in scene.GetRootGameObjects())
            {
                found = go.GetComponentInChildren<ManagerAds>(true);
                if (found != null) break;
            }

            bool isFound = (found != null);
            managerAdsSceneDirty = wasAlreadyOpen && scene.isDirty;
            if (!wasAlreadyOpen) UnityEditor.SceneManagement.EditorSceneManager.CloseScene(scene, true);
            managerAdsVerifyState = isFound ? VerifyState.OK : VerifyState.Fail;
        }
        finally { isVerifying = false; }
    }

    private void VerifyGameManager()
    {
        if (isVerifying) return;
        isVerifying = true;
        try
        {
            gameManagerSceneDirty = false;

            if (!File.Exists(Path.Combine(Directory.GetCurrentDirectory(),
                             gameManagerScenePath.Replace('/', Path.DirectorySeparatorChar))))
            {
                gameManagerVerifyState = VerifyState.Fail;
                return;
            }

            bool wasAlreadyOpen = false;
            UnityEngine.SceneManagement.Scene scene = default;
            
            for (int i = 0; i < UnityEngine.SceneManagement.SceneManager.sceneCount; i++)
            {
                var s = UnityEngine.SceneManagement.SceneManager.GetSceneAt(i);
                if (s.path == gameManagerScenePath) { scene = s; wasAlreadyOpen = true; break; }
            }
            
            if (!wasAlreadyOpen)
                scene = UnityEditor.SceneManagement.EditorSceneManager.OpenScene(
                    gameManagerScenePath, UnityEditor.SceneManagement.OpenSceneMode.Additive);

            GameManager found = null;
            foreach (var go in scene.GetRootGameObjects())
            {
                found = go.GetComponentInChildren<GameManager>(true);
                if (found != null) break;
            }
            
            bool isFound = (found != null);
            gameManagerSceneDirty = wasAlreadyOpen && scene.isDirty;
            if (!wasAlreadyOpen) UnityEditor.SceneManagement.EditorSceneManager.CloseScene(scene, true);
            gameManagerVerifyState = isFound ? VerifyState.OK : VerifyState.Fail;
        }
        finally { isVerifying = false; }
    }

    // ══════════════════════════════════════════════════════════════════
    // FILENAME HELPERS
    // ══════════════════════════════════════════════════════════════════

    private void DrawFilenamePreviewInline(bool isDev, string ext)
    {
        EditorGUILayout.LabelField(
            $"📄 Output: {BuildFileName(isDev)}.{ext}", EditorStyles.miniLabel);
    }

    /// <summary>GameName_Version_DDMM  or  GameName_Version_DDMM_Developer</summary>
    private string BuildFileName(bool isDev, string version = null)
    {
        string gameName = string.Concat(
            Application.productName.Split(Path.GetInvalidFileNameChars()));
        string ver  = version ?? PlayerSettings.bundleVersion;  
        string name = $"{gameName}_{ver}_{System.DateTime.Now:ddMM}";
        if (isDev) name += "_Developer";
        return name;
    }

    // ══════════════════════════════════════════════════════════════════
    // TAB 0 – APK Release
    // ══════════════════════════════════════════════════════════════════

    private void DrawAPKReleaseTab()
    {
        EditorGUILayout.BeginVertical(sectionStyle);
        EditorGUILayout.LabelField("📦 APK Release Build", EditorStyles.boldLabel);
        EditorGUILayout.Space(4);

        apk_debugEnabled = EditorGUILayout.Toggle(
            new GUIContent("Enable SRDebugger + enableLog",
                "ON  → SRDebugger: Automatic/Enabled, GameManager.enableLog = true\n" +
                "OFF → SRDebugger: Disabled/Off,      GameManager.enableLog = false"),
            apk_debugEnabled);
        EditorGUILayout.LabelField(
            apk_debugEnabled ? "  SRDebugger: Automatic / Enabled" : "  SRDebugger: Disabled / Off",
            warningStyle);

        EditorGUILayout.Space(6);

        apk_isMarketing = EditorGUILayout.Toggle(
            new GUIContent("isMarketing (ManagerAds)"), apk_isMarketing);

        EditorGUILayout.Space(8);
        DrawHorizontalLine();
        EditorGUILayout.Space(4);
        DrawFilenamePreviewInline(false, "apk");
        EditorGUILayout.Space(6);

        GUI.backgroundColor = new Color(0.3f, 0.8f, 0.3f);
        if (GUILayout.Button("▶  Build APK Release", GUILayout.Height(36)))
            BuildAPKRelease();
        GUI.backgroundColor = Color.white;

        EditorGUILayout.EndVertical();
    }

    // ══════════════════════════════════════════════════════════════════
    // TAB 1 – AAB Release
    // ══════════════════════════════════════════════════════════════════

    private void DrawAABReleaseTab()
    {
        EditorGUILayout.BeginVertical(sectionStyle);
        EditorGUILayout.LabelField("🏪 AAB Release Build (Google Play)", EditorStyles.boldLabel);
        EditorGUILayout.Space(4);

        EditorGUILayout.HelpBox(
            "SRDebugger: OFF (always)\nisMaketing: false (always)\nenableLog: false (always)",
            MessageType.Info);
        EditorGUILayout.Space(6);

        EditorGUILayout.LabelField("Current Version Info", EditorStyles.boldLabel);
        EditorGUILayout.BeginHorizontal();
        EditorGUILayout.LabelField($"Version:       {currentVersion}");
        EditorGUILayout.LabelField($"Version Code:  {currentVersionCode}");
        EditorGUILayout.EndHorizontal();

        EditorGUILayout.Space(4);
        abb_bumpVersion = EditorGUILayout.Toggle("Bump Version Before Build?", abb_bumpVersion);
        if (abb_bumpVersion)
            EditorGUILayout.LabelField(
                $"  → New Version: {BumpPatchVersion(currentVersion)}   New Code: {currentVersionCode + 1}",
                warningStyle);

        EditorGUILayout.Space(4);
        if (GUILayout.Button("↻ Refresh Version Info", GUILayout.Height(24)))
            LoadCurrentPlayerSettings();

        DrawHorizontalLine();
        EditorGUILayout.Space(4);

        // FIX 2: Use PlayerSettings.bundleVersion directly so preview always reflects
        // the actual current value, including after a bump in the same session.
        string previewVer  = abb_bumpVersion ? BumpPatchVersion(PlayerSettings.bundleVersion) : PlayerSettings.bundleVersion;
        string previewName = $"{string.Concat(Application.productName.Split(Path.GetInvalidFileNameChars()))}_{previewVer}_{System.DateTime.Now:ddMM}";
        EditorGUILayout.LabelField($"📄 Output: {previewName}.aab", EditorStyles.miniLabel);
        EditorGUILayout.Space(6);

        GUI.backgroundColor = new Color(0.2f, 0.6f, 1f);
        if (GUILayout.Button("▶  Build AAB Release", GUILayout.Height(36)))
            BuildAABRelease();
        GUI.backgroundColor = Color.white;

        EditorGUILayout.EndVertical();
    }

    // ══════════════════════════════════════════════════════════════════
    // TAB 2 – APK Development / Profile
    // ══════════════════════════════════════════════════════════════════

    private void DrawAPKDevTab()
    {
        EditorGUILayout.BeginVertical(sectionStyle);
        EditorGUILayout.LabelField("🔬 APK Development Build (Profile)", EditorStyles.boldLabel);
        EditorGUILayout.Space(4);

        EditorGUILayout.HelpBox(
            "Development Build: ON\nAutoconnect Profiler: ON\nScript Debugging: ON\nSRDebugger: OFF",
            MessageType.Info);
        EditorGUILayout.Space(6);

        dev_isMarketing = EditorGUILayout.Toggle(
            new GUIContent("isMarketing (ManagerAds)"), dev_isMarketing);

        EditorGUILayout.Space(4);

        dev_enableLog = EditorGUILayout.Toggle(
            new GUIContent("enableLog (GameManager)",
                "GameManager.enableLog – logging middleware.\n" +
                "OFF = no Debug.Log output anywhere, including the Editor.\n" +
                "Default: ON so logs are visible while profiling."),
            dev_enableLog);

        EditorGUILayout.Space(10);
        DrawHorizontalLine();
        EditorGUILayout.Space(4);
        DrawFilenamePreviewInline(true, "apk");
        EditorGUILayout.Space(6);

        GUI.backgroundColor = new Color(1f, 0.75f, 0.2f);
        if (GUILayout.Button("▶  Build APK Dev (Profile)", GUILayout.Height(36)))
            BuildAPKDev();
        GUI.backgroundColor = Color.white;

        EditorGUILayout.EndVertical();
    }

    // ══════════════════════════════════════════════════════════════════
    // BUILD IMPLEMENTATIONS
    // ══════════════════════════════════════════════════════════════════

    private void BuildAPKRelease()
    {
        var scenes = GetEnabledScenes();
        if (scenes.Length == 0) { ShowError("No enabled scenes found in Build Settings.\nBuild cancelled."); return; }

        if (!CheckPathsBeforeBuild(srNeeded: apk_debugEnabled)) return;
        if (!ValidateKeystoreConfig()) return;

        string path = PickSavePath(BuildFileName(false), "apk");
        if (string.IsNullOrEmpty(path)) { ShowInfo("Build cancelled."); return; }

        try
        {
            ApplyKeystoreConfig();
            ConfigureSRDebugger(apk_debugEnabled);
            SetManagerAdsIsMarketing(apk_isMarketing);
            SetGameManagerEnableLog(apk_debugEnabled);

            var options = new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = path,
                target = BuildTarget.Android,
                options = BuildOptions.None
            };

            EditorUserBuildSettings.development = false;
            EditorUserBuildSettings.connectProfiler = false;
            EditorUserBuildSettings.allowDebugging = false;
            EditorUserBuildSettings.buildAppBundle = false;

            var report = BuildPipeline.BuildPlayer(options);
            HandleBuildReport(report, path);
        }
        catch (System.Exception ex) { ShowError($"APK Release build failed:\n{ex.Message}"); }
        finally
        {
            EditorUserBuildSettings.development = false;
            EditorUserBuildSettings.connectProfiler = false;
            EditorUserBuildSettings.allowDebugging = false;
            EditorUserBuildSettings.buildAppBundle = false;
        }
    }

    private void BuildAABRelease()
    {
        var scenes = GetEnabledScenes();
        if (scenes.Length == 0) { ShowError("No enabled scenes found in Build Settings.\nBuild cancelled."); return; }

        if (!CheckPathsBeforeBuild(srNeeded: false)) return;
        if (!ValidateKeystoreConfig()) return;

        string previewVersion = abb_bumpVersion
            ? BumpPatchVersion(PlayerSettings.bundleVersion)
            : PlayerSettings.bundleVersion;

        string path = PickSavePath(BuildFileName(false, previewVersion), "aab");
        if (string.IsNullOrEmpty(path)) { ShowInfo("Build cancelled."); return; }

        string oldVersion = PlayerSettings.bundleVersion;
        int oldCode = PlayerSettings.Android.bundleVersionCode;
        bool versionBumped = false;

        try
        {
            ApplyKeystoreConfig();

            if (abb_bumpVersion)
            {
                string next = BumpPatchVersion(oldVersion);
                PlayerSettings.bundleVersion = next;
                PlayerSettings.Android.bundleVersionCode = oldCode + 1;
                versionBumped = true;
                LoadCurrentPlayerSettings();
                Debug.Log($"[BuildTool] Version bumped → {next} / code {currentVersionCode}");
            }

            ConfigureSRDebugger(false);
            SetManagerAdsIsMarketing(false);
            SetGameManagerEnableLog(false);

            var options = new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = path,
                target = BuildTarget.Android,
                options = BuildOptions.None
            };

            EditorUserBuildSettings.development = false;
            EditorUserBuildSettings.connectProfiler = false;
            EditorUserBuildSettings.allowDebugging = false;
            EditorUserBuildSettings.buildAppBundle = true;

            var report = BuildPipeline.BuildPlayer(options);

            if (report.summary.result != BuildResult.Succeeded && versionBumped)
                RollbackVersion(oldVersion, oldCode);

            HandleBuildReport(report, path);
        }
        catch (System.Exception ex)
        {
            if (versionBumped) RollbackVersion(oldVersion, oldCode);
            ShowError($"AAB Release build failed:\n{ex.Message}");
        }
        finally
        {
            EditorUserBuildSettings.development = false;
            EditorUserBuildSettings.connectProfiler = false;
            EditorUserBuildSettings.allowDebugging = false;
            EditorUserBuildSettings.buildAppBundle = false;
        }
    }

    private void BuildAPKDev()
    {
        var scenes = GetEnabledScenes();
        if (scenes.Length == 0) { ShowError("No enabled scenes found in Build Settings.\nBuild cancelled."); return; }

        if (!CheckPathsBeforeBuild(srNeeded: false)) return;

        string path = PickSavePath(BuildFileName(true), "apk");
        if (string.IsNullOrEmpty(path)) { ShowInfo("Build cancelled."); return; }

        try
        {
            ApplyKeystorePasswords(); 
            ConfigureSRDebugger(false);
            SetManagerAdsIsMarketing(dev_isMarketing);
            SetGameManagerEnableLog(dev_enableLog);

            var options = new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = path,
                target = BuildTarget.Android,
                options = BuildOptions.Development | BuildOptions.ConnectWithProfiler | BuildOptions.AllowDebugging
            };

            EditorUserBuildSettings.development = true;
            EditorUserBuildSettings.connectProfiler = true;
            EditorUserBuildSettings.allowDebugging = true;
            EditorUserBuildSettings.buildAppBundle = false;

            var report = BuildPipeline.BuildPlayer(options);
            HandleBuildReport(report, path);
        }
        catch (System.Exception ex) { ShowError($"APK Dev build failed:\n{ex.Message}"); }
        finally
        {
            EditorUserBuildSettings.development = false;
            EditorUserBuildSettings.connectProfiler = false;
            EditorUserBuildSettings.allowDebugging = false;
            EditorUserBuildSettings.buildAppBundle = false;
        }
    }

    // ══════════════════════════════════════════════════════════════════
    // PATH VALIDATION BEFORE BUILD
    // ══════════════════════════════════════════════════════════════════

    private bool CheckPathsBeforeBuild(bool srNeeded)
    {
        VerifySRDebugger();
        VerifyManagerAds();
        VerifyGameManager();

        if (managerAdsSceneDirty || gameManagerSceneDirty)
        {
            string dirtyMsg = "The following scene(s) have UNSAVED CHANGES:\n" +
                (managerAdsSceneDirty ? $"• {managerAdsScenePath}\n" : "") +
                (gameManagerSceneDirty ? $"• {gameManagerScenePath}\n" : "") +
                "\nPlease save the scene(s) and try building again.";

            EditorUtility.DisplayDialog("Build Tool – Unsaved Changes", dirtyMsg, "OK");
            return false;
        }

        var problems = new System.Text.StringBuilder();

        if (srNeeded && srVerifyState == VerifyState.Fail)
            problems.AppendLine("• SRDebugger Settings asset not found at:\n  " + srDebuggerPath);

        if (managerAdsVerifyState == VerifyState.Fail)
            problems.AppendLine("• ManagerAds not found in scene:\n  " + managerAdsScenePath +
                                "\n  (isMaketing will NOT be set)");

        if (gameManagerVerifyState == VerifyState.Fail)
            problems.AppendLine("• GameManager not found in scene:\n  " + gameManagerScenePath +
                                "\n  (enableLog will NOT be set)");

        if (problems.Length == 0) return true;

        string msg = "⚠️  Some paths are invalid:\n\n"
                   + problems
                   + "\nDo you want to continue building anyway?\n"
                   + "(Invalid sections will be skipped, the rest will build normally)";

        return EditorUtility.DisplayDialog("Build Tool – Path Warning", msg, "Continue Build", "Cancel");
    }

    // ══════════════════════════════════════════════════════════════════
    // HELPERS
    // ══════════════════════════════════════════════════════════════════

    private void ApplyKeystorePasswords()
    {
        if (!string.IsNullOrEmpty(PlayerSettings.Android.keystoreName))
        {
            PlayerSettings.Android.keystorePass = keystorePass;
            PlayerSettings.Android.keyaliasPass = keyaliasPass;
            Debug.Log("[BuildTool] Keystore passwords applied.");
        }
        else
        {
            Debug.LogWarning("[BuildTool] No keystore configured – skipping password.");
        }
    }

    /// <summary>
    /// Strict validation for Release/AAB builds. Automatically enables
    /// useCustomKeystore if keystoreName/keyaliasName are valid.
    /// Returns false and aborts the build with a dialog if any required value is missing.
    /// </summary>
    private bool ValidateKeystoreConfig()
    {
        if (string.IsNullOrEmpty(PlayerSettings.Android.keystoreName) ||
            string.IsNullOrEmpty(PlayerSettings.Android.keyaliasName))
        {
            ShowError("Keystore is not fully configured (keystoreName/keystoreAliasName is empty).\n" +
                      "Go to Player Settings > Android > Publishing Settings to configure it.");
            return false;
        }
        if (string.IsNullOrEmpty(keystorePass) || string.IsNullOrEmpty(keyaliasPass))
        {
            ShowError("Keystore Password hoặc Key Alias Password đang để trống.");
            return false;
        }
        return true;
    }

    private void ApplyKeystoreConfig()
    {
        PlayerSettings.Android.useCustomKeystore = true;
        PlayerSettings.Android.keystorePass = keystorePass;
        PlayerSettings.Android.keyaliasPass = keyaliasPass;
        Debug.Log("[BuildTool] Keystore applied (useCustomKeystore = true).");
    }

    /// <summary>
    /// Configure SRDebugger settings via SerializedObject.
    /// SRDebugger v2.x: LoadingMode (0=Disabled,1=Automatic), DefaultTriggerMode (0=Off,1=Standard)
    /// SRDebugger v1.x: TriggerMode (0=Standard,1=Off), EnableTrigger (bool)
    /// Open the .asset in Debug Inspector to verify exact field names for your version.
    /// </summary>
    private void ConfigureSRDebugger(bool enable)
    {
        var settings = AssetDatabase.LoadAssetAtPath<ScriptableObject>(srDebuggerPath);
        if (settings == null)
        {
            string[] guids = AssetDatabase.FindAssets("t:SRDebuggerSettings");
            if (guids.Length == 0) guids = AssetDatabase.FindAssets("SRDebuggerSettings");
            if (guids.Length > 0)
            {
                srDebuggerPath = AssetDatabase.GUIDToAssetPath(guids[0]);
                SavePrefs();
                settings = AssetDatabase.LoadAssetAtPath<ScriptableObject>(srDebuggerPath);
            }
        }
        if (settings == null)
        {
            Debug.LogWarning("[BuildTool] SRDebuggerSettings not found – skipping.");
            return;
        }

        var so = new SerializedObject(settings);

        // _isEnabled       → true  = Automatic (load on start)
        //                    false = Disabled
        // _triggerEnableMode (TriggerEnableModes enum):
        //   0 = Enabled  |  2 = Off
        bool okBool = TrySetBool(so, "_isEnabled", enable);
        bool okEnum = TrySetEnum(so, "_triggerEnableMode", enable ? 0 : 2);

        so.ApplyModifiedPropertiesWithoutUndo();
        AssetDatabase.SaveAssets();

        if (okBool || okEnum)
            Debug.Log($"[BuildTool] SRDebugger → {(enable ? "Automatic / Enabled" : "Disabled / Off")}");
        else
            Debug.LogWarning("[BuildTool] SRDebugger: no known property found — nothing was applied.");
    }

    private bool TrySetEnum(SerializedObject so, string propName, int value)
    {
        var prop = so.FindProperty(propName);
        if (prop == null)
        {
            Debug.LogWarning($"[BuildTool] SRDebugger property '{propName}' not found – skipping.");
            return false;
        }
        prop.enumValueIndex = value;
        return true;
    }                                                       

    private bool TrySetBool(SerializedObject so, string propName, bool value)
    {
        var prop = so.FindProperty(propName);
        if (prop == null)
        {
            Debug.LogWarning($"[BuildTool] SRDebugger property '{propName}' not found – skipping.");
            return false;
        }
        prop.boolValue = value;
        return true;
    }

    /// <summary>Open managerAdsScenePath additively, set isMarketing, save and close.</summary>
    private void SetManagerAdsIsMarketing(bool value)
    {
        if (!TryOpenScene(managerAdsScenePath, out var scene, out bool wasAlreadyOpen)) return;

        ManagerAds comp = null;
        foreach (var go in scene.GetRootGameObjects())
        {
            comp = go.GetComponentInChildren<ManagerAds>(true);
            if (comp != null) break;
        }

        if (comp != null)
            SetFieldOnComponent(comp, "isMarketing", value, "ManagerAds");
        else
            Debug.LogWarning($"[BuildTool] ManagerAds not found in '{managerAdsScenePath}'.");

        UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene);
        if (!wasAlreadyOpen)
            UnityEditor.SceneManagement.EditorSceneManager.CloseScene(scene, true);
    }

    /// <summary>Open gameManagerScenePath additively, set enableLog, save and close.</summary>
    private void SetGameManagerEnableLog(bool value)
    {
        if (!TryOpenScene(gameManagerScenePath, out var scene, out bool wasAlreadyOpen)) return;

        GameManager comp = null;
        foreach (var go in scene.GetRootGameObjects())
        {
            comp = go.GetComponentInChildren<GameManager>(true);
            if (comp != null) break;
        }

        if (comp != null)
            SetFieldOnComponent(comp, "enableLog", value, "GameManager");
        else
            Debug.LogWarning($"[BuildTool] GameManager not found in '{gameManagerScenePath}'.");

        UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene);
        if (!wasAlreadyOpen)
            UnityEditor.SceneManagement.EditorSceneManager.CloseScene(scene, true);
    }

    /// <summary>
    /// Open a scene additively if not already open.
    /// Returns false if the file doesn't exist.
    /// wasAlreadyOpen = true means caller must NOT close the scene afterward.
    /// </summary>
    private static bool TryOpenScene(string scenePath,
        out UnityEngine.SceneManagement.Scene scene,
        out bool wasAlreadyOpen)
    {
        // Check if scene is already open in the Editor
        for (int i = 0; i < UnityEngine.SceneManagement.SceneManager.sceneCount; i++)
        {
            var s = UnityEngine.SceneManagement.SceneManager.GetSceneAt(i);
            if (s.path == scenePath)
            {
                scene          = s;
                wasAlreadyOpen = true;
                return true;
            }
        }

        wasAlreadyOpen = false;

        string fullPath = Path.Combine(
            Directory.GetCurrentDirectory(),
            scenePath.Replace('/', Path.DirectorySeparatorChar));

        if (!File.Exists(fullPath))
        {
            Debug.LogWarning($"[BuildTool] Scene file not found: {scenePath}");
            scene = default;
            return false;
        }

        scene = UnityEditor.SceneManagement.EditorSceneManager.OpenScene(
            scenePath, UnityEditor.SceneManagement.OpenSceneMode.Additive);
        return true;
    }

    /// <summary>
    /// Set a bool field on a Component via SerializedObject,
    /// falling back to Reflection if the property name isn't found.
    /// </summary>
    private static void SetFieldOnComponent(Component comp, string fieldName,
                                            bool value, string compLabel)
    {
        var so   = new SerializedObject(comp);
        var prop = so.FindProperty(fieldName);
        if (prop != null)
        {
            prop.boolValue = value;
            so.ApplyModifiedProperties();
            Debug.Log($"[BuildTool] {compLabel}.{fieldName} = {value}");
            return;
        }

        // Reflection fallback
        var field = comp.GetType().GetField(fieldName,
            System.Reflection.BindingFlags.Public   |
            System.Reflection.BindingFlags.NonPublic |
            System.Reflection.BindingFlags.Instance);
        if (field != null)
        {
            field.SetValue(comp, value);
            EditorUtility.SetDirty(comp);
            Debug.Log($"[BuildTool] {compLabel}.{fieldName} (reflection) = {value}");
        }
        else
        {
            Debug.LogWarning($"[BuildTool] Field '{fieldName}' not found on {compLabel}.");
        }
    }

    private string[] GetEnabledScenes()
    {
        return EditorBuildSettings.scenes
            .Where(s => s.enabled)
            .Select(s => s.path)
            .ToArray();
    }

    /// <summary>
    /// Open Save File Dialog defaulting to buildOutputDir with auto-generated filename.
    /// buildOutputDir is just the default starting folder — user can still navigate elsewhere.
    /// </summary>
    private string PickSavePath(string defaultName, string extension)
    {
        string dir = buildOutputDir;

        // Fallback if empty or doesn't exist
        if (string.IsNullOrWhiteSpace(dir) || !Directory.Exists(dir))
        {
            dir = Path.GetFullPath(Path.Combine(
                Application.dataPath, "../",
                string.Concat(Application.productName.Split(Path.GetInvalidFileNameChars()))));
            Directory.CreateDirectory(dir);
        }

        string path = EditorUtility.SaveFilePanel(
            $"Save {extension.ToUpper()} as", dir, defaultName, extension);

        // If user picked a different folder, update buildOutputDir to remember it
        if (!string.IsNullOrEmpty(path))
        {
            string pickedDir = Path.GetDirectoryName(path);
            if (pickedDir != buildOutputDir)
            {
                buildOutputDir = pickedDir;
                SavePrefs();
            }
        }

        return path;
    }

    private void HandleBuildReport(BuildReport report, string path)
    {
        if (report.summary.result == BuildResult.Succeeded)
        {
            // FIX 5: Open Explorer/Finder at the output file so user can find it immediately.
            EditorUtility.RevealInFinder(path);
            ShowInfo($"✅ Build Succeeded!\n\nOutput:\n{path}");
            Debug.Log($"[BuildTool] Build succeeded → {path}");
        }
        else
        {
            string errors = string.Join("\n",
                report.steps
                    .SelectMany(s => s.messages)
                    .Where(m => m.type == LogType.Error || m.type == LogType.Exception)
                    .Select(m => m.content)
                    .Take(10));
            ShowError($"❌ Build Failed!\n\nErrors:\n{errors}");
            Debug.LogError($"[BuildTool] Build failed. Result: {report.summary.result}");
        }
    }

    private static string BumpPatchVersion(string version)
    {
        if (string.IsNullOrEmpty(version)) return "1.0.1";
        var parts = version.Split('.');
        if (int.TryParse(parts[parts.Length - 1], out int patch))
            parts[parts.Length - 1] = (patch + 1).ToString();
        return string.Join(".", parts);
    }

    private void RollbackVersion(string oldVersion, int oldCode)
    {
        PlayerSettings.bundleVersion = oldVersion;
        PlayerSettings.Android.bundleVersionCode = oldCode;
        LoadCurrentPlayerSettings();
        Debug.LogWarning($"[BuildTool] Version rolled back to {oldVersion} / code {oldCode}");
    }

    private static void ShowError(string message)
    {
        Debug.LogError("[BuildTool] " + message);
        EditorUtility.DisplayDialog("Build Tool – Error", message, "OK");
    }

    private static void ShowInfo(string message)
    {
        EditorUtility.DisplayDialog("Build Tool", message, "OK");
    }

    private static void DrawHorizontalLine()
    {
        var rect = EditorGUILayout.GetControlRect(false, 1);
        EditorGUI.DrawRect(rect, new Color(0.5f, 0.5f, 0.5f, 0.4f));
    }
}
#endif