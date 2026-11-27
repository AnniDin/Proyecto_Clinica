using System;
using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class InGameUIInteraction : MonoBehaviour
{
    [Header("Escenas")]

    [Space(10)]

    [SerializeField] private string previousScene;
    [SerializeField] private string currentScene;
    [SerializeField] private string nextScene;

    [Header("DialogPanel")]

    [Space(10)]

    [SerializeField] private TMP_Text dialogueText;


    [Header("RegularButtons")]

    [Space(10)]

    [SerializeField] private Button returnButton;
    [SerializeField] private Button nextButton;

    [Header("SAAC")]

    [Space(10)]
    [SerializeField] private Button btnEmotions;
    [SerializeField] private GameObject emotionMenuPanel;
    [SerializeField] private List<Button> emotions;
    [SerializeField] private EmotionReactionManager reactionManager;
    [SerializeField] private GameObject breathingCanvas;

    [Header("Scene time")]

    [Space(10)]

    [SerializeField] private float sceneTime;
    [SerializeField] private TextMeshProUGUI timerText;

    [Header("ExitToMainMenuButton")]

    [Space(10)]

    [SerializeField] private Button exitToMainButton;

    [Header("Camera Input Button")]

    [Space(10)]

    [SerializeField] private Image cameraInputImage;
    [SerializeField] private Sprite touchModeSprite;
    [SerializeField] private Sprite gyroModeSprite;
    [SerializeField] private Button cameraInputButton;

    private float timer;
    private bool timerActive = false;


    private void Start()
    {
        BrightnessOverlay.Instance.FadeFromBlack(1f);

        SubscribeListeners();

        if (currentScene == "WaitingRoom")
        {
            sceneTime = SettingsManager.Instance.GetSceneDuration();
            timer = sceneTime;
            timerActive = true;
        }
        else if (currentScene == "Consultation")
        {
            AudioManager.Instance?.SetClinicalAmbientVolume();
            //timerActive = false;
        }
        else
        {
            timer = sceneTime;
            timerActive = true;
        }
    }

    private void Update()
    {
        if (!timerActive) return;

        timer -= Time.deltaTime;
        timer = Mathf.Max(0f, timer);

        timerText.text = TimeSpan.FromSeconds(timer).ToString(@"mm\:ss");

        if (timer <= 0f)
        {
            timer = 0f;
            timerActive = false;

            if (currentScene != "Consultation")
            {
                OnNextButton();
            }
        }
    }

    private void SubscribeListeners()
    {
        returnButton.onClick.AddListener(OnReturnButton);
        nextButton.onClick.AddListener(OnNextButton);

        foreach (Button emotionButton in emotions)
        {
            Button currentButton = emotionButton;
            emotionButton.onClick.AddListener(() => OnEmotionButton(currentButton));
        }
        btnEmotions.onClick.AddListener(OnEmotionsMenuButton);
        exitToMainButton.onClick.AddListener(OnExitToMainButton);
        cameraInputButton.onClick.AddListener(OnCameraInputButton);
    }

    private void OnEnable()
    {
        SettingsManager.OnFontSizeChanged += UpdateFontSize;
        UpdateFontSize(SettingsManager.Instance.CurrentSettings.dialogFontSize);
        SettingsManager.OnControlModeChanged += UpdateCameraInputImage;
        UpdateCameraInputImage(SettingsManager.Instance.CurrentSettings.controlMode);
    }

    private void OnDisable()
    {
        SettingsManager.OnFontSizeChanged -= UpdateFontSize;
        SettingsManager.OnControlModeChanged -= UpdateCameraInputImage;
    }

    private void UpdateFontSize(float value)
    {
        if (dialogueText != null)
        {
            dialogueText.fontSize = value;
        }
    }

    //A partir de aqui comienzan las interacciones de los botones de la funcion SuscribeListeners

    private void OnReturnButton()
    {
        SceneManager.LoadScene(previousScene);
    }

    public void OnNextButton()
    {
        timerActive = false;

        string destinationScene = nextScene;

        if (nextScene == "WaitingRoom")
        {
            string scenarioStyle = SettingsManager.Instance.CurrentSettings.ScenarioStyle;

            if (scenarioStyle == "Infantil")
            {
                destinationScene = "WaitingRoom_Infantil";
            }
            else if (scenarioStyle == "Juvenil")
            {
                destinationScene = "WaitingRoom_Juvenil";
            }
            else
            {
                Debug.LogError("ScenarioStyle no válido: " + scenarioStyle);
                return;
            }
        }

        if (destinationScene == "MainMenu")
        {
            AudioManager.Instance?.SetNormalAmbientVolume();
            MetricsManager.Instance.EndGameSession(completed: true);
        }

        Debug.Log("Cargando escena: " + destinationScene);

        BrightnessOverlay.Instance.FadeToBlack(1f, () =>
        {
            SceneManager.LoadScene(destinationScene);
        });
    }

    private void OnEmotionButton(Button currentButton)
    {
        EmotionType currentEmotion = currentButton.GetComponent<EmotionButtonUI>().GetEmotion();


        reactionManager.ShowReactions(currentButton.image.sprite);
        emotionMenuPanel.SetActive(false);

        print("guardando " + "El usuario se siente " + currentEmotion.ToString());
        if(MetricsManager.Instance != null)
        {
            MetricsManager.Instance.RegisterEvent("El usuario se siente " + currentEmotion.ToString());
        }

        if (currentEmotion == EmotionType.Nervioso ||
    currentEmotion == EmotionType.Enfadado ||
    currentEmotion == EmotionType.Miedo)
        {
            Debug.Log("Mostrando canvas de respiración");
            breathingCanvas.SetActive(true);

            CanvasGroup canvasGroup = breathingCanvas.GetComponent<CanvasGroup>();

            if (canvasGroup != null)
            {
                canvasGroup.alpha = 1f;
                canvasGroup.interactable = true;
                canvasGroup.blocksRaycasts = true;
            }
        }

    }
    private void OnEmotionsMenuButton()
    {
        emotionMenuPanel.SetActive(!emotionMenuPanel.activeSelf);
    }
    private void OnExitToMainButton()
    {
        AudioManager.Instance?.SetNormalAmbientVolume();
        MetricsManager.Instance.EndGameSession(completed: false, currentScene);
        SceneManager.LoadScene("MainMenu");
    }
    private void OnCameraInputButton()
    {
        SettingsManager.Instance.ToggleControlMode();
    }

    private void UpdateCameraInputImage(int mode)
    {
        cameraInputImage.sprite = mode == 0 ? touchModeSprite : gyroModeSprite;
    }

    public void StartConsultationTimer(float duration)
    {
        timer = duration;
        timerActive = true;
        timerText.enabled = true;

        timerText.text = TimeSpan.FromSeconds(timer).ToString(@"mm\:ss");
    }
}
