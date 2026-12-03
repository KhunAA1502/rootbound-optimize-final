using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using UnityEngine.EventSystems;
using TMPro;

/// <summary>
/// Controller for the Start Game UI matching the PDF design & Video reference:
/// 1. Press Any Key to Start (Page 1)
/// 2. Main Menu: Start / Settings / Exit with Living Paw Print indicators (Page 2)
/// 3. Settings: Audio Sliders with dynamic ◀ ▶ row arrows, Resolution, Display Mode, Back (Page 3)
/// 4. Exit Confirmation Modal: Exit the Game? Confirm / Cancel with elastic bounce (Page 4)
/// Features:
/// - Smooth spring scale & alpha transitions for all buttons and rows
/// - Living paws with playful idle floating and tilting
/// - Dynamic ◀ ▶ arrows following the active settings row with tactile punch feedback
/// - Smooth CanvasGroup crossfades and subtle vertical settle on screen transitions
/// - Top-right key hint badges ([ENTER ↵] / [ESC]) with click/press feedback
/// - Procedural audio synthesis for navigation, click, and back actions
/// </summary>
public class MainMenuUIController : MonoBehaviour
{
    public enum MenuState
    {
        PressAnyKey,
        MainMenu,
        Settings,
        ExitConfirm
    }

    [Header("Current State")]
    [SerializeField] private MenuState currentState = MenuState.PressAnyKey;

    [Header("Panels")]
    public GameObject pressAnyKeyPanel;
    public GameObject mainMenuPanel;
    public GameObject settingsPanel;
    public GameObject exitConfirmModal;
    public GameObject keyHintsPanel;

    [Header("Press Any Key Elements")]
    public TextMeshProUGUI pressAnyKeyText;
    public float pulseSpeed = 2.5f;
    public float minAlpha = 0.25f;
    public float maxAlpha = 1.0f;

    [Header("Main Menu Buttons")]
    public Button startButton;
    public Button settingsButton;
    public Button exitButton;
    public TextMeshProUGUI startText;
    public TextMeshProUGUI settingsText;
    public TextMeshProUGUI exitText;
    public GameObject startPaws;
    public GameObject settingsPaws;
    public GameObject exitPaws;

    [Header("Settings Elements")]
    public Slider masterVolumeSlider;
    public Slider bgmVolumeSlider;
    public Slider sfxVolumeSlider;
    public TextMeshProUGUI masterLabel;
    public TextMeshProUGUI bgmLabel;
    public TextMeshProUGUI sfxLabel;
    [Header("Settings Volume % Texts")]
    public TextMeshProUGUI masterVolumeText;
    public TextMeshProUGUI bgmVolumeText;
    public TextMeshProUGUI sfxVolumeText;
    public TextMeshProUGUI resolutionValueText;
    public TextMeshProUGUI displayModeValueText;
    public Button settingsBackButton;
    public TextMeshProUGUI settingsBackText;
    public GameObject settingsBackPaws;

    [Header("Settings Dynamic Arrows (◀ and ▶)")]
    public GameObject masterArrowLeft;
    public GameObject masterArrowRight;
    public GameObject bgmArrowLeft;
    public GameObject bgmArrowRight;
    public GameObject sfxArrowLeft;
    public GameObject sfxArrowRight;
    public GameObject resolutionArrowLeft;
    public GameObject resolutionArrowRight;
    public GameObject displayModeArrowLeft;
    public GameObject displayModeArrowRight;

    [Header("Settings Category Tabs")]
    public GameObject categoryTabsRow;
    public Button audioVideoTabButton;
    public Button controllerTabButton;
    public TextMeshProUGUI audioVideoTabText;
    public TextMeshProUGUI controllerTabText;
    public UnityEngine.UI.Image audioVideoTabHighlight;
    public UnityEngine.UI.Image controllerTabHighlight;
    public GameObject audioVideoContent;
    public GameObject controllerContent;
    public Button languageTabButton;
    public TextMeshProUGUI languageTabText;
    public UnityEngine.UI.Image languageTabHighlight;
    public GameObject languageContent;

    [Header("Language Selection UI")]
    public Button thLanguageButton;
    public Button enLanguageButton;
    public Button zhLanguageButton;
    public TextMeshProUGUI thLanguageStatusText;
    public TextMeshProUGUI enLanguageStatusText;
    public TextMeshProUGUI zhLanguageStatusText;
    public UnityEngine.UI.Image thCardBorder;
    public UnityEngine.UI.Image enCardBorder;
    public UnityEngine.UI.Image zhCardBorder;
    public Button languageBackButton;
    public TextMeshProUGUI languageBackText;
    public TextMeshProUGUI languageTitleText;
    public TextMeshProUGUI languageSubtitleText;
    public TextMeshProUGUI languageTipText;
    private int languageNavIndex = 0; // 0=TH, 1=EN, 2=ZH, 3=Back
    private Vector3 thCardBaseScale = new Vector3(1.36f, 1.36f, 1.36f);
    private Vector3 enCardBaseScale = new Vector3(1.36f, 1.36f, 1.36f);
    private Vector3 zhCardBaseScale = new Vector3(1.36f, 1.36f, 1.36f);
    private bool languageCardScalesCached = false;

    [Header("Controller Configuration UI")]
    public Button gameplayModeButton;
    public Button menuModeButton;
    public UnityEngine.UI.Image gameplayModeHighlight;
    public UnityEngine.UI.Image menuModeHighlight;
    public TextMeshProUGUI gameplayModeText;
    public TextMeshProUGUI menuModeText;

    // Callout labels
    public TextMeshProUGUI lbCalloutText;
    public TextMeshProUGUI analogCalloutText;
    public TextMeshProUGUI ltCalloutText;
    public TextMeshProUGUI rbCalloutText;
    public TextMeshProUGUI rtCalloutText;
    public TextMeshProUGUI viewCalloutText;
    public TextMeshProUGUI menuCalloutText;
    public TextMeshProUGUI leftStickCalloutText;
    public TextMeshProUGUI rightStickCalloutText;
    public TextMeshProUGUI dpadCalloutText;
    public TextMeshProUGUI abxyCalloutText;

    // Controller Settings Controls
    public Button vibrationButton;
    public TextMeshProUGUI vibrationLabelText;
    public TextMeshProUGUI vibrationValueText;
    public Button sensitivityMinusButton;
    public Button sensitivityPlusButton;
    public TextMeshProUGUI sensitivityLabelText;
    public TextMeshProUGUI sensitivityValueText;
    public Button buttonSwapButton;
    public TextMeshProUGUI buttonSwapLabelText;
    public TextMeshProUGUI buttonSwapValueText;
    public Button resetControllerDefaultsButton;
    public TextMeshProUGUI resetControllerDefaultsText;
    public Button controllerBackButton;
    public TextMeshProUGUI controllerConnectedStatusText;

    // Controller Settings Internal State
    [HideInInspector] public int currentSettingsCategory = 0; // 0 = Audio & Display, 1 = Controller
    [HideInInspector] public int controllerModeIndex = 0; // 0 = Game, 1 = Menu
    private bool controllerVibration = true;
    private float controllerSensitivity = 1.0f;
    private bool controllerSwapAB = false;
    private int controllerNavRowIndex = 0; // 0: SubTabs, 1: Vibration, 2: Sensitivity, 3: Swap, 4: Reset, 5: Back

    [Header("Exit Modal Elements")]
    public RectTransform exitModalCardRect;
    public Image exitModalDimImage;
    public Button confirmExitButton;
    public Button cancelExitButton;
    public TextMeshProUGUI confirmExitText;
    public TextMeshProUGUI cancelExitText;
    public GameObject confirmExitPaws;
    public GameObject cancelExitPaws;

    [Header("Key Hint Badges (Press Feedback)")]
    public RectTransform confirmBadgeRect;
    public RectTransform backBadgeRect;

    [Header("Scene Transition")]
    public string targetSceneName = "Loading Screen";

    [Header("Language Switcher")]
    [Tooltip("Assign LanguageSwitcherUI component ที่อยู่ใน Canvas")]
    public LanguageSwitcherUI languageSwitcher;

    [Header("Door & Camera Interaction")]
    public Transform doorLeafRight;
    public Transform doorLeafLeft;
    public Camera mainCamera;
    public Vector3 defaultCameraPos = new Vector3(0f, 0.95f, -5.20f);
    public Vector3 exitCameraPos = new Vector3(0f, 1.15f, -6.60f);
    public Vector3 zoomCameraPos = new Vector3(-0.15f, 1.25f, 0.20f);
    public float doorOpenAngleY = 95f; // Opens right leaf inward matching Screenshot 2026-10-10 021652.png
    public float doorSmoothSpeed = 5.5f;
    public float cameraSmoothSpeed = 4.5f;
    public float startZoomDuration = 1.35f;
    public AudioClip startZoomSound;

    // Door & Camera internal animation state
    private float targetDoorAngleY = 0f;
    private float currentDoorAngleY = 0f;
    private Vector3 targetCameraPos = new Vector3(0f, 0.95f, -5.20f);
    private bool isZoomingToDoor = false;

    [Header("Audio Feedback")]
    public bool enableProceduralSfx = true;

    // Internal Navigation
    private int mainMenuIndex = 0; // 0: Start, 1: Settings, 2: Exit
    private int settingsIndex = 0; // 0: Master, 1: BGM, 2: SFX, 3: Resolution, 4: DisplayMode, 5: Back
    private int exitModalIndex = 0; // 0: Confirm, 1: Cancel
    private int audioHeldDir = 0;
    private float audioRepeatTimer = 0f;
    private const float AudioRepeatDelay = 0.32f;
    private const float AudioRepeatInterval = 0.06f;

    // Settings Data
    private List<Resolution> availableResolutions = new List<Resolution>();
    private int currentResolutionIndex = 0;
    private int currentDisplayModeIndex = 0; // 0: Borderless, 1: Fullscreen, 2: Windowed
    private readonly string[] displayModes = { "BORDERLESS", "FULLSCREEN", "WINDOWED" };

    // Procedural Audio
    private AudioSource audioSource;
    private AudioClip navSound;
    private AudioClip confirmSound;
    private AudioClip backSound;
    private AudioClip nudgeSound;

    private bool isTransitioning = false;
    private Coroutine activeTransitionRoutine;

    // CanvasGroups for smooth crossfade
    private CanvasGroup pressAnyKeyCG;
    private CanvasGroup mainMenuCG;
    private CanvasGroup settingsCG;
    private CanvasGroup exitModalCG;
    private CanvasGroup keyHintsCG;

    // Animated Element Wrappers
    private class AnimatedOption
    {
        public Transform rootTransform;
        public TextMeshProUGUI label;
        public GameObject pawsContainer;
        public RectTransform leftPaw;
        public RectTransform rightPaw;
        public Vector2 leftPawBasePos;
        public Vector2 rightPawBasePos;
        public Vector3 baseScale = Vector3.one;
        public float currentScale = 1.0f;
        public float targetScale = 1.0f;
        public float currentAlpha = 0.55f;
        public float targetAlpha = 0.55f;
        public float pawScale = 0f;
        public float targetPawScale = 0f;
    }

    private AnimatedOption startOption;
    private AnimatedOption settingsOption;
    private AnimatedOption exitOption;

    private AnimatedOption confirmExitOption;
    private AnimatedOption cancelExitOption;
    private AnimatedOption settingsBackOption;

    // Settings Rows Wrappers
    private class SettingsRowItem
    {
        public TextMeshProUGUI label;
        public GameObject arrowLeft;
        public GameObject arrowRight;
        public RectTransform arrowLeftRT;
        public RectTransform arrowRightRT;
        public Vector2 arrowLeftBasePos;
        public Vector2 arrowRightBasePos;
        public Slider slider;
        public RectTransform sliderHandleRT;
        public float currentScale = 1.0f;
        public float targetScale = 1.0f;
        public float currentAlpha = 0.55f;
        public float targetAlpha = 0.55f;
        public float arrowScale = 0f;
        public float targetArrowScale = 0f;
        public float punchOffsetLeft = 0f;
        public float punchOffsetRight = 0f;
    }

    private SettingsRowItem[] settingsRows;

    // Key badge punch animation
    private float confirmBadgeScale = 1.0f;
    private float backBadgeScale = 1.0f;

