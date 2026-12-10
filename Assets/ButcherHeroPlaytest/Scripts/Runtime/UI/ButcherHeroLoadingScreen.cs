using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;

namespace ButcherHero.Playtest.UI
{
    /// <summary>
    /// Màn hình Loading & màn chờ "Tap to continue" cho Butchero.
    /// Giữ nguyên background Key Art và logo "Butchero", chỉ chuyển vùng thanh tiến trình
    /// sang nút "Tap to continue" khi tải bất đồng bộ hoàn tất.
    /// </summary>
    public class ButcherHeroLoadingScreen : MonoBehaviour
    {
        public static class Palette
        {
            public static readonly Color SkyBackdrop = new Color32(5, 19, 27, 255);
            public static readonly Color TitleTopGold = new Color32(255, 249, 174, 255);
            public static readonly Color TitleBottomAmber = new Color32(255, 128, 18, 255);
            public static readonly Color TitleMidBronze = new Color32(110, 42, 10, 255);
            public static readonly Color TitleExtrudeInk = new Color32(20, 6, 2, 255);
            public static readonly Color WarmLabelWhite = new Color32(255, 246, 214, 255);
            public static readonly Color ButtonNormal = Color.white;
            public static readonly Color ButtonHighlighted = new Color32(255, 253, 224, 255);
            public static readonly Color ButtonPressed = new Color32(198, 232, 192, 255);
            public static readonly Color ButtonDisabled = new Color32(145, 160, 148, 255);
        }

        [Header("Navigation")]
        [SerializeField] private string targetSceneName = "ButcherHero3D";
        [SerializeField] private float minLoadingDuration = 1.75f;
        [SerializeField] private bool autoStartLoading = true;

        [Header("Background (Multi-Orientation Key Art)")]
        [SerializeField] private UnityEngine.UI.Image backgroundImage;
        [SerializeField] private UnityEngine.UI.AspectRatioFitter backgroundAspectFitter;
        [SerializeField] private Sprite squareKeyArtSprite;
        [SerializeField] private Sprite wideKeyArtSprite;

        [Header("Header Logo ('Butchero')")]
        [SerializeField] private RectTransform headerGroupRect;
        [SerializeField] private RectTransform titleGlowRect;
        [SerializeField] private TextMeshProUGUI titleExtrudeText;
        [SerializeField] private TextMeshProUGUI titleMidExtrudeText;
        [SerializeField] private TextMeshProUGUI titleMainText;

        [Header("Bottom Dock (Loading Bar -> Tap to Continue)")]
        [SerializeField] private RectTransform bottomDockRect;
        [SerializeField] private CanvasGroup loadingBarGroup;
        [SerializeField] private RectTransform barFillRect;
        [SerializeField] private TextMeshProUGUI loadingStatusText;
        [SerializeField] private CanvasGroup continueButtonGroup;
        [SerializeField] private UnityEngine.UI.Button tapToContinueButton;
        [SerializeField] private RectTransform tapToContinueButtonRect;
        [SerializeField] private TextMeshProUGUI tapToContinueLabel;

        [Header("Audio & Events (Optional Hooks)")]
        [SerializeField] private AudioSource sfxSource;
        [SerializeField] private AudioClip continueClickSfx;
        public UnityEvent onReadyToContinue = new UnityEvent();
        public UnityEvent onContinueClicked = new UnityEvent();

        private AsyncOperation _asyncLoad;
        private Coroutine _loadRoutine;
        private Coroutine _transitionRoutine;
        private RectTransform _rootCanvasRect;
        private bool _isWaitingForTap;
        private bool _isContinuing;
        private bool _isPressed;
        private float _currentProgress;
        private float _baseHeaderY = -88f;
        private int _lastCanvasW = -1;
        private int _lastCanvasH = -1;

        public bool IsWaitingForTap => _isWaitingForTap;
        public float CurrentProgress => _currentProgress;

