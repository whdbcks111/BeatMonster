using System;
using _02.Scripts.Manager;
using _02.Scripts.Settings;
using _02.Scripts.Utils;
using UnityEngine.InputSystem;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

namespace _02.Scripts.UI
{
    [RequireComponent(typeof(UIDocument))]
    public class TitleSceneGUI : MonoBehaviour
    {
        private UIDocument _uiDocument;
        private VisualElement _root;
        private UiFeedback _ui;

        [NonSerialized] public VisualElement buttonContainer;
        [NonSerialized] public Image logo;
        
        [NonSerialized] public Button startButton;
        [NonSerialized] public Button exitButton;
        [NonSerialized] public Button levelEditorButton;
        [NonSerialized] public Button settingsButton;
        [NonSerialized] public Button calibrationButton;
        
        [SerializeField] private LoadingScreenGUI loadingScreenGUI;
        
        [Header("SFX")] 
        [SerializeField] private AudioClip buttonSoundClip;
        [SerializeField] private float buttonSoundVolume = 1f;
        
        private void OnEnable()
        {
            _uiDocument = GetComponent<UIDocument>();
            _root = _uiDocument.rootVisualElement;
            _ui = new UiFeedback(_root, buttonSoundClip, buttonSoundVolume);
            _ui.FitScreen();

            BindElements();
            RegisterEvents();
        }

        private void BindElements()
        {
            buttonContainer = _root.Q<VisualElement>("Buttons");
            logo = _root.Q<Image>("Logo");
            
            startButton = _root.Q<Button>("GameStartBtn");
            exitButton = _root.Q<Button>("ExitBtn");
            levelEditorButton = _root.Q<Button>("LevelEditorBtn");
            settingsButton = _root.Q<Button>("SettingsBtn");
            calibrationButton = _root.Q<Button>("CalibrationBtn");
        }

        public void AppearTitleUI()
        {
            buttonContainer.AddToClassList("appear");
            logo.AddToClassList("appear");
            for (var i = 0; i < buttonContainer.childCount; i++)
                _ui.Reveal(buttonContainer[i], -18, 0, .08f + i * .035f);
            _ui.Reveal(_root.Q("Copyrights"), y: 6, delay: .2f);
        }

        private void RegisterEvents()
        {
            _options = _root.Q("Options");
            _controls = new MenuControls(_options);
            settingsButton.clicked += ShowOptions;
            _root.Q<Button>("OptionsDone").clicked += CloseOptions;
            foreach (var entry in _entries)
            {
                var option = entry;
                _root.Q<Button>(option.ToString()).clicked += () =>
                {
                    GameSettings.Toggle(option);
                    RefreshOptions();
                };
            }
            _root.Q<Button>("Wired").clicked += () => SelectOutput(false);
            _root.Q<Button>("Bluetooth").clicked += () => SelectOutput(true);
            _root.Q<Button>("MeasureDelay").clicked += () => { CloseOptions(); GoToCalibrationScene(); };
            _root.Q<Button>("Earlier").clicked += () => Offset(-10);
            _root.Q<Button>("Later").clicked += () => Offset(10);
            _root.Q<Button>("Reset").clicked += () => Offset(0);
            startButton.clicked += StartGame;
            levelEditorButton.clicked += OnClickLevelEditorButton;
            exitButton.clicked += ExitGame;
            calibrationButton.clicked += GoToCalibrationScene;
            
        }

        private VisualElement _options;
        private MenuControls _controls;
        private static readonly GameOption[] _entries = { GameOption.Timing, GameOption.Motion, GameOption.Flash };

        private void SelectOutput(bool bluetooth)
        {
            GameSettings.SelectOutput(bluetooth);
            RefreshOptions();
        }

        private void Offset(int deltaMs)
        {
            GameSettings.AdjustDelay(deltaMs);
            RefreshOptions();
        }

        private void Update()
        {
            if (!_options.enabledSelf || _options.style.display != DisplayStyle.Flex) return;
            _controls.RefreshScreen();
            if (Keyboard.current?.escapeKey.wasPressedThisFrame == true)
            {
                _ui.Sound(UiSound.Back);
                CloseOptions();
            }
        }

        private void ShowOptions()
        {
            _controls.Open();
            RefreshOptions();
            _options.style.display = DisplayStyle.Flex;
            _options.SetEnabled(true);
            _ui.Reveal(_options, y: 0);
            _ui.Reveal(_options.Q(className: "preferences"), y: 24);
            buttonContainer.SetEnabled(false);
            _root.Q<Button>("Timing").Focus();
        }

        private void CloseOptions()
        {
            _controls.Save();
            _options.SetEnabled(false);
            _ui.Hide(_options);
            buttonContainer.SetEnabled(true);
            settingsButton.Focus();
        }

        private void RefreshOptions()
        {
            var settings = GameSettings.settings;
            _ui.RefreshMotion();
            foreach (var option in _entries)
                _root.Q<Button>(option.ToString()).text = GameSettings.Display(option);
            _root.Q<Button>("Wired").EnableInClassList("selected", !settings.useBluetooth);
            _root.Q<Button>("Bluetooth").EnableInClassList("selected", settings.useBluetooth);
            _root.Q<Button>("Reset").text = $"보정   {settings.OutputDelayMs:+0;-0;0} ms";
            _root.Q<Label>("DelayHint").text = settings.useBluetooth && !settings.bluetoothOffset.HasValue
                ? "박자 보정에서 블루투스 이어폰의 지연 시간을 재세요."
                : "늦으면 +를, 빠르면 -를 누르세요. 가운데 버튼은 0으로 맞춥니다.";
        }

        private void GoToCalibrationScene()
        {
            loadingScreenGUI.ShowLoadingPanel(() =>
            {
                SceneTransitionData.returnSceneName = "TitleScene";
                SceneManager.LoadScene("CalibrationScene");
            });
        }

        private void StartGame()
        {
            loadingScreenGUI.ShowLoadingPanel(() =>
            {
                if (PlayerPrefs.HasKey("BeforePlayed"))
                {
                    SceneManager.LoadScene("StageSelectScene");
                }
                else
                {
                    PlayerPrefs.SetInt("BeforePlayed", 1);
                    SceneTransitionData.returnSceneName = "StageSelectScene";
                    SceneManager.LoadScene("CalibrationScene");
                }
            });
        }

        private void ExitGame()
        {
            buttonContainer.SetEnabled(false);
            _ui.Hide(buttonContainer);
            _ui.Hide(logo);
            // 마지막 버튼에서 손을 뗀 뒤 닫기 소리가 끝날 시간을 남긴다.
            _root.schedule.Execute(Quit).StartingIn(145);
        }

        private static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        private void OnClickLevelEditorButton()
        {
            loadingScreenGUI.ShowLoadingPanel(() =>
            {
                SceneManager.LoadScene("LevelEditor");
            });
        }

        private void OnDisable()
        {
            _controls?.Dispose();
            _ui?.Dispose();
        }
    }
}