    private void Awake()
    {
        if (languageBackText == null && languageBackButton != null)
        {
            languageBackText = languageBackButton.GetComponentInChildren<TextMeshProUGUI>();
        }
        CacheLanguageCardScales();
        SetupAudio();
        InitResolutions();
        LoadPreferences();
        InitCanvasGroups();
        InitAnimatedOptions();
        InitSettingsRows();
        InitDoorAndCamera();
        DisableUnityNavOnControls();
    }

    private void DisableUnityNavOnControls()
    {
        Navigation noNav = new Navigation { mode = Navigation.Mode.None };
        Slider[] sliders = { masterVolumeSlider, bgmVolumeSlider, sfxVolumeSlider };
        foreach (var s in sliders) if (s != null) s.navigation = noNav;

        Button[] buttons =
        {
            startButton, settingsButton, exitButton, settingsBackButton,
            audioVideoTabButton, controllerTabButton, languageTabButton,
            thLanguageButton, enLanguageButton, zhLanguageButton, languageBackButton,
            gameplayModeButton, menuModeButton, vibrationButton,
            sensitivityMinusButton, sensitivityPlusButton, buttonSwapButton,
            resetControllerDefaultsButton, controllerBackButton,
            confirmExitButton, cancelExitButton
        };
        foreach (var b in buttons) if (b != null) b.navigation = noNav;
    }

    private void OnEnable()
    {
        LocalizationManager.OnLanguageChanged += OnLanguageChangedHandler;
        InputSystemInput.OnLastInputDeviceChanged += OnInputDeviceChanged;
    }

    private void OnDisable()
    {
        LocalizationManager.OnLanguageChanged -= OnLanguageChangedHandler;
        InputSystemInput.OnLastInputDeviceChanged -= OnInputDeviceChanged;
    }

    private void OnLanguageChangedHandler(LocalizationManager.Language lang)
    {
        RefreshLocalization();
    }

    private void OnInputDeviceChanged(bool isController)
    {
        RefreshLocalization();
    }

    /// <summary>อัปเดตข้อความ UI ทั้งหน้าตามภาษาปัจจุบัน</summary>
    public void RefreshLocalization()
    {
        if (LocalizationManager.Instance == null) return;
        var L = LocalizationManager.Instance;

        // Press Any Key
        if (pressAnyKeyText != null) pressAnyKeyText.text = L.Get("press_any_key");

        // Main Menu buttons
        if (startText    != null) startText.text    = L.Get("btn_start");
        if (settingsText != null) settingsText.text = L.Get("btn_settings");
        if (exitText     != null) exitText.text     = L.Get("btn_exit");

        // Settings labels
        if (masterLabel != null) masterLabel.text = L.Get("label_master");
        if (bgmLabel    != null) bgmLabel.text    = L.Get("label_bgm");
        if (sfxLabel    != null) sfxLabel.text    = L.Get("label_sfx");

        // Settings tabs
        if (audioVideoTabText  != null) audioVideoTabText.text  = L.Get("tab_audio_video");
        if (controllerTabText  != null) controllerTabText.text  = L.Get("tab_controller");

        // Controller sub-tabs
        if (gameplayModeText != null) gameplayModeText.text = L.Get("ctrl_tab_gameplay");
        if (menuModeText     != null) menuModeText.text     = L.Get("ctrl_tab_menu");

        // Settings back button
        if (settingsBackText != null) settingsBackText.text = L.Get("btn_back");

        // Exit modal
        if (confirmExitText != null) confirmExitText.text = L.Get("exit_confirm");
        if (cancelExitText  != null) cancelExitText.text  = L.Get("exit_cancel");

        // Language Category Tab & Content
        if (languageTabText != null) languageTabText.text = L.Get("tab_language");
        if (languageTitleText != null) languageTitleText.text = L.Get("lang_title_select");
        if (languageSubtitleText != null) languageSubtitleText.text = L.Get("lang_subtitle_select");
        if (languageTipText != null) languageTipText.text = L.Get("lang_tip");
        if (languageBackText != null) languageBackText.text = L.Get("lang_btn_back");
        else if (languageBackButton != null)
        {
            var tmp = languageBackButton.GetComponentInChildren<TextMeshProUGUI>();
            if (tmp != null) tmp.text = L.Get("lang_btn_back");
        }

        if (controllerBackButton != null)
        {
            var tmp = controllerBackButton.GetComponentInChildren<TextMeshProUGUI>();
            if (tmp != null) tmp.text = L.Get("ctrl_btn_back");
        }
        UpdateLanguageSettingsVisuals();
        // Controller callouts (rebuild from current mode)
        UpdateControllerSettingsVisuals();
        UpdateControllerCalloutsVisuals();

        // Refresh language switcher widget
        if (languageSwitcher != null) languageSwitcher.RefreshAll();
    }

    private void Start()
    {
        SetupButtonListeners();
        SetupSliderListeners();
        SetMenuState(MenuState.PressAnyKey, false, true);
        RefreshLocalization();
    }

    private void Update()
    {
        UpdateAnimations();

        if (isTransitioning) return;

        switch (currentState)
        {
            case MenuState.PressAnyKey:
                UpdatePressAnyKey();
                break;
            case MenuState.MainMenu:
                UpdateMainMenuInput();
                break;
            case MenuState.Settings:
                UpdateSettingsInput();
                break;
            case MenuState.ExitConfirm:
                UpdateExitConfirmInput();
                break;
        }
    }

    #region Initialization

    private void InitCanvasGroups()
    {
        pressAnyKeyCG = EnsureCanvasGroup(pressAnyKeyPanel);
        mainMenuCG = EnsureCanvasGroup(mainMenuPanel);
        settingsCG = EnsureCanvasGroup(settingsPanel);
        exitModalCG = EnsureCanvasGroup(exitConfirmModal);
        keyHintsCG = EnsureCanvasGroup(keyHintsPanel);
    }

    private CanvasGroup EnsureCanvasGroup(GameObject go)
    {
        if (go == null) return null;
        CanvasGroup cg = go.GetComponent<CanvasGroup>();
        if (cg == null) cg = go.AddComponent<CanvasGroup>();
        return cg;
    }

    private void InitAnimatedOptions()
    {
        startOption = CreateAnimatedOption(startButton != null ? startButton.transform : null, startText, startPaws);
        settingsOption = CreateAnimatedOption(settingsButton != null ? settingsButton.transform : null, settingsText, settingsPaws);
        exitOption = CreateAnimatedOption(exitButton != null ? exitButton.transform : null, exitText, exitPaws);

        confirmExitOption = CreateAnimatedOption(confirmExitButton != null ? confirmExitButton.transform : null, confirmExitText, confirmExitPaws);
        cancelExitOption = CreateAnimatedOption(cancelExitButton != null ? cancelExitButton.transform : null, cancelExitText, cancelExitPaws);
        settingsBackOption = CreateAnimatedOption(settingsBackButton != null ? settingsBackButton.transform : null, settingsBackText, settingsBackPaws);
    }

    private AnimatedOption CreateAnimatedOption(Transform root, TextMeshProUGUI text, GameObject paws)
    {
        AnimatedOption opt = new AnimatedOption();
        opt.rootTransform = root;
        if (root != null)
        {
            opt.baseScale = root.localScale;
        }
        opt.label = text;
        opt.pawsContainer = paws;

        if (paws != null)
        {
            // Find LeftPaw and RightPaw
            Transform lp = paws.transform.Find("LeftPaw");
            Transform rp = paws.transform.Find("RightPaw");

            // If paws container is tracker, search inside siblings or root
            if (lp == null && root != null) lp = root.Find("LeftPaw");
            if (rp == null && root != null) rp = root.Find("RightPaw");

            if (lp != null)
            {
                opt.leftPaw = lp as RectTransform;
                opt.leftPawBasePos = opt.leftPaw.anchoredPosition;
            }
            if (rp != null)
            {
                opt.rightPaw = rp as RectTransform;
                opt.rightPawBasePos = opt.rightPaw.anchoredPosition;
            }
        }

        return opt;
    }

    private void InitSettingsRows()
    {
        settingsRows = new SettingsRowItem[5];

        // 0: Master
        settingsRows[0] = CreateSettingsRowItem(masterLabel, masterArrowLeft, masterArrowRight, masterVolumeSlider);
        // 1: BGM
        settingsRows[1] = CreateSettingsRowItem(bgmLabel, bgmArrowLeft, bgmArrowRight, bgmVolumeSlider);
        // 2: SFX
        settingsRows[2] = CreateSettingsRowItem(sfxLabel, sfxArrowLeft, sfxArrowRight, sfxVolumeSlider);
        // 3: Resolution
        settingsRows[3] = CreateSettingsRowItem(resolutionValueText, resolutionArrowLeft, resolutionArrowRight, null);
        // 4: Display Mode
        settingsRows[4] = CreateSettingsRowItem(displayModeValueText, displayModeArrowLeft, displayModeArrowRight, null);

        // Auto-find arrows if not explicitly assigned in inspector
        AutoFindSettingsArrows();
    }

    private SettingsRowItem CreateSettingsRowItem(TextMeshProUGUI label, GameObject aL, GameObject aR, Slider slider)
    {
        SettingsRowItem item = new SettingsRowItem();
        item.label = label;
        item.arrowLeft = aL;
        item.arrowRight = aR;
        item.slider = slider;

        if (aL != null)
        {
            item.arrowLeftRT = aL.GetComponent<RectTransform>();
            if (item.arrowLeftRT != null) item.arrowLeftBasePos = item.arrowLeftRT.anchoredPosition;
        }
        if (aR != null)
        {
            item.arrowRightRT = aR.GetComponent<RectTransform>();
            if (item.arrowRightRT != null) item.arrowRightBasePos = item.arrowRightRT.anchoredPosition;
        }
        if (slider != null && slider.handleRect != null)
        {
            item.sliderHandleRT = slider.handleRect;
        }

        return item;
    }

    private void AutoFindSettingsArrows()
    {
        if (settingsPanel == null) return;

        // Search MasterRow
        WireRowArrows(0, "MasterRow");
        WireRowArrows(1, "BgmRow");
        WireRowArrows(2, "SfxRow");
        WireRowArrows(3, "ResolutionRow");
        WireRowArrows(4, "DisplayModeRow");
    }

    private void WireRowArrows(int rowIndex, string rowName)
    {
        if (settingsRows[rowIndex] == null) return;
        Transform rowT = settingsPanel.transform.Find("SettingsContent/" + rowName);
        if (rowT == null) rowT = settingsPanel.transform.Find(rowName);
        if (rowT == null) return;

        if (settingsRows[rowIndex].arrowLeft == null)
        {
            Transform al = rowT.Find("ArrowLeft");
            if (al != null)
            {
                settingsRows[rowIndex].arrowLeft = al.gameObject;
                settingsRows[rowIndex].arrowLeftRT = al as RectTransform;
                settingsRows[rowIndex].arrowLeftBasePos = settingsRows[rowIndex].arrowLeftRT.anchoredPosition;
            }
        }

        if (settingsRows[rowIndex].arrowRight == null)
        {
            Transform ar = rowT.Find("ArrowRight");
            if (ar != null)
            {
                settingsRows[rowIndex].arrowRight = ar.gameObject;
                settingsRows[rowIndex].arrowRightRT = ar as RectTransform;
                settingsRows[rowIndex].arrowRightBasePos = settingsRows[rowIndex].arrowRightRT.anchoredPosition;
            }
        }
    }

    private void InitDoorAndCamera()
    {
        if (doorLeafRight == null || doorLeafLeft == null)
        {
            var castleDoor = GameObject.Find("castle_door");
            if (castleDoor != null)
            {
                if (doorLeafRight == null) doorLeafRight = castleDoor.transform.Find("Door_Leaf_Right");
                if (doorLeafLeft == null) doorLeafLeft = castleDoor.transform.Find("Door_Leaf_Left");
            }
        }

        if (mainCamera == null)
        {
            mainCamera = Camera.main;
            if (mainCamera == null)
            {
                var camGO = GameObject.Find("Main Camera");
                if (camGO != null) mainCamera = camGO.GetComponent<Camera>();
            }
        }

        if (mainCamera != null)
        {
            defaultCameraPos = mainCamera.transform.position;
            targetCameraPos = defaultCameraPos;
        }

        if (startZoomSound == null)
        {
#if UNITY_EDITOR
            startZoomSound = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/SFX/whoosh-effect.mp3");
#endif
        }

        targetDoorAngleY = 0f;
        currentDoorAngleY = 0f;
        if (doorLeafRight != null) doorLeafRight.localRotation = Quaternion.Euler(270f, 0f, 0f);
        if (doorLeafLeft != null) doorLeafLeft.localRotation = Quaternion.Euler(270f, 0f, 0f);
    }