        private void Awake()
        {
            _rootCanvasRect = GetComponent<RectTransform>();
            if (sfxSource == null) sfxSource = GetComponent<AudioSource>();

            if (tapToContinueButton != null)
            {
                tapToContinueButton.onClick.RemoveListener(TriggerContinue);
                tapToContinueButton.onClick.AddListener(TriggerContinue);

                var colors = tapToContinueButton.colors;
                colors.normalColor = Palette.ButtonNormal;
                colors.highlightedColor = Palette.ButtonHighlighted;
                colors.selectedColor = Palette.ButtonHighlighted;
                colors.pressedColor = Palette.ButtonPressed;
                colors.disabledColor = Palette.ButtonDisabled;
                colors.fadeDuration = 0.12f;
                tapToContinueButton.colors = colors;

                AttachPressFeedback(tapToContinueButton.gameObject);
            }

            ApplyTitleStyling();
            ApplyResponsiveLayout(true);
        }

        private void Start()
        {
            if (autoStartLoading)
            {
                SetLoadingState(0f);
                _loadRoutine = StartCoroutine(RunAsyncLoading());
            }
        }

        private void OnRectTransformDimensionsChange()
        {
            ApplyResponsiveLayout(false);
        }

        private void Update()
        {
            ApplyResponsiveLayout(false);

            // Chuyển động nổi nhẹ nhàng cho cụm tiêu đề "Butchero"
            if (headerGroupRect != null)
            {
                float bob = Mathf.Sin(Time.unscaledTime * 2.1f) * 3.5f;
                headerGroupRect.anchoredPosition = new Vector2(0f, _baseHeaderY + bob);
            }

            // Hiệu ứng nhịp thở nhẹ nhàng cho nút "Tap to continue" khi đang ở màn chờ
            if (_isWaitingForTap && !_isContinuing && tapToContinueButtonRect != null)
            {
                float targetBase = _isPressed ? 0.94f : 1f + Mathf.Sin(Time.unscaledTime * 3.4f) * 0.028f;
                Vector3 targetScale = new Vector3(targetBase, targetBase, 1f);
                tapToContinueButtonRect.localScale = Vector3.Lerp(
                    tapToContinueButtonRect.localScale,
                    targetScale,
                    Mathf.Clamp01(Time.unscaledDeltaTime * 14f));
            }
        }

        /// <summary>Chuyển ngay sang trạng thái đang Loading ở mức tiến trình [0..1] (dùng cho gameplay & kiểm thử).</summary>
        public void SetLoadingState(float normalizedProgress)
        {
            if (_transitionRoutine != null)
            {
                StopCoroutine(_transitionRoutine);
                _transitionRoutine = null;
            }

            _isWaitingForTap = false;
            _isContinuing = false;
            UpdateProgressVisual(normalizedProgress);

            if (loadingBarGroup != null)
            {
                loadingBarGroup.gameObject.SetActive(true);
                loadingBarGroup.alpha = 1f;
                loadingBarGroup.interactable = false;
                loadingBarGroup.blocksRaycasts = false;
                loadingBarGroup.transform.localScale = Vector3.one;
            }

            if (continueButtonGroup != null)
            {
                continueButtonGroup.alpha = 0f;
                continueButtonGroup.interactable = false;
                continueButtonGroup.blocksRaycasts = false;
                continueButtonGroup.gameObject.SetActive(false);
            }
        }