    private void UpdateDoorAndCameraTargets()
    {
        if (isZoomingToDoor) return;

        if (currentState == MenuState.MainMenu)
        {
            if (mainMenuIndex == 0) // Start
            {
                targetDoorAngleY = doorOpenAngleY;
                targetCameraPos = defaultCameraPos;
            }
            else if (mainMenuIndex == 2) // Exit
            {
                targetDoorAngleY = 0f;
                targetCameraPos = exitCameraPos;
            }
            else // Settings
            {
                targetDoorAngleY = 0f;
                targetCameraPos = defaultCameraPos;
            }
        }
        else if (currentState == MenuState.ExitConfirm)
        {
            targetDoorAngleY = 0f;
            targetCameraPos = exitCameraPos;
        }
        else
        {
            targetDoorAngleY = 0f;
            targetCameraPos = defaultCameraPos;
        }
    }

    #endregion

    #region State Management & Smooth Transitions

    public void SetMenuState(MenuState newState, bool playSfx = true, bool instant = false)
    {
        MenuState oldState = currentState;
        currentState = newState;

        if (activeTransitionRoutine != null)
        {
            StopCoroutine(activeTransitionRoutine);
        }

        if (instant)
        {
            ApplyPanelVisibilityInstant(newState);
        }
        else
        {
            activeTransitionRoutine = StartCoroutine(TransitionRoutine(oldState, newState));
        }

        // Initialize target visuals
        if (newState == MenuState.MainMenu)
        {
            UpdateMainMenuVisuals(true);
        }
        else if (newState == MenuState.Settings)
        {
            SwitchSettingsCategory(currentSettingsCategory, false);
            UpdateDoorAndCameraTargets();
        }
        else if (newState == MenuState.ExitConfirm)
        {
            exitModalIndex = 0;
            UpdateExitModalVisuals(true);
            UpdateDoorAndCameraTargets();
            if (exitModalCardRect != null)
            {
                exitModalCardRect.localScale = Vector3.one * 0.82f; // pop-in scale
            }
        }
        else if (newState == MenuState.PressAnyKey)
        {
            UpdateDoorAndCameraTargets();
        }

        if (instant)
        {
            currentDoorAngleY = targetDoorAngleY;
            if (doorLeafRight != null) doorLeafRight.localRotation = Quaternion.Euler(270f, currentDoorAngleY, 0f);
            if (mainCamera != null) mainCamera.transform.position = targetCameraPos;
        }

        if (playSfx)
        {
            PlaySound(confirmSound);
        }
    }

    private void ApplyPanelVisibilityInstant(MenuState state)
    {
        SetPanelAlpha(pressAnyKeyPanel, pressAnyKeyCG, state == MenuState.PressAnyKey ? 1f : 0f);
        SetPanelAlpha(mainMenuPanel, mainMenuCG, state == MenuState.MainMenu ? 1f : 0f);
        SetPanelAlpha(settingsPanel, settingsCG, state == MenuState.Settings ? 1f : 0f);
        SetPanelAlpha(exitConfirmModal, exitModalCG, state == MenuState.ExitConfirm ? 1f : 0f);
        SetPanelAlpha(keyHintsPanel, keyHintsCG, state != MenuState.PressAnyKey ? 1f : 0f);
    }

    private void SetPanelAlpha(GameObject panel, CanvasGroup cg, float alpha)
    {
        if (panel == null) return;
        panel.SetActive(alpha > 0.001f);
        if (cg != null)
        {
            cg.alpha = alpha;
            cg.interactable = alpha > 0.9f;
            cg.blocksRaycasts = alpha > 0.9f;
        }
    }

    private IEnumerator TransitionRoutine(MenuState fromState, MenuState toState)
    {
        isTransitioning = true;

        CanvasGroup fromCG = GetCanvasGroupForState(fromState);
        CanvasGroup toCG = GetCanvasGroupForState(toState);
        GameObject toPanel = GetPanelForState(toState);

        // 1. Fade out current panel
        if (fromCG != null)
        {
            fromCG.interactable = false;
            fromCG.blocksRaycasts = false;
            float elapsed = 0f;
            float duration = 0.10f;
            float startAlpha = fromCG.alpha;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                fromCG.alpha = Mathf.Lerp(startAlpha, 0f, elapsed / duration);
                yield return null;
            }
            fromCG.alpha = 0f;
            GameObject fromPanel = GetPanelForState(fromState);
            if (fromPanel != null) fromPanel.SetActive(false);
        }

        // Manage KeyHints visibility
        if (keyHintsPanel != null && keyHintsCG != null)
        {
            bool showHints = (toState != MenuState.PressAnyKey);
            keyHintsPanel.SetActive(showHints);
            keyHintsCG.alpha = showHints ? 1f : 0f;
        }

        // 2. Prepare & Fade in next panel
        if (toPanel != null)
        {
            toPanel.SetActive(true);
        }

        if (toCG != null)
        {
            RectTransform toRT = toCG.GetComponent<RectTransform>();
            Vector2 basePos = Vector2.zero;
            if (toRT != null)
            {
                basePos = toRT.anchoredPosition;
                toRT.anchoredPosition = new Vector2(basePos.x, basePos.y - 15f); // subtle settle
            }

            float elapsed = 0f;
            float duration = 0.16f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float ease = Mathf.SmoothStep(0f, 1f, t);
                toCG.alpha = ease;
                if (toRT != null)
                {
                    toRT.anchoredPosition = Vector2.Lerp(new Vector2(basePos.x, basePos.y - 15f), basePos, ease);
                }
                yield return null;
            }

            toCG.alpha = 1f;
            toCG.interactable = true;
            toCG.blocksRaycasts = true;
            if (toRT != null) toRT.anchoredPosition = basePos;
        }

        isTransitioning = false;
    }

    private CanvasGroup GetCanvasGroupForState(MenuState state)
    {
        switch (state)
        {
            case MenuState.PressAnyKey: return pressAnyKeyCG;
            case MenuState.MainMenu: return mainMenuCG;
            case MenuState.Settings: return settingsCG;
            case MenuState.ExitConfirm: return exitModalCG;
            default: return null;
        }
    }

    private GameObject GetPanelForState(MenuState state)
    {
        switch (state)
        {
            case MenuState.PressAnyKey: return pressAnyKeyPanel;
            case MenuState.MainMenu: return mainMenuPanel;
            case MenuState.Settings: return settingsPanel;
            case MenuState.ExitConfirm: return exitConfirmModal;
            default: return null;
        }
    }

    #endregion

    #region Per-Frame Animations (Juice & Smooth Easing)

    private void UpdateAnimations()
    {
        float dt = Time.unscaledDeltaTime;

        // 1. Update Main Menu Buttons
        UpdateAnimatedOption(startOption, dt);
        UpdateAnimatedOption(settingsOption, dt);
        UpdateAnimatedOption(exitOption, dt);

        // 2. Update Settings Rows & Arrows
        UpdateSettingsRowsAnimation(dt);
        UpdateAnimatedOption(settingsBackOption, dt);

        // 3. Update Exit Modal Options & Card Elastic Scale
        UpdateAnimatedOption(confirmExitOption, dt);
        UpdateAnimatedOption(cancelExitOption, dt);

        if (currentState == MenuState.ExitConfirm && exitModalCardRect != null)
        {
            exitModalCardRect.localScale = Vector3.Lerp(exitModalCardRect.localScale, Vector3.one, dt * 14f);
        }

        // 4. Update Key Badges Scale Punch
        confirmBadgeScale = Mathf.Lerp(confirmBadgeScale, 1.0f, dt * 14f);
        backBadgeScale = Mathf.Lerp(backBadgeScale, 1.0f, dt * 14f);

        if (confirmBadgeRect != null) confirmBadgeRect.localScale = Vector3.one * confirmBadgeScale;
        if (backBadgeRect != null) backBadgeRect.localScale = Vector3.one * backBadgeScale;

        // 5. Smooth Door Leaf & Camera Navigation Interpolation
        if (!isZoomingToDoor)
        {
            currentDoorAngleY = Mathf.Lerp(currentDoorAngleY, targetDoorAngleY, dt * doorSmoothSpeed);
            if (doorLeafRight != null)
            {
                doorLeafRight.localRotation = Quaternion.Euler(270f, currentDoorAngleY, 0f);
            }

            if (mainCamera != null)
            {
                mainCamera.transform.position = Vector3.Lerp(mainCamera.transform.position, targetCameraPos, dt * cameraSmoothSpeed);
            }
        }
    }

    private void UpdateAnimatedOption(AnimatedOption opt, float dt)
    {
        if (opt == null) return;

        // Smooth Scale
        opt.currentScale = Mathf.Lerp(opt.currentScale, opt.targetScale, dt * 15f);
        if (opt.rootTransform != null)
        {
            opt.rootTransform.localScale = opt.baseScale * opt.currentScale;
        }

        // Smooth Alpha (preserve label ink RGB color)
        opt.currentAlpha = Mathf.Lerp(opt.currentAlpha, opt.targetAlpha, dt * 15f);
        if (opt.label != null)
        {
            Color c = opt.label.color;
            c.a = opt.currentAlpha;
            opt.label.color = c;
        }

        // Smooth Paws Scale & Idle Floating
        opt.pawScale = Mathf.Lerp(opt.pawScale, opt.targetPawScale, dt * 18f);

        if (opt.pawScale > 0.01f)
        {
            if (opt.pawsContainer != null && !opt.pawsContainer.activeSelf)
                opt.pawsContainer.SetActive(true);

            // Living paws: cute subtle bobbing and tilting
            float bob = Mathf.Sin(Time.unscaledTime * 4.5f) * 3.5f;
            float tilt = Mathf.Sin(Time.unscaledTime * 3.5f) * 6.0f;

            if (opt.leftPaw != null)
            {
                opt.leftPaw.localScale = Vector3.one * opt.pawScale;
                opt.leftPaw.anchoredPosition = new Vector2(opt.leftPawBasePos.x, opt.leftPawBasePos.y + bob);
                opt.leftPaw.localEulerAngles = new Vector3(0f, 0f, tilt);
            }

            if (opt.rightPaw != null)
            {
                opt.rightPaw.localScale = Vector3.one * opt.pawScale;
                opt.rightPaw.anchoredPosition = new Vector2(opt.rightPawBasePos.x, opt.rightPawBasePos.y + bob);
                opt.rightPaw.localEulerAngles = new Vector3(0f, 0f, -tilt);
            }
        }
        else
        {
            if (opt.pawsContainer != null && opt.pawsContainer.activeSelf)
                opt.pawsContainer.SetActive(false);
        }
    }

    private void UpdateSettingsRowsAnimation(float dt)
    {
        if (settingsRows == null) return;

        for (int i = 0; i < settingsRows.Length; i++)
        {
            var row = settingsRows[i];
            if (row == null) continue;

            // Smooth Scale & Alpha
            row.currentScale = Mathf.Lerp(row.currentScale, row.targetScale, dt * 15f);
            row.currentAlpha = Mathf.Lerp(row.currentAlpha, row.targetAlpha, dt * 15f);

            if (row.label != null)
            {
                row.label.transform.localScale = Vector3.one * row.currentScale;
                Color c = row.label.color;
                c.a = row.currentAlpha;
                row.label.color = c;
            }

            // Arrow Scale & Visibility
            row.arrowScale = Mathf.Lerp(row.arrowScale, row.targetArrowScale, dt * 18f);

            bool showArrows = row.arrowScale > 0.02f;
            if (row.arrowLeft != null && row.arrowLeft.activeSelf != showArrows) row.arrowLeft.SetActive(showArrows);
            if (row.arrowRight != null && row.arrowRight.activeSelf != showArrows) row.arrowRight.SetActive(showArrows);

            // Arrow Tactile Punch Recovery
            row.punchOffsetLeft = Mathf.Lerp(row.punchOffsetLeft, 0f, dt * 18f);
            row.punchOffsetRight = Mathf.Lerp(row.punchOffsetRight, 0f, dt * 18f);

            if (row.arrowLeftRT != null)
            {
                row.arrowLeftRT.localScale = Vector3.one * row.arrowScale;
                row.arrowLeftRT.anchoredPosition = row.arrowLeftBasePos + new Vector2(row.punchOffsetLeft, 0f);
            }

            if (row.arrowRightRT != null)
            {
                row.arrowRightRT.localScale = Vector3.one * row.arrowScale;
                row.arrowRightRT.anchoredPosition = row.arrowRightBasePos + new Vector2(row.punchOffsetRight, 0f);
            }

            // Active Slider Handle Pulse
            if (row.sliderHandleRT != null)
            {
                float targetHandle = (i == settingsIndex) ? (1.25f + Mathf.Sin(Time.unscaledTime * 5f) * 0.08f) : 1.0f;
                row.sliderHandleRT.localScale = Vector3.Lerp(row.sliderHandleRT.localScale, Vector3.one * targetHandle, dt * 14f);
            }
        }
    }

    #endregion

    #region Press Any Key Screen

    private void UpdatePressAnyKey()
    {
        if (pressAnyKeyText != null)
        {
            float t = (Mathf.Sin(Time.unscaledTime * pulseSpeed) + 1f) * 0.5f;
            float alpha = Mathf.Lerp(minAlpha, maxAlpha, t);
            Color c = pressAnyKeyText.color;
            c.a = alpha;
            pressAnyKeyText.color = c;
        }

        if (InputSystemInput.AnyKeyDown && !InputSystemInput.GetKeyDown(KeyCode.Escape))
        {
            PunchConfirmBadge();
            SetMenuState(MenuState.MainMenu, true);
        }
    }

    #endregion

    #region Main Menu Screen

    private void UpdateMainMenuInput()
    {
        if (InputSystemInput.GetKeyDown(KeyCode.LeftArrow) ||
            InputSystemInput.GetKeyDown(KeyCode.A) ||
            InputSystemInput.DpadLeftPressedThisFrame)
        {
            mainMenuIndex = (mainMenuIndex - 1 + 3) % 3;
            PlaySound(navSound);
            UpdateMainMenuVisuals();
        }
        else if (InputSystemInput.GetKeyDown(KeyCode.RightArrow) ||
                 InputSystemInput.GetKeyDown(KeyCode.D) ||
                 InputSystemInput.DpadRightPressedThisFrame)
        {
            mainMenuIndex = (mainMenuIndex + 1) % 3;
            PlaySound(navSound);
            UpdateMainMenuVisuals();
        }

        if (InputSystemInput.GetKeyDown(KeyCode.Return) ||
            InputSystemInput.GetKeyDown(KeyCode.KeypadEnter) ||
            InputSystemInput.GetKeyDown(KeyCode.Space) ||
            InputSystemInput.SubmitPressedThisFrame)
        {
            PunchConfirmBadge();
            TriggerMainMenuSelection();
        }

        if (InputSystemInput.GetKeyDown(KeyCode.Escape) || InputSystemInput.CancelPressedThisFrame)
        {
            PunchBackBadge();
            PlaySound(backSound);
            SetMenuState(MenuState.PressAnyKey, false);
        }
    }

    public void SelectMainMenuButton(int index)
    {
        if (mainMenuIndex != index)
        {
            mainMenuIndex = index;
            PlaySound(navSound);
            UpdateMainMenuVisuals();
        }
    }

    private void UpdateMainMenuVisuals(bool snap = false)
    {
        SetOptionVisualState(startOption, mainMenuIndex == 0, snap);
        SetOptionVisualState(settingsOption, mainMenuIndex == 1, snap);
        SetOptionVisualState(exitOption, mainMenuIndex == 2, snap);
        UpdateDoorAndCameraTargets();
    }

    private void SetOptionVisualState(AnimatedOption opt, bool isSelected, bool snap = false)
    {
        if (opt == null) return;

        opt.targetScale = isSelected ? 1.10f : 1.0f;
        opt.targetAlpha = 1.0f; // Always full opacity (1.0f), never fade to 0.55f!
        opt.targetPawScale = isSelected ? 1.0f : 0.0f;

        if (isSelected && !snap)
        {
            opt.currentScale = 1.20f; // Punch bounce!
            opt.pawScale = 0.25f;    // Pop-in start
        }

        if (snap)
        {
            opt.currentScale = opt.targetScale;
            opt.currentAlpha = opt.targetAlpha;
            opt.pawScale = opt.targetPawScale;
            if (opt.rootTransform != null)
            {
                opt.rootTransform.localScale = opt.baseScale * opt.currentScale;
            }
        }
    }

    public void TriggerMainMenuSelection()
    {
        PlaySound(confirmSound);
        switch (mainMenuIndex)
        {
            case 0: OnStartClicked(); break;
            case 1: OnSettingsClicked(); break;
            case 2: OnExitClicked(); break;
        }
    }

    public void OnStartClicked()
    {
        if (isTransitioning || isZoomingToDoor) return;
        isTransitioning = true;
        isZoomingToDoor = true;
        PlaySound(confirmSound);
        PunchConfirmBadge();
        StartCoroutine(StartGameRoutine());
    }

    public void OnSettingsClicked()
    {
        PunchConfirmBadge();
        SetMenuState(MenuState.Settings);
    }

    public void OnExitClicked()
    {
        PunchConfirmBadge();
        SetMenuState(MenuState.ExitConfirm);
    }

    private IEnumerator StartGameRoutine()
    {
        if (CheckpointManager.Instance != null)
        {
            CheckpointManager.Instance.MarkTutorialCompleted();
        }

        if (CheckpointManager.Instance != null)
        {
            CheckpointManager.Instance.ResetRunState();
        }

        // Ensure door target is fully open
        targetDoorAngleY = doorOpenAngleY;

        // Play whoosh/zoom sound if available
        if (startZoomSound != null)
        {
            PlaySound(startZoomSound);
        }

        float zoomDuration = Mathf.Max(0.6f, startZoomDuration);
        float elapsed = 0f;
        Vector3 startCamPos = mainCamera != null ? mainCamera.transform.position : defaultCameraPos;
        Quaternion startCamRot = mainCamera != null ? mainCamera.transform.rotation : Quaternion.identity;
        Quaternion targetCamRot = Quaternion.Euler(-3.5f, 0f, 0f);

        while (elapsed < zoomDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / zoomDuration);
            float ease = t * t * (3f - 2f * t); // Smoothstep ease

            // Fast snap/finish opening door
            currentDoorAngleY = Mathf.Lerp(currentDoorAngleY, doorOpenAngleY, Time.unscaledDeltaTime * 12f);
            if (doorLeafRight != null)
            {
                doorLeafRight.localRotation = Quaternion.Euler(270f, currentDoorAngleY, 0f);
            }

            // Smooth camera glide into opened door
            if (mainCamera != null)
            {
                mainCamera.transform.position = Vector3.Lerp(startCamPos, zoomCameraPos, ease);
                mainCamera.transform.rotation = Quaternion.Slerp(startCamRot, targetCamRot, ease);
            }

            // Fade out UI smoothly during first part of zoom
            if (mainMenuCG != null)
            {
                mainMenuCG.alpha = Mathf.Lerp(1f, 0f, t * 2.2f);
            }
            if (keyHintsCG != null)
            {
                keyHintsCG.alpha = Mathf.Lerp(1f, 0f, t * 2.2f);
            }

            yield return null;
        }

        if (mainCamera != null)
        {
            mainCamera.transform.position = zoomCameraPos;
        }

        yield return new WaitForSecondsRealtime(0.1f);

        if (!string.IsNullOrEmpty(targetSceneName) && Application.CanStreamedLevelBeLoaded(targetSceneName))
        {
            SceneManager.LoadScene(targetSceneName);
        }
        else if (SceneManager.sceneCountInBuildSettings > 1)
        {
            SceneManager.LoadScene(1);
        }
        else
        {
            Debug.LogWarning($"[MainMenuUIController] Target scene '{targetSceneName}' not found in Build Settings.");
            isTransitioning = false;
            isZoomingToDoor = false;
        }
    }

    #endregion

    #region Settings Screen

    private void UpdateSettingsInput()
    {
        // Category switching with Q / E, LB / RB, or Tab
        if (InputSystemInput.GetKeyDown(KeyCode.Q) || InputSystemInput.GetKeyDown(KeyCode.JoystickButton4))
        {
            SwitchSettingsCategory((currentSettingsCategory - 1 + 3) % 3);
            return;
        }
        else if (InputSystemInput.GetKeyDown(KeyCode.E) || InputSystemInput.GetKeyDown(KeyCode.JoystickButton5) || InputSystemInput.GetKeyDown(KeyCode.Tab))
        {
            SwitchSettingsCategory((currentSettingsCategory + 1) % 3);
            return;
        }

        if (currentSettingsCategory == 0)
        {
            UpdateAudioSettingsInput();
        }
        else if (currentSettingsCategory == 1)
        {
            UpdateControllerSettingsInput();
        }
        else if (currentSettingsCategory == 2)
        {
            UpdateLanguageSettingsInput();
        }
    }

    private void UpdateAudioSettingsInput()
    {
        // Up / Down
        if (InputSystemInput.GetKeyDown(KeyCode.UpArrow) ||
            InputSystemInput.GetKeyDown(KeyCode.W) ||
            InputSystemInput.DpadUpPressedThisFrame)
        {
            settingsIndex = (settingsIndex - 1 + 6) % 6;
            PlaySound(navSound);
            UpdateSettingsVisuals();
        }
        else if (InputSystemInput.GetKeyDown(KeyCode.DownArrow) ||
                 InputSystemInput.GetKeyDown(KeyCode.S) ||
                 InputSystemInput.DpadDownPressedThisFrame)
        {
            settingsIndex = (settingsIndex + 1) % 6;
            PlaySound(navSound);
            UpdateSettingsVisuals();
        }

        // Left / Right adjustments with tactile arrow punch + hold-to-repeat on sliders
        int pressDir = 0;
        if (InputSystemInput.GetKeyDown(KeyCode.LeftArrow) ||
            InputSystemInput.GetKeyDown(KeyCode.A) ||
            InputSystemInput.DpadLeftPressedThisFrame) pressDir = -1;
        else if (InputSystemInput.GetKeyDown(KeyCode.RightArrow) ||
                 InputSystemInput.GetKeyDown(KeyCode.D) ||
                 InputSystemInput.DpadRightPressedThisFrame) pressDir = 1;

        if (pressDir != 0)
        {
            PunchCurrentRowArrow(pressDir);
            AdjustSettingsValue(pressDir);
            if (settingsIndex <= 2)
            {
                audioHeldDir = pressDir;
                audioRepeatTimer = AudioRepeatDelay;
            }
            else
            {
                audioHeldDir = 0;
            }
        }
        else if (settingsIndex <= 2)
        {
            bool leftHeld = InputSystemInput.GetKey(KeyCode.LeftArrow) ||
                            InputSystemInput.GetKey(KeyCode.A) ||
                            InputSystemInput.DpadLeftPressed;
            bool rightHeld = InputSystemInput.GetKey(KeyCode.RightArrow) ||
                             InputSystemInput.GetKey(KeyCode.D) ||
                             InputSystemInput.DpadRightPressed;
            int holdDir = (leftHeld && !rightHeld) ? -1 : ((rightHeld && !leftHeld) ? 1 : 0);

            if (holdDir != 0 && holdDir == audioHeldDir)
            {
                audioRepeatTimer -= Time.unscaledDeltaTime;
                if (audioRepeatTimer <= 0f)
                {
                    PunchCurrentRowArrow(holdDir);
                    AdjustSettingsValue(holdDir);
                    audioRepeatTimer = AudioRepeatInterval;
                }
            }
            else
            {
                audioHeldDir = holdDir;
                audioRepeatTimer = AudioRepeatDelay;
            }
        }
        else
        {
            audioHeldDir = 0;
        }

        // Confirm
        if (InputSystemInput.GetKeyDown(KeyCode.Return) || InputSystemInput.GetKeyDown(KeyCode.KeypadEnter) || InputSystemInput.GetKeyDown(KeyCode.Space) || InputSystemInput.GetKeyDown(KeyCode.JoystickButton0))
        {
            PunchConfirmBadge();
            if (settingsIndex == 5)
            {
                OnSettingsBackClicked();
            }
            else if (settingsIndex == 3)
            {
                PunchCurrentRowArrow(1);
                CycleResolution(1);
            }
            else if (settingsIndex == 4)
            {
                PunchCurrentRowArrow(1);
                CycleDisplayMode(1);
            }
        }

        // Back: ESC or Gamepad B
        if (InputSystemInput.GetKeyDown(KeyCode.Escape) || InputSystemInput.GetKeyDown(KeyCode.JoystickButton1))
        {
            PunchBackBadge();
            OnSettingsBackClicked();
        }
    }

    private void UpdateControllerSettingsInput()
    {
        // 1 / 2 direct mode switch
        if (InputSystemInput.GetKeyDown(KeyCode.Alpha1) || InputSystemInput.GetKeyDown(KeyCode.Keypad1))
        {
            SetControllerMode(0);
        }
        else if (InputSystemInput.GetKeyDown(KeyCode.Alpha2) || InputSystemInput.GetKeyDown(KeyCode.Keypad2))
        {
            SetControllerMode(1);
        }

        // Up / Down navigation among controller settings rows
        // 0: Mode Tabs, 1: Vibration, 2: Sensitivity, 3: Swap, 4: Reset, 5: Back
        if (InputSystemInput.GetKeyDown(KeyCode.UpArrow) ||
            InputSystemInput.GetKeyDown(KeyCode.W) ||
            InputSystemInput.DpadUpPressedThisFrame)
        {
            controllerNavRowIndex = (controllerNavRowIndex - 1 + 6) % 6;
            PlaySound(navSound);
            UpdateControllerNavVisuals();
        }
        else if (InputSystemInput.GetKeyDown(KeyCode.DownArrow) ||
                 InputSystemInput.GetKeyDown(KeyCode.S) ||
                 InputSystemInput.DpadDownPressedThisFrame)
        {
            controllerNavRowIndex = (controllerNavRowIndex + 1) % 6;
            PlaySound(navSound);
            UpdateControllerNavVisuals();
        }

        // Left / Right adjustments
        if (InputSystemInput.GetKeyDown(KeyCode.LeftArrow) ||
            InputSystemInput.GetKeyDown(KeyCode.A) ||
            InputSystemInput.DpadLeftPressedThisFrame)
        {
            if (controllerNavRowIndex == 0)
            {
                SetControllerMode(0);
            }
            else if (controllerNavRowIndex == 1)
            {
                ToggleVibration();
            }
            else if (controllerNavRowIndex == 2)
            {
                AdjustSensitivity(-0.1f);
            }
            else if (controllerNavRowIndex == 3)
            {
                ToggleButtonSwap();
            }
        }
        else if (InputSystemInput.GetKeyDown(KeyCode.RightArrow) ||
                 InputSystemInput.GetKeyDown(KeyCode.D) ||
                 InputSystemInput.DpadRightPressedThisFrame)
        {
            if (controllerNavRowIndex == 0)
            {
                SetControllerMode(1);
            }
            else if (controllerNavRowIndex == 1)
            {
                ToggleVibration();
            }
            else if (controllerNavRowIndex == 2)
            {
                AdjustSensitivity(+0.1f);
            }
            else if (controllerNavRowIndex == 3)
            {
                ToggleButtonSwap();
            }
        }

        // Confirm: Enter, Space, or Gamepad A
        if (InputSystemInput.GetKeyDown(KeyCode.Return) || InputSystemInput.GetKeyDown(KeyCode.KeypadEnter) || InputSystemInput.GetKeyDown(KeyCode.Space) || InputSystemInput.GetKeyDown(KeyCode.JoystickButton0))
        {
            PunchConfirmBadge();
            if (controllerNavRowIndex == 0)
            {
                SetControllerMode(controllerModeIndex == 0 ? 1 : 0);
            }
            else if (controllerNavRowIndex == 1)
            {
                ToggleVibration();
            }
            else if (controllerNavRowIndex == 2)
            {
                AdjustSensitivity(+0.1f);
            }
            else if (controllerNavRowIndex == 3)
            {
                ToggleButtonSwap();
            }
            else if (controllerNavRowIndex == 4)
            {
                ResetControllerDefaults();
            }
            else if (controllerNavRowIndex == 5)
            {
                OnSettingsBackClicked();
            }
        }

        // Back: ESC or Gamepad B
        if (InputSystemInput.GetKeyDown(KeyCode.Escape) || InputSystemInput.GetKeyDown(KeyCode.JoystickButton1))
        {
            PunchBackBadge();
            OnSettingsBackClicked();
        }
    }

    private void PunchCurrentRowArrow(int direction)
    {
        if (settingsIndex >= 0 && settingsIndex < settingsRows.Length)
        {
            var row = settingsRows[settingsIndex];
            if (row != null)
            {
                if (direction < 0) row.punchOffsetLeft = -9f;
                else row.punchOffsetRight = +9f;
            }
        }
    }

    public void SelectSettingsItem(int index)
    {
        if (settingsIndex != index)
        {
            settingsIndex = index;
            PlaySound(navSound);
            UpdateSettingsVisuals();
        }
    }

    private void AdjustSettingsValue(int direction)
    {
        PlaySound(nudgeSound);
        switch (settingsIndex)
        {
            case 0:
                if (masterVolumeSlider != null)
                    masterVolumeSlider.value = Mathf.Clamp01(masterVolumeSlider.value + direction * 0.05f);
                break;
            case 1:
                if (bgmVolumeSlider != null)
                    bgmVolumeSlider.value = Mathf.Clamp01(bgmVolumeSlider.value + direction * 0.05f);
                break;
            case 2:
                if (sfxVolumeSlider != null)
                    sfxVolumeSlider.value = Mathf.Clamp01(sfxVolumeSlider.value + direction * 0.05f);
                break;
            case 3:
                CycleResolution(direction);
                break;
            case 4:
                CycleDisplayMode(direction);
                break;
        }
    }

    private void UpdateSettingsVisuals(bool snap = false)
    {
        if (settingsRows == null) return;
        // 1. Update settings rows 0 to 4
        for (int i = 0; i < settingsRows.Length; i++)
        {
            var row = settingsRows[i];
            if (row == null) continue;

            bool isSelected = (i == settingsIndex);
            row.targetScale = isSelected ? 1.08f : 1.0f;
            row.targetAlpha = 1.0f; // Always full opacity (1.0f), never fade to 0.55f!
            row.targetArrowScale = isSelected ? 1.0f : 0.0f;

            if (isSelected && !snap)
            {
                row.currentScale = 1.15f; // Punch
            }

            if (snap)
            {
                row.currentScale = row.targetScale;
                row.currentAlpha = row.targetAlpha;
                row.arrowScale = row.targetArrowScale;
            }
        }

        // 2. Update BACK button (row 5)
        SetOptionVisualState(settingsBackOption, settingsIndex == 5, snap);
    }

    public void OnSettingsBackClicked()
    {
        PunchBackBadge();
        PlaySound(backSound);
        SavePreferences();
        SetMenuState(MenuState.MainMenu, false);
    }

    public void CycleResolution(int direction)
    {
        if (availableResolutions == null || availableResolutions.Count == 0) return;
        currentResolutionIndex = (currentResolutionIndex + direction + availableResolutions.Count) % availableResolutions.Count;
        ApplyResolution(currentResolutionIndex);
        PlaySound(navSound);
    }

    public void CycleDisplayMode(int direction)
    {
        currentDisplayModeIndex = (currentDisplayModeIndex + direction + displayModes.Length) % displayModes.Length;
        ApplyDisplayMode(currentDisplayModeIndex);
        PlaySound(navSound);
    }

    private void ApplyResolution(int index)
    {
        if (index >= 0 && index < availableResolutions.Count)
        {
            Resolution res = availableResolutions[index];
            Screen.SetResolution(res.width, res.height, Screen.fullScreenMode, res.refreshRateRatio);
            UpdateResolutionText(res);
        }
    }

    private void UpdateResolutionText(Resolution res)
    {
        if (resolutionValueText != null)
        {
            int refresh = Mathf.RoundToInt((float)res.refreshRateRatio.value);
            if (refresh <= 0) refresh = 60;
            resolutionValueText.text = $"{res.width} X {res.height} ({refresh}HZ)";
        }
    }

    private void ApplyDisplayMode(int index)
    {
        switch (index)
        {
            case 0: Screen.fullScreenMode = FullScreenMode.FullScreenWindow; break;
            case 1: Screen.fullScreenMode = FullScreenMode.ExclusiveFullScreen; break;
            case 2: Screen.fullScreenMode = FullScreenMode.Windowed; break;
        }

        if (displayModeValueText != null)
        {
            displayModeValueText.text = displayModes[index];
        }
    }

    #endregion

    #region Exit Confirmation Modal

    private void UpdateExitConfirmInput()
    {
        if (InputSystemInput.GetKeyDown(KeyCode.LeftArrow) ||
            InputSystemInput.GetKeyDown(KeyCode.A) ||
            InputSystemInput.DpadLeftPressedThisFrame)
        {
            exitModalIndex = 0; // Confirm
            PlaySound(navSound);
            UpdateExitModalVisuals();
        }
        else if (InputSystemInput.GetKeyDown(KeyCode.RightArrow) ||
                 InputSystemInput.GetKeyDown(KeyCode.D) ||
                 InputSystemInput.DpadRightPressedThisFrame)
        {
            exitModalIndex = 1; // Cancel
            PlaySound(navSound);
            UpdateExitModalVisuals();
        }

        if (InputSystemInput.GetKeyDown(KeyCode.Return) ||
            InputSystemInput.GetKeyDown(KeyCode.KeypadEnter) ||
            InputSystemInput.GetKeyDown(KeyCode.Space) ||
            InputSystemInput.SubmitPressedThisFrame)
        {
            PunchConfirmBadge();
            if (exitModalIndex == 0) OnConfirmExitClicked();
            else OnCancelExitClicked();
        }

        if (InputSystemInput.GetKeyDown(KeyCode.Escape) || InputSystemInput.CancelPressedThisFrame)
        {
            PunchBackBadge();
            OnCancelExitClicked();
        }
    }

    public void SelectExitModalOption(int index)
    {
        if (exitModalIndex != index)
        {
            exitModalIndex = index;
            PlaySound(navSound);
            UpdateExitModalVisuals();
        }
    }

    private void UpdateExitModalVisuals(bool snap = false)
    {
        SetOptionVisualState(confirmExitOption, exitModalIndex == 0, snap);
        SetOptionVisualState(cancelExitOption, exitModalIndex == 1, snap);
    }

    public void OnConfirmExitClicked()
    {
        PlaySound(confirmSound);
        PunchConfirmBadge();
        Debug.Log("[MainMenuUIController] Quitting Application...");
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    public void OnCancelExitClicked()
    {
        PunchBackBadge();
        PlaySound(backSound);
        SetMenuState(MenuState.MainMenu, false);
    }

    #endregion

    #region Badges Punch Feedback

    public void PunchConfirmBadge()
    {
        confirmBadgeScale = 0.88f;
    }

    public void PunchBackBadge()
    {
        backBadgeScale = 0.88f;
    }

    #endregion

    #region Button & Slider Listeners

    private void SetupButtonListeners()
    {
        if (startButton != null)
        {
            startButton.onClick.AddListener(OnStartClicked);
            AddHoverTrigger(startButton.gameObject, () => SelectMainMenuButton(0));
        }

        if (settingsButton != null)
        {
            settingsButton.onClick.AddListener(OnSettingsClicked);
            AddHoverTrigger(settingsButton.gameObject, () => SelectMainMenuButton(1));
        }

        if (exitButton != null)
        {
            exitButton.onClick.AddListener(OnExitClicked);
            AddHoverTrigger(exitButton.gameObject, () => SelectMainMenuButton(2));
        }

        if (settingsBackButton != null)
        {
            settingsBackButton.onClick.AddListener(OnSettingsBackClicked);
            AddHoverTrigger(settingsBackButton.gameObject, () => SelectSettingsItem(5));
        }

        // Category Tabs
        if (audioVideoTabButton != null)
        {
            audioVideoTabButton.onClick.AddListener(() => SwitchSettingsCategory(0));
        }
        if (controllerTabButton != null)
        {
            controllerTabButton.onClick.AddListener(() => SwitchSettingsCategory(1));
        }
        if (languageTabButton != null)
        {
            languageTabButton.onClick.AddListener(() => SwitchSettingsCategory(2));
        }

        // Language Buttons
        if (thLanguageButton != null)
        {
            thLanguageButton.onClick.AddListener(() => SelectLanguageByIndex(0));
            AddHoverTrigger(thLanguageButton.gameObject, () => SetLanguageNavIndex(0));
        }
        if (enLanguageButton != null)
        {
            enLanguageButton.onClick.AddListener(() => SelectLanguageByIndex(1));
            AddHoverTrigger(enLanguageButton.gameObject, () => SetLanguageNavIndex(1));
        }
        if (zhLanguageButton != null)
        {
            zhLanguageButton.onClick.AddListener(() => SelectLanguageByIndex(2));
            AddHoverTrigger(zhLanguageButton.gameObject, () => SetLanguageNavIndex(2));
        }
        if (languageBackButton != null)
        {
            languageBackButton.onClick.AddListener(OnSettingsBackClicked);
            AddHoverTrigger(languageBackButton.gameObject, () => SetLanguageNavIndex(3));
        }

        // Controller Mode Sub-Tabs
        if (gameplayModeButton != null)
        {
            gameplayModeButton.onClick.AddListener(() => SetControllerMode(0));
        }
        if (menuModeButton != null)
        {
            menuModeButton.onClick.AddListener(() => SetControllerMode(1));
        }

        // Controller Settings Actions
        if (vibrationButton != null)
        {
            vibrationButton.onClick.AddListener(ToggleVibration);
        }
        if (sensitivityMinusButton != null)
        {
            sensitivityMinusButton.onClick.AddListener(() => AdjustSensitivity(-0.1f));
        }
        if (sensitivityPlusButton != null)
        {
            sensitivityPlusButton.onClick.AddListener(() => AdjustSensitivity(+0.1f));
        }
        if (buttonSwapButton != null)
        {
            buttonSwapButton.onClick.AddListener(ToggleButtonSwap);
        }
        if (resetControllerDefaultsButton != null)
        {
            resetControllerDefaultsButton.onClick.AddListener(ResetControllerDefaults);
        }
        if (controllerBackButton != null)
        {
            controllerBackButton.onClick.AddListener(OnSettingsBackClicked);
        }

        if (confirmExitButton != null)
        {
            confirmExitButton.onClick.AddListener(OnConfirmExitClicked);
            AddHoverTrigger(confirmExitButton.gameObject, () => SelectExitModalOption(0));
        }

        if (cancelExitButton != null)
        {
            cancelExitButton.onClick.AddListener(OnCancelExitClicked);
            AddHoverTrigger(cancelExitButton.gameObject, () => SelectExitModalOption(1));
        }

        // Add arrow button clicks for rows 0 to 4
        HookArrowClick(masterArrowLeft, () => { PunchCurrentRowArrow(-1); AdjustSettingsValue(-1); });
        HookArrowClick(masterArrowRight, () => { PunchCurrentRowArrow(1); AdjustSettingsValue(1); });
        HookArrowClick(bgmArrowLeft, () => { PunchCurrentRowArrow(-1); AdjustSettingsValue(-1); });
        HookArrowClick(bgmArrowRight, () => { PunchCurrentRowArrow(1); AdjustSettingsValue(1); });
        HookArrowClick(sfxArrowLeft, () => { PunchCurrentRowArrow(-1); AdjustSettingsValue(-1); });
        HookArrowClick(sfxArrowRight, () => { PunchCurrentRowArrow(1); AdjustSettingsValue(1); });
        HookArrowClick(resolutionArrowLeft, () => { PunchCurrentRowArrow(-1); CycleResolution(-1); });
        HookArrowClick(resolutionArrowRight, () => { PunchCurrentRowArrow(1); CycleResolution(1); });
        HookArrowClick(displayModeArrowLeft, () => { PunchCurrentRowArrow(-1); CycleDisplayMode(-1); });
        HookArrowClick(displayModeArrowRight, () => { PunchCurrentRowArrow(1); CycleDisplayMode(1); });
    }

    private void HookArrowClick(GameObject arrowGO, Action onClick)
    {
        if (arrowGO == null) return;
        Button btn = arrowGO.GetComponent<Button>();
        if (btn == null) btn = arrowGO.AddComponent<Button>();
        btn.onClick.AddListener(() => onClick?.Invoke());
    }

    private void SetupSliderListeners()
    {
        if (masterVolumeSlider != null)
        {
            masterVolumeSlider.onValueChanged.AddListener(val =>
            {
                PlayerPrefs.SetFloat("MasterVolume", val);
                if (AudioManager.Instance != null) AudioManager.Instance.UpdateMasterVolume(val);
                UpdateVolumePercentText(masterVolumeText, val);
            });
            AddHoverTrigger(masterVolumeSlider.gameObject, () => SelectSettingsItem(0));
        }

        if (bgmVolumeSlider != null)
        {
            bgmVolumeSlider.onValueChanged.AddListener(val =>
            {
                PlayerPrefs.SetFloat("BGMVolume", val);
                if (AudioManager.Instance != null) AudioManager.Instance.UpdateBGMVolume(val);
                UpdateVolumePercentText(bgmVolumeText, val);
            });
            AddHoverTrigger(bgmVolumeSlider.gameObject, () => SelectSettingsItem(1));
        }

        if (sfxVolumeSlider != null)
        {
            sfxVolumeSlider.onValueChanged.AddListener(val =>
            {
                PlayerPrefs.SetFloat("SFXVolume", val);
                if (AudioManager.Instance != null) AudioManager.Instance.UpdateSFXVolume(val);
                UpdateVolumePercentText(sfxVolumeText, val);
            });
            AddHoverTrigger(sfxVolumeSlider.gameObject, () => SelectSettingsItem(2));
        }
    }

    private void UpdateVolumePercentText(TextMeshProUGUI label, float val)
    {
        if (label != null)
        {
            label.text = $"{Mathf.RoundToInt(val * 100f)}%";
        }
    }

    private void AddHoverTrigger(GameObject target, Action onHover)
    {
        EventTrigger trigger = target.GetComponent<EventTrigger>();
        if (trigger == null) trigger = target.AddComponent<EventTrigger>();

        EventTrigger.Entry entry = new EventTrigger.Entry();
        entry.eventID = EventTriggerType.PointerEnter;
        entry.callback.AddListener((eventData) => onHover?.Invoke());
        trigger.triggers.Add(entry);
    }

    private void InitResolutions()
    {
        availableResolutions.Clear();
        Resolution[] screenRes = Screen.resolutions;
        if (screenRes != null && screenRes.Length > 0)
        {
            foreach (var r in screenRes)
            {
                if (r.width >= 1280 && r.height >= 720)
                {
                    availableResolutions.Add(r);
                }
            }
        }

        if (availableResolutions.Count == 0)
        {
            availableResolutions.Add(new Resolution { width = 1920, height = 1080, refreshRateRatio = new RefreshRate { numerator = 144, denominator = 1 } });
            availableResolutions.Add(new Resolution { width = 1920, height = 1080, refreshRateRatio = new RefreshRate { numerator = 60, denominator = 1 } });
            availableResolutions.Add(new Resolution { width = 1600, height = 900, refreshRateRatio = new RefreshRate { numerator = 60, denominator = 1 } });
            availableResolutions.Add(new Resolution { width = 1280, height = 720, refreshRateRatio = new RefreshRate { numerator = 60, denominator = 1 } });
        }

        currentResolutionIndex = availableResolutions.Count - 1;
        for (int i = 0; i < availableResolutions.Count; i++)
        {
            if (availableResolutions[i].width == Screen.currentResolution.width &&
                availableResolutions[i].height == Screen.currentResolution.height)
            {
                currentResolutionIndex = i;
                break;
            }
        }

        UpdateResolutionText(availableResolutions[currentResolutionIndex]);

        switch (Screen.fullScreenMode)
        {
            case FullScreenMode.ExclusiveFullScreen: currentDisplayModeIndex = 1; break;
            case FullScreenMode.Windowed: currentDisplayModeIndex = 2; break;
            default: currentDisplayModeIndex = 0; break;
        }

        if (displayModeValueText != null)
        {
            displayModeValueText.text = displayModes[currentDisplayModeIndex];
        }
    }

    private void LoadPreferences()
    {
        float master = PlayerPrefs.GetFloat("MasterVolume", 1.0f);
        float bgm = PlayerPrefs.GetFloat("BGMVolume", 0.8f);
        float sfx = PlayerPrefs.GetFloat("SFXVolume", 0.8f);

        if (masterVolumeSlider != null) masterVolumeSlider.value = master;
        if (bgmVolumeSlider != null) bgmVolumeSlider.value = bgm;
        if (sfxVolumeSlider != null) sfxVolumeSlider.value = sfx;

        UpdateVolumePercentText(masterVolumeText, master);
        UpdateVolumePercentText(bgmVolumeText, bgm);
        UpdateVolumePercentText(sfxVolumeText, sfx);

        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.UpdateMasterVolume(master);
            AudioManager.Instance.UpdateBGMVolume(bgm);
            AudioManager.Instance.UpdateSFXVolume(sfx);
            AudioManager.Instance.RouteAllSceneSources();
        }

        controllerVibration = PlayerPrefs.GetInt("Controller_Vibration", 1) == 1;
        controllerSensitivity = PlayerPrefs.GetFloat("Controller_Sensitivity", 1.0f);
        controllerSwapAB = PlayerPrefs.GetInt("Controller_SwapAB", 0) == 1;
        UpdateControllerSettingsVisuals();
        UpdateControllerCalloutsVisuals();
        UpdateCategoryTabsVisuals();
    }

    private void SavePreferences()
    {
        PlayerPrefs.SetInt("Controller_Vibration", controllerVibration ? 1 : 0);
        PlayerPrefs.SetFloat("Controller_Sensitivity", controllerSensitivity);
        PlayerPrefs.SetInt("Controller_SwapAB", controllerSwapAB ? 1 : 0);
        PlayerPrefs.Save();
    }

    #endregion

    #region Procedural Audio Synthesis

    private void SetupAudio()
    {
        if (!enableProceduralSfx) return;

        audioSource = gameObject.GetComponent<AudioSource>();
        if (audioSource == null) audioSource = gameObject.AddComponent<AudioSource>();

        audioSource.playOnAwake = false;
        audioSource.spatialBlend = 0f;

        navSound = GenerateToneClip("NavSound", 950f, 0.035f, 0.22f);
        confirmSound = GenerateChimeClip("ConfirmSound", 587.33f, 880f, 0.12f, 0.40f);
        backSound = GenerateToneClip("BackSound", 420f, 0.06f, 0.30f);
        nudgeSound = GenerateToneClip("NudgeSound", 1100f, 0.025f, 0.18f);
    }

    private void PlaySound(AudioClip clip)
    {
        if (enableProceduralSfx && audioSource != null && clip != null)
        {
            audioSource.PlayOneShot(clip);
        }
    }

    private AudioClip GenerateToneClip(string name, float frequency, float duration, float volume)
    {
        int sampleRate = 44100;
        int sampleCount = Mathf.CeilToInt(sampleRate * duration);
        float[] samples = new float[sampleCount];

        for (int i = 0; i < sampleCount; i++)
        {
            float t = (float)i / sampleRate;
            float envelope = Mathf.Exp(-t * (1f / duration) * 5f);
            samples[i] = Mathf.Sin(2f * Mathf.PI * frequency * t) * envelope * volume;
        }

        AudioClip clip = AudioClip.Create(name, sampleCount, 1, sampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    private AudioClip GenerateChimeClip(string name, float freq1, float freq2, float duration, float volume)
    {
        int sampleRate = 44100;
        int sampleCount = Mathf.CeilToInt(sampleRate * duration);
        float[] samples = new float[sampleCount];

        for (int i = 0; i < sampleCount; i++)
        {
            float t = (float)i / sampleRate;
            float envelope = Mathf.Exp(-t * (1f / duration) * 4f);
            float freq = (t < duration * 0.4f) ? freq1 : freq2;
            samples[i] = Mathf.Sin(2f * Mathf.PI * freq * t) * envelope * volume;
        }

        AudioClip clip = AudioClip.Create(name, sampleCount, 1, sampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    #endregion

    #region Controller Category & Settings Implementation

    public void SwitchSettingsCategory(int index, bool playSfx = true)
    {
        currentSettingsCategory = Mathf.Clamp(index, 0, 2);
        if (playSfx) PlaySound(navSound);

        if (audioVideoContent != null)
        {
            audioVideoContent.SetActive(currentSettingsCategory == 0);
        }
        if (controllerContent != null)
        {
            controllerContent.SetActive(currentSettingsCategory == 1);
        }

        if (languageContent != null)
        {
            languageContent.SetActive(currentSettingsCategory == 2);
        }
        UpdateCategoryTabsVisuals();

        audioHeldDir = 0;
        if (currentSettingsCategory == 0)
        {
            settingsIndex = 0;
            UpdateSettingsVisuals(true);
        }
        else if (currentSettingsCategory == 1)
        {
            controllerNavRowIndex = 0;
            UpdateControllerNavVisuals();
            UpdateControllerCalloutsVisuals();
            UpdateControllerSettingsVisuals();
        }
        else if (currentSettingsCategory == 2)
        {
            languageNavIndex = LocalizationManager.Instance != null ? (int)LocalizationManager.Instance.CurrentLanguage : 0;
            UpdateLanguageSettingsVisuals();
        }
    }

    public void SetControllerMode(int modeIndex, bool playSfx = true)
    {
        controllerModeIndex = Mathf.Clamp(modeIndex, 0, 1);
        if (playSfx) PlaySound(navSound);
        UpdateControllerModeTabsVisuals();
        UpdateControllerCalloutsVisuals();
    }

    public void ToggleVibration()
    {
        controllerVibration = !controllerVibration;
        PlaySound(nudgeSound);
        UpdateControllerSettingsVisuals();
        SavePreferences();
    }

    public void AdjustSensitivity(float delta)
    {
        controllerSensitivity = Mathf.Clamp(controllerSensitivity + delta, 0.5f, 2.0f);
        PlaySound(nudgeSound);
        UpdateControllerSettingsVisuals();
        SavePreferences();
    }

    public void ToggleButtonSwap()
    {
        controllerSwapAB = !controllerSwapAB;
        PlaySound(nudgeSound);
        UpdateControllerSettingsVisuals();
        UpdateControllerCalloutsVisuals();
        SavePreferences();
    }

    public void ResetControllerDefaults()
    {
        controllerVibration = true;
        controllerSensitivity = 1.0f;
        controllerSwapAB = false;
        controllerModeIndex = 0;
        PlaySound(confirmSound);
        UpdateControllerSettingsVisuals();
        UpdateControllerCalloutsVisuals();
        UpdateControllerModeTabsVisuals();
        SavePreferences();
    }

    private void UpdateCategoryTabsVisuals()
    {
        bool isAudio = (currentSettingsCategory == 0);
        bool isCtrl  = (currentSettingsCategory == 1);
        bool isLang  = (currentSettingsCategory == 2);

        // สีเข้มคมชัดสำหรับปุ่มแท็บทั้งหมด ไม่จางเวลาไม่เลือก
        Color tabDarkColor = new Color(0.27f, 0.18f, 0.12f, 1.0f); // #452E1E ทึบ เข้ม

        if (audioVideoTabText != null)
        {
            audioVideoTabText.color = tabDarkColor;
            audioVideoTabText.fontStyle = isAudio ? FontStyles.Bold : FontStyles.Normal;
        }
        if (audioVideoTabHighlight != null) audioVideoTabHighlight.gameObject.SetActive(isAudio);

        if (controllerTabText != null)
        {
            controllerTabText.color = tabDarkColor;
            controllerTabText.fontStyle = isCtrl ? FontStyles.Bold : FontStyles.Normal;
        }
        if (controllerTabHighlight != null) controllerTabHighlight.gameObject.SetActive(isCtrl);

        if (languageTabText != null)
        {
            languageTabText.color = tabDarkColor;
            languageTabText.fontStyle = isLang ? FontStyles.Bold : FontStyles.Normal;
        }
        if (languageTabHighlight != null) languageTabHighlight.gameObject.SetActive(isLang); 
    }
    #endregion

    #region Language Selection Category Implementation

    private void UpdateLanguageSettingsInput()
    {
        // Direct language hotkeys 1, 2, 3
        if (InputSystemInput.GetKeyDown(KeyCode.Alpha1) || InputSystemInput.GetKeyDown(KeyCode.Keypad1))
        {
            SelectLanguageByIndex(0);
            return;
        }
        else if (InputSystemInput.GetKeyDown(KeyCode.Alpha2) || InputSystemInput.GetKeyDown(KeyCode.Keypad2))
        {
            SelectLanguageByIndex(1);
            return;
        }
        else if (InputSystemInput.GetKeyDown(KeyCode.Alpha3) || InputSystemInput.GetKeyDown(KeyCode.Keypad3))
        {
            SelectLanguageByIndex(2);
            return;
        }

        // Navigation Up/Down/Left/Right
        if (InputSystemInput.GetKeyDown(KeyCode.LeftArrow) ||
            InputSystemInput.GetKeyDown(KeyCode.A) ||
            InputSystemInput.DpadLeftPressedThisFrame)
        {
            if (languageNavIndex < 3)
            {
                languageNavIndex = (languageNavIndex - 1 + 3) % 3;
                PlaySound(navSound);
                UpdateLanguageSettingsVisuals();
            }
        }
        else if (InputSystemInput.GetKeyDown(KeyCode.RightArrow) ||
                 InputSystemInput.GetKeyDown(KeyCode.D) ||
                 InputSystemInput.DpadRightPressedThisFrame)
        {
            if (languageNavIndex < 3)
            {
                languageNavIndex = (languageNavIndex + 1) % 3;
                PlaySound(navSound);
                UpdateLanguageSettingsVisuals();
            }
        }
        else if (InputSystemInput.GetKeyDown(KeyCode.DownArrow) ||
                 InputSystemInput.GetKeyDown(KeyCode.S) ||
                 InputSystemInput.DpadDownPressedThisFrame)
        {
            languageNavIndex = 3; // Back button
            PlaySound(navSound);
            UpdateLanguageSettingsVisuals();
        }
        else if (InputSystemInput.GetKeyDown(KeyCode.UpArrow) ||
                 InputSystemInput.GetKeyDown(KeyCode.W) ||
                 InputSystemInput.DpadUpPressedThisFrame)
        {
            if (languageNavIndex == 3)
            {
                languageNavIndex = LocalizationManager.Instance != null ? (int)LocalizationManager.Instance.CurrentLanguage : 0;
                PlaySound(navSound);
                UpdateLanguageSettingsVisuals();
            }
        }

        // Confirm
        if (InputSystemInput.GetKeyDown(KeyCode.Return) || InputSystemInput.GetKeyDown(KeyCode.KeypadEnter) || InputSystemInput.GetKeyDown(KeyCode.Space) || InputSystemInput.GetKeyDown(KeyCode.JoystickButton0))
        {
            PunchConfirmBadge();
            if (languageNavIndex == 3)
            {
                OnSettingsBackClicked();
            }
            else
            {
                SelectLanguageByIndex(languageNavIndex);
            }
        }

        // Back
        if (InputSystemInput.GetKeyDown(KeyCode.Escape) || InputSystemInput.GetKeyDown(KeyCode.JoystickButton1))
        {
            PunchBackBadge();
            OnSettingsBackClicked();
        }
    }

    public void SetLanguageNavIndex(int index)
    {
        if (languageNavIndex != index)
        {
            languageNavIndex = index;
            PlaySound(navSound);
            UpdateLanguageSettingsVisuals();
        }
    }

    public void SelectLanguageByIndex(int langIndex)
    {
        if (LocalizationManager.Instance != null)
        {
            LocalizationManager.Instance.SetLanguage((LocalizationManager.Language)langIndex);
        }
        languageNavIndex = langIndex;
        PlaySound(confirmSound);
        UpdateLanguageSettingsVisuals();
        RefreshLocalization();
    }

    private void CacheLanguageCardScales()
    {
        if (languageCardScalesCached) return;

        if (thLanguageButton != null)
        {
            thCardBaseScale = thLanguageButton.transform.localScale;
            if (thCardBaseScale.x < 1.01f) thCardBaseScale = new Vector3(1.36f, 1.36f, 1.36f);
        }
        else
        {
            thCardBaseScale = new Vector3(1.36f, 1.36f, 1.36f);
        }

        if (enLanguageButton != null)
        {
            enCardBaseScale = enLanguageButton.transform.localScale;
            if (enCardBaseScale.x < 1.01f) enCardBaseScale = new Vector3(1.36f, 1.36f, 1.36f);
        }
        else
        {
            enCardBaseScale = new Vector3(1.36f, 1.36f, 1.36f);
        }

        if (zhLanguageButton != null)
        {
            zhCardBaseScale = zhLanguageButton.transform.localScale;
            if (zhCardBaseScale.x < 1.01f) zhCardBaseScale = new Vector3(1.36f, 1.36f, 1.36f);
        }
        else
        {
            zhCardBaseScale = new Vector3(1.36f, 1.36f, 1.36f);
        }

        languageCardScalesCached = true;
    }

    private void UpdateLanguageSettingsVisuals()
    {
        CacheLanguageCardScales();

        int currentLang = LocalizationManager.Instance != null ? (int)LocalizationManager.Instance.CurrentLanguage : 0;
        string activeBadge = LocalizationManager.Instance != null ? LocalizationManager.Instance.Get("lang_active_badge") : "● กำลังใช้งาน";
        string selectBadge = LocalizationManager.Instance != null ? LocalizationManager.Instance.Get("lang_select_badge") : "เลือกภาษานี้";

        // สีแผ่นไม้ของทุกการ์ดเหมือนกันทั้งหมด เป็นสีไม้ธรรมชาติสว่างสม่ำเสมอ ไม่มืด/ดำ แตกต่างจากเพื่อน
        Color cardWoodColor = new Color(1f, 1f, 1f, 0.95f);

        // Update TH Card
        bool isTH = (currentLang == 0);          // 0 = ภาษาไทย
        bool navTH = (languageNavIndex == 0);
        if (thLanguageStatusText != null)
        {
            thLanguageStatusText.text = isTH 
                ? $"<color=#2ECC71><b>{activeBadge}</b></color>" 
                : $"<color=#452E1E><b>{selectBadge}</b></color>";
        }
        if (thCardBorder != null)
        {
            thCardBorder.color = cardWoodColor;
        }
        if (thLanguageButton != null)
        {
            thLanguageButton.transform.localScale = thCardBaseScale * (navTH ? 1.04f : 1.0f);
        }

        // Update EN Card
        bool isEN = (currentLang == 1);          // 1 = ภาษาอังกฤษ
        bool navEN = (languageNavIndex == 1);
        if (enLanguageStatusText != null)
        {
            enLanguageStatusText.text = isEN 
                ? $"<color=#2ECC71><b>{activeBadge}</b></color>" 
                : $"<color=#452E1E><b>{selectBadge}</b></color>";
        }
        if (enCardBorder != null)
        {
            enCardBorder.color = cardWoodColor;
        }
        if (enLanguageButton != null)
        {
            enLanguageButton.transform.localScale = enCardBaseScale * (navEN ? 1.04f : 1.0f);
        }

        // Update ZH Card
        bool isZH = (currentLang == 2);          // 2 = ภาษาจีน
        bool navZH = (languageNavIndex == 2);
        if (zhLanguageStatusText != null)
        {
            zhLanguageStatusText.text = isZH 
                ? $"<color=#2ECC71><b>{activeBadge}</b></color>" 
                : $"<color=#452E1E><b>{selectBadge}</b></color>";
        }
        if (zhCardBorder != null)
        {
            zhCardBorder.color = cardWoodColor;
        }
        if (zhLanguageButton != null)
        {
            zhLanguageButton.transform.localScale = zhCardBaseScale * (navZH ? 1.04f : 1.0f);
        }
    }

    private void UpdateControllerModeTabsVisuals()
    {
        bool isGame = (controllerModeIndex == 0);
        Color tabDarkColor = new Color(0.27f, 0.18f, 0.12f, 1.0f); // #452E1E สีเข้ม คมชัด ไม่จาง

        if (gameplayModeText != null)
        {
            gameplayModeText.color = isGame ? Color.white : tabDarkColor;
            gameplayModeText.fontStyle = isGame ? FontStyles.Bold : FontStyles.Normal;
        }
        if (gameplayModeHighlight != null)
        {
            gameplayModeHighlight.gameObject.SetActive(isGame);
        }

        if (menuModeText != null)
        {
            menuModeText.color = !isGame ? Color.white : tabDarkColor;
            menuModeText.fontStyle = !isGame ? FontStyles.Bold : FontStyles.Normal;
        }
        if (menuModeHighlight != null)
        {
            menuModeHighlight.gameObject.SetActive(!isGame);
        }
    }

    private void UpdateControllerSettingsVisuals()
    {
        var L = LocalizationManager.Instance;
        if (vibrationLabelText != null && L != null) vibrationLabelText.text = L.Get("ctrl_vibration_label");
        if (sensitivityLabelText != null && L != null) sensitivityLabelText.text = L.Get("ctrl_sensitivity_label");
        if (buttonSwapLabelText != null && L != null) buttonSwapLabelText.text = L.Get("ctrl_swap_label");
        if (resetControllerDefaultsText != null && L != null) resetControllerDefaultsText.text = L.Get("ctrl_reset_btn");

        if (vibrationValueText != null)
        {
            if (LocalizationManager.Instance != null)
                vibrationValueText.text = controllerVibration
                    ? LocalizationManager.Instance.Get("ctrl_vibration_on")
                    : LocalizationManager.Instance.Get("ctrl_vibration_off");
            else
                vibrationValueText.text = controllerVibration ? "<color=#58D68D>เปิด (ON)</color>" : "<color=#E74C3C>ปิด (OFF)</color>";
        }

        if (sensitivityValueText != null)
        {
            int percent = Mathf.RoundToInt(controllerSensitivity * 100f);
            sensitivityValueText.text = $"{percent}%";
        }

        if (buttonSwapValueText != null)
        {
            if (LocalizationManager.Instance != null)
                buttonSwapValueText.text = controllerSwapAB
                    ? LocalizationManager.Instance.Get("ctrl_swap_swapped")
                    : LocalizationManager.Instance.Get("ctrl_swap_normal");
            else
                buttonSwapValueText.text = controllerSwapAB
                    ? "<color=#58D68D>B</color> ตกลง / <color=#E74C3C>A</color> ย้อนกลับ"
                    : "<color=#58D68D>A</color> ตกลง / <color=#E74C3C>B</color> ย้อนกลับ";
        }

        if (controllerConnectedStatusText != null)
        {
            bool connected = InputSystemInput.IsControllerConnected;
            string joyName = connected ? InputSystemInput.ControllerDisplayName : "XBOX WIRELESS CONTROLLER";
            string ctrlLabel = LocalizationManager.Instance != null ? LocalizationManager.Instance.Get("ctrl_connected") : "จอยที่เชื่อมต่อ";
            string ctrlReady = LocalizationManager.Instance != null ? LocalizationManager.Instance.Get("ctrl_ready") : "พร้อมใช้งาน";
            controllerConnectedStatusText.text = $"{ctrlLabel}: <color=#58A6FF>{joyName.ToUpper()}</color> ({ctrlReady})";
        }
    }

    private static string GetControllerGuideText(string key, string fallback)
    {
        string text = LocalizationManager.Instance != null
            ? LocalizationManager.Instance.Get(key)
            : fallback;
        return InputSystemInput.FormatControllerGuideText(text);
    }

    private void UpdateControllerCalloutsVisuals()
    {
        if (analogCalloutText == null && controllerContent != null)
        {
            var t = controllerContent.transform.Find("LBCallout (1)") ?? controllerContent.transform.Find("AnalogCallout");
            if (t != null) analogCalloutText = t.GetComponentInChildren<TextMeshProUGUI>();
        }
        if (controllerContent != null)
        {
            var tuningBar = controllerContent.transform.Find("TuningBar");
            if (tuningBar != null)
            {
                if (vibrationLabelText == null)
                {
                    var t = tuningBar.Find("VibLabel");
                    if (t != null) vibrationLabelText = t.GetComponent<TextMeshProUGUI>();
                }
                if (sensitivityLabelText == null)
                {
                    var t = tuningBar.Find("SensLabel");
                    if (t != null) sensitivityLabelText = t.GetComponent<TextMeshProUGUI>();
                }
                if (buttonSwapLabelText == null)
                {
                    var t = tuningBar.Find("SwapLabel");
                    if (t != null) buttonSwapLabelText = t.GetComponent<TextMeshProUGUI>();
                }
                if (resetControllerDefaultsText == null)
                {
                    var t = tuningBar.Find("ResetDefaultsButton");
                    if (t != null) resetControllerDefaultsText = t.GetComponentInChildren<TextMeshProUGUI>();
                }
            }
        }

        if (controllerModeIndex == 0) // GAMEPLAY MODE
        {
            if (analogCalloutText != null) analogCalloutText.text = GetControllerGuideText("ctrl_analog_gameplay", "<b><color=#58A6FF>Analog</color></b> ควบคุมทิศทาง");
            if (lbCalloutText != null) lbCalloutText.text = GetControllerGuideText("ctrl_lb_gameplay", "<b><color=#58A6FF>LB</color></b>  ก่อนหน้า / สลับไอเทม");
            if (ltCalloutText != null) ltCalloutText.text = GetControllerGuideText("ctrl_lt_gameplay", "<b><color=#58A6FF>LT</color></b>  เล็ง / วิ่งเร็ว / ป้องกัน");
            if (rbCalloutText != null) rbCalloutText.text = GetControllerGuideText("ctrl_rb_gameplay", "<b><color=#58A6FF>RB</color></b>  ถัดไป / แดชหลบหลีก");
            if (rtCalloutText != null) rtCalloutText.text = GetControllerGuideText("ctrl_rt_gameplay", "<b><color=#58A6FF>RT</color></b>  โจมตีหลัก / ท่าพิเศษ");
            if (viewCalloutText != null) viewCalloutText.text = GetControllerGuideText("ctrl_view_gameplay", "<b><color=#F1C40F>VIEW</color></b>  ภารกิจ & ข้อมูล");
            if (menuCalloutText != null) menuCalloutText.text = GetControllerGuideText("ctrl_menu_gameplay", "<b><color=#F1C40F>MENU</color></b>  หยุดชั่วคราว");

            if (leftStickCalloutText != null)
            {
                leftStickCalloutText.text = GetControllerGuideText("ctrl_lstick_gameplay", "<b>LEFT JOYSTICK</b>\n<color=#E0E6ED>โยก: เดิน / เคลื่อนที่\nกด L3: วิ่งสปรินต์</color>");
            }
            if (rightStickCalloutText != null)
            {
                rightStickCalloutText.text = GetControllerGuideText("ctrl_rstick_gameplay", "<b>RIGHT JOYSTICK</b>\n<color=#E0E6ED>โยก: หมุนมุมกล้องรอบตัว\nกด R3: รีเซ็ตมุมมอง / ล็อกเป้า</color>");
            }
            if (dpadCalloutText != null)
            {
                dpadCalloutText.text = GetControllerGuideText("ctrl_dpad_gameplay", "<b>DIRECTIONAL PAD</b>\n<color=#E0E6ED>[Up] ช่อง 1  [Down] ช่อง 2\n[Left] ก่อนหน้า  [Right] ถัดไป</color>");
            }
            if (abxyCalloutText != null)
            {
                string confirm = controllerSwapAB
                    ? InputSystemInput.GetControllerPromptTag(InputSystemInput.PromptAction.Back)
                    : InputSystemInput.GetControllerPromptTag(InputSystemInput.PromptAction.Confirm);
                string back = controllerSwapAB
                    ? InputSystemInput.GetControllerPromptTag(InputSystemInput.PromptAction.Confirm)
                    : InputSystemInput.GetControllerPromptTag(InputSystemInput.PromptAction.Back);
                string aDesc = controllerSwapAB
                    ? $"<color=#E74C3C>({back})</color> กลิ้งตัว / ยกเลิก (Roll)"
                    : $"<color=#58D68D>({confirm})</color> กระโดด / ตรวจสอบ (Jump)";
                string bDesc = controllerSwapAB
                    ? $"<color=#58D68D>({confirm})</color> กระโดด / ตรวจสอบ (Jump)"
                    : $"<color=#E74C3C>({back})</color> กลิ้งตัว / ยกเลิก (Roll)";
                string interact = InputSystemInput.GetControllerPromptTag(InputSystemInput.PromptAction.Interact);
                abxyCalloutText.text = $"<b>{confirm}, {back}, X, {interact}</b>\n<color=#E0E6ED>{aDesc}\n{bDesc}\n<color=#58A6FF>(X)</color> โจมตีเบา (Attack)\n<color=#F1C40F>({interact})</color> โต้ตอบ / สกิล (Interact)</color>";
            }
        }
        else // MENU MODE
        {
            if (analogCalloutText != null) analogCalloutText.text = GetControllerGuideText("ctrl_analog_menu", "<b><color=#58A6FF>Analog</color></b> เลื่อนเลือกเมนู");
            if (lbCalloutText != null) lbCalloutText.text = GetControllerGuideText("ctrl_lb_menu", "<b><color=#58A6FF>LB</color></b>  แท็บก่อนหน้า (Prev Tab)");
            if (ltCalloutText != null) ltCalloutText.text = GetControllerGuideText("ctrl_lt_menu", "<b><color=#58A6FF>LT</color></b>  เลื่อนหน้าขึ้น (Page Up)");
            if (rbCalloutText != null) rbCalloutText.text = GetControllerGuideText("ctrl_rb_menu", "<b><color=#58A6FF>RB</color></b>  แท็บถัดไป (Next Tab)");
            if (rtCalloutText != null) rtCalloutText.text = GetControllerGuideText("ctrl_rt_menu", "<b><color=#58A6FF>RT</color></b>  เลื่อนหน้าลง (Page Down)");
            if (viewCalloutText != null) viewCalloutText.text = GetControllerGuideText("ctrl_view_menu", "<b><color=#F1C40F>VIEW</color></b>  ข้อมูลเพิ่มเติม (Info)");
            if (menuCalloutText != null) menuCalloutText.text = GetControllerGuideText("ctrl_menu_menu", "<b><color=#F1C40F>MENU</color></b>  ปิดเมนู / ดำเนินการต่อ");

            if (leftStickCalloutText != null)
            {
                leftStickCalloutText.text = GetControllerGuideText("ctrl_lstick_menu", "<b>LEFT JOYSTICK</b>\n<color=#E0E6ED>โยก: เลื่อนเลือกหัวข้อเมนู\nกด L3: คำสั่งด่วน</color>");
            }
            if (rightStickCalloutText != null)
            {
                rightStickCalloutText.text = GetControllerGuideText("ctrl_rstick_menu", "<b>RIGHT JOYSTICK</b>\n<color=#E0E6ED>โยก: เลื่อนหน้าต่าง / ซูม\nกด R3: รีเซ็ตตำแหน่ง</color>");
            }
            if (dpadCalloutText != null)
            {
                dpadCalloutText.text = GetControllerGuideText("ctrl_dpad_menu", "<b>DIRECTIONAL PAD</b>\n<color=#E0E6ED>[Up] เลื่อนขึ้น  [Down] เลื่อนลง\n[Left] ปรับลด  [Right] ปรับเพิ่ม</color>");
            }
            if (abxyCalloutText != null)
            {
                string confirm = controllerSwapAB
                    ? InputSystemInput.GetControllerPromptTag(InputSystemInput.PromptAction.Back)
                    : InputSystemInput.GetControllerPromptTag(InputSystemInput.PromptAction.Confirm);
                string back = controllerSwapAB
                    ? InputSystemInput.GetControllerPromptTag(InputSystemInput.PromptAction.Confirm)
                    : InputSystemInput.GetControllerPromptTag(InputSystemInput.PromptAction.Back);
                string aDesc = controllerSwapAB
                    ? $"<color=#E74C3C>({back})</color> ย้อนกลับ / ปิด (Back)"
                    : $"<color=#58D68D>({confirm})</color> ตกลง / เลือก (Select)";
                string bDesc = controllerSwapAB
                    ? $"<color=#58D68D>({confirm})</color> ตกลง / เลือก (Select)"
                    : $"<color=#E74C3C>({back})</color> ย้อนกลับ / ปิด (Back)";
                string interact = InputSystemInput.GetControllerPromptTag(InputSystemInput.PromptAction.Interact);
                abxyCalloutText.text = $"<b>{confirm}, {back}, X, {interact}</b>\n<color=#E0E6ED>{aDesc}\n{bDesc}\n<color=#58A6FF>(X)</color> คืนค่าเดิม (Reset)\n<color=#F1C40F>({interact})</color> สลับหมวด (Toggle)</color>";
            }
        }
    }

    private void UpdateControllerNavVisuals()
    {
        // Highlight active setting in controller panel if needed
    }

    #endregion

}