        /// <summary>Chuyển ngay sang trạng thái màn chờ "Tap to continue", giữ nguyên hoàn toàn Background & Logo.</summary>
        public void SetWaitingToContinueState()
        {
            if (_loadRoutine != null)
            {
                StopCoroutine(_loadRoutine);
                _loadRoutine = null;
            }
            if (_transitionRoutine != null)
            {
                StopCoroutine(_transitionRoutine);
                _transitionRoutine = null;
            }

            UpdateProgressVisual(1f);
            _isWaitingForTap = true;
            _isContinuing = false;

            if (loadingBarGroup != null)
            {
                loadingBarGroup.alpha = 0f;
                loadingBarGroup.interactable = false;
                loadingBarGroup.blocksRaycasts = false;
                loadingBarGroup.gameObject.SetActive(false);
            }

            if (continueButtonGroup != null)
            {
                continueButtonGroup.gameObject.SetActive(true);
                continueButtonGroup.alpha = 1f;
                continueButtonGroup.interactable = true;
                continueButtonGroup.blocksRaycasts = true;
            }

            if (tapToContinueButtonRect != null)
                tapToContinueButtonRect.localScale = Vector3.one;

            if (tapToContinueButton != null && EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(tapToContinueButton.gameObject);

            onReadyToContinue?.Invoke();
        }

        /// <summary>Xử lý khi người chơi chạm nút "Tap to continue".</summary>
        public void TriggerContinue()
        {
            if (!_isWaitingForTap || _isContinuing) return;
            _isContinuing = true;

            if (sfxSource != null && continueClickSfx != null)
                sfxSource.PlayOneShot(continueClickSfx);

            onContinueClicked?.Invoke();

            if (tapToContinueButton != null)
                tapToContinueButton.interactable = false;

            if (_asyncLoad != null)
            {
                _asyncLoad.allowSceneActivation = true;
            }
            else if (!string.IsNullOrEmpty(targetSceneName) && Application.CanStreamedLevelBeLoaded(targetSceneName))
            {
                SceneManager.LoadScene(targetSceneName);
            }
        }

        private IEnumerator RunAsyncLoading()
        {
            if (!string.IsNullOrEmpty(targetSceneName) && Application.CanStreamedLevelBeLoaded(targetSceneName))
            {
                _asyncLoad = SceneManager.LoadSceneAsync(targetSceneName);
                if (_asyncLoad != null)
                    _asyncLoad.allowSceneActivation = false;
            }

            float elapsed = 0f;
            float duration = Mathf.Max(0.35f, minLoadingDuration);
            while (true)
            {
                elapsed += Time.unscaledDeltaTime;
                float timeFactor = Mathf.Clamp01(elapsed / duration);
                // Ease-out nhẹ để thanh chạy mượt tự nhiên
                float smoothTime = 1f - Mathf.Pow(1f - timeFactor, 2.2f);
                float sceneProgress = _asyncLoad != null ? Mathf.Clamp01(_asyncLoad.progress / 0.9f) : 1f;
                float target = Mathf.Min(smoothTime, sceneProgress);

                UpdateProgressVisual(Mathf.MoveTowards(_currentProgress, target, Time.unscaledDeltaTime * 1.8f));

                bool sceneReady = _asyncLoad == null || _asyncLoad.progress >= 0.9f;
                if (sceneReady && timeFactor >= 1f && _currentProgress >= 0.995f)
                    break;

                yield return null;
            }

            UpdateProgressVisual(1f);
            yield return new WaitForSecondsRealtime(0.12f);
            _loadRoutine = null;
            _transitionRoutine = StartCoroutine(AnimateBarToContinueButton());
        }

        private IEnumerator AnimateBarToContinueButton()
        {
            // Pha 1: Thu gọn mượt thanh loading (không đụng tới Background hay Header)
            if (loadingBarGroup != null)
            {
                float t = 0f;
                const float fadeOutDur = 0.18f;
                while (t < fadeOutDur)
                {
                    t += Time.unscaledDeltaTime;
                    float k = Mathf.Clamp01(t / fadeOutDur);
                    loadingBarGroup.alpha = 1f - k;
                    float s = Mathf.Lerp(1f, 0.92f, k);
                    loadingBarGroup.transform.localScale = new Vector3(s, s, 1f);
                    yield return null;
                }
                loadingBarGroup.alpha = 0f;
                loadingBarGroup.gameObject.SetActive(false);
            }

            // Pha 2: Bật nút "Tap to continue" với độ nảy cartoon (pop-in overshoot)
            _isWaitingForTap = true;
            if (continueButtonGroup != null)
            {
                continueButtonGroup.gameObject.SetActive(true);
                continueButtonGroup.interactable = true;
                continueButtonGroup.blocksRaycasts = true;
                continueButtonGroup.alpha = 0f;

                float t = 0f;
                const float popInDur = 0.24f;
                while (t < popInDur)
                {
                    t += Time.unscaledDeltaTime;
                    float k = Mathf.Clamp01(t / popInDur);
                    continueButtonGroup.alpha = Mathf.Clamp01(k * 1.6f);
                    // Back-out overshoot curve: 0.78 -> 1.07 -> 1.0
                    float overshoot = 1f + 2.5f * Mathf.Pow(k - 1f, 3f) + 1.5f * Mathf.Pow(k - 1f, 2f);
                    float s = Mathf.LerpUnclamped(0.78f, 1f, overshoot);
                    if (tapToContinueButtonRect != null)
                        tapToContinueButtonRect.localScale = new Vector3(s, s, 1f);
                    yield return null;
                }
                continueButtonGroup.alpha = 1f;
                if (tapToContinueButtonRect != null)
                    tapToContinueButtonRect.localScale = Vector3.one;
            }

            if (tapToContinueButton != null && EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(tapToContinueButton.gameObject);

            onReadyToContinue?.Invoke();
            _transitionRoutine = null;
        }

        private void UpdateProgressVisual(float normalizedProgress)
        {
            _currentProgress = Mathf.Clamp01(normalizedProgress);
            if (barFillRect != null)
            {
                // Giữ tối thiểu 8% chiều ngang khi > 0 để hai đầu bo tròn 9-slice của viên thuốc luôn đẹp
                float visualFill = _currentProgress <= 0.001f ? 0f : Mathf.Lerp(0.08f, 1f, _currentProgress);
                barFillRect.gameObject.SetActive(visualFill > 0f);
                barFillRect.anchorMin = Vector2.zero;
                barFillRect.anchorMax = new Vector2(visualFill, 1f);
                barFillRect.offsetMin = Vector2.zero;
                barFillRect.offsetMax = Vector2.zero;
            }

            if (loadingStatusText != null)
            {
                int pct = Mathf.RoundToInt(_currentProgress * 100f);
                loadingStatusText.richText = true;
                loadingStatusText.text = $"Loading... <color=#FFE36E>{pct}%</color>";
            }
        }

        private void ApplyTitleStyling()
        {
            if (titleMainText != null)
            {
                titleMainText.enableVertexGradient = true;
                titleMainText.colorGradient = new VertexGradient(
                    Palette.TitleTopGold,
                    Palette.TitleTopGold,
                    Palette.TitleBottomAmber,
                    Palette.TitleBottomAmber);
                titleMainText.color = Color.white;
            }

            if (titleMidExtrudeText != null)
            {
                titleMidExtrudeText.enableVertexGradient = false;
                titleMidExtrudeText.color = Palette.TitleMidBronze;
            }

            if (titleExtrudeText != null)
            {
                titleExtrudeText.enableVertexGradient = false;
                titleExtrudeText.color = Palette.TitleExtrudeInk;
            }
        }

        public void ApplyResponsiveLayout(bool force)
        {
            if (_rootCanvasRect == null) _rootCanvasRect = GetComponent<RectTransform>();
            float cw = _rootCanvasRect != null && _rootCanvasRect.rect.width > 1f ? _rootCanvasRect.rect.width : Screen.width;
            float ch = _rootCanvasRect != null && _rootCanvasRect.rect.height > 1f ? _rootCanvasRect.rect.height : Screen.height;
            int iw = Mathf.Max(1, Mathf.RoundToInt(cw));
            int ih = Mathf.Max(1, Mathf.RoundToInt(ch));
            if (!force && iw == _lastCanvasW && ih == _lastCanvasH) return;
            _lastCanvasW = iw;
            _lastCanvasH = ih;

            bool isLandscape = cw > ch * 1.08f;

            // Chọn Key Art khớp tỉ lệ màn hình (16:9 cho ngang, 1:1 cho dọc/vuông) để không méo và luôn giữ nhân vật ở tâm
            if (backgroundImage != null)
            {
                Sprite chosen = isLandscape && wideKeyArtSprite != null ? wideKeyArtSprite : squareKeyArtSprite;
                if (chosen == null) chosen = wideKeyArtSprite;
                if (chosen != null)
                {
                    backgroundImage.sprite = chosen;
                    if (backgroundAspectFitter != null && chosen.rect.height > 0f)
                    {
                        backgroundAspectFitter.aspectMode = UnityEngine.UI.AspectRatioFitter.AspectMode.EnvelopeParent;
                        backgroundAspectFitter.aspectRatio = chosen.rect.width / chosen.rect.height;
                    }
                }
            }

            // Căn chỉnh vùng Title "Butchero" trên đỉnh màn hình nằm gọn trong bầu trời tối phía trên đầu nhân vật (tránh tai thỏ mobile)
            _baseHeaderY = isLandscape ? -16f : -88f;
            if (headerGroupRect != null)
            {
                headerGroupRect.anchoredPosition = new Vector2(0f, _baseHeaderY);
                headerGroupRect.sizeDelta = new Vector2(isLandscape ? 940f : 1020f, isLandscape ? 200f : 260f);
            }

            if (titleGlowRect != null)
                titleGlowRect.sizeDelta = new Vector2(isLandscape ? 940f : 1040f, isLandscape ? 235f : 295f);

            float titleSize = isLandscape ? 116f : 154f;
            if (titleMainText != null) titleMainText.fontSize = titleSize;
            if (titleMidExtrudeText != null)
            {
                titleMidExtrudeText.fontSize = titleSize;
                titleMidExtrudeText.rectTransform.anchoredPosition = new Vector2(0f, isLandscape ? -6f : -8f);
            }
            if (titleExtrudeText != null)
            {
                titleExtrudeText.fontSize = titleSize;
                titleExtrudeText.rectTransform.anchoredPosition = new Vector2(0f, isLandscape ? -12f : -16f);
            }

            // Căn chỉnh vùng Bottom Dock nằm gọn dưới chân nhân vật trên nền đường đá tối
            if (bottomDockRect != null)
            {
                bottomDockRect.anchoredPosition = new Vector2(0f, isLandscape ? 28f : 96f);
                bottomDockRect.sizeDelta = new Vector2(isLandscape ? 700f : 860f, isLandscape ? 144f : 170f);
            }

            if (tapToContinueButtonRect != null)
                tapToContinueButtonRect.sizeDelta = new Vector2(isLandscape ? 540f : 650f, isLandscape ? 114f : 134f);

            if (tapToContinueLabel != null)
                tapToContinueLabel.fontSize = isLandscape ? 45f : 52f;

            if (loadingStatusText != null)
                loadingStatusText.fontSize = isLandscape ? 32f : 38f;
        }

        private void AttachPressFeedback(GameObject target)
        {
            var trigger = target.GetComponent<EventTrigger>();
            if (trigger == null) trigger = target.AddComponent<EventTrigger>();
            trigger.triggers.Clear();

            var down = new EventTrigger.Entry { eventID = EventTriggerType.PointerDown };
            down.callback.AddListener(_ => _isPressed = true);
            trigger.triggers.Add(down);

            var up = new EventTrigger.Entry { eventID = EventTriggerType.PointerUp };
            up.callback.AddListener(_ => _isPressed = false);
            trigger.triggers.Add(up);

            var exit = new EventTrigger.Entry { eventID = EventTriggerType.PointerExit };
            exit.callback.AddListener(_ => _isPressed = false);
            trigger.triggers.Add(exit);
        }
    }
}
