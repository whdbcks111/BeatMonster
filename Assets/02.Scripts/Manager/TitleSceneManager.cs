using _02.Scripts.UI;
using _02.Scripts.Utils;
using _02.Scripts.Settings;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

namespace _02.Scripts.Manager
{
    public class TitleSceneManager : MonoBehaviour
    {
        [SerializeField] private float offset = 0.05f;
        [SerializeField] private float bgmBpm;
        [SerializeField] private AudioSource bgmSource;
        [SerializeField] private SpriteRenderer playerDummy;
        [SerializeField] private TitleSceneGUI gui;
        [SerializeField] private LoadingScreenGUI loadingScreenGUI;

        private Vector3 _originalPlayerScale;

        private float currentBeat => (float)((AudioSettings.dspTime - _startDspTime - GameSettings.settings.OutputDelay) / 60f * bgmBpm);
        private double _startDspTime;
        
        private void Start()
        {
            StartTask().Forget();
            
            _originalPlayerScale = playerDummy.transform.localScale;
        }

        private void Update()
        {
            var scale = GameSettings.settings.reduceMotion || _startDspTime <= 0 ? 0 :
                ExtraMath.BeatPulse(currentBeat + offset);

            playerDummy.transform.localScale = _originalPlayerScale + new Vector3(-.025f, .085f, 0) * scale;
            gui.logo.style.scale = new StyleScale(Vector2.one * Mathf.Lerp(1f, 1.016f, scale));
        }

        private async UniTask StartTask()
        {
            var startTime = Time.unscaledTime;
            await UniTask.WaitUntil(() => Time.deltaTime < 0.1f || Time.unscaledTime - startTime > 5f,
                cancellationToken: destroyCancellationToken);
            await UniTask.Yield(destroyCancellationToken);
            await loadingScreenGUI.HideLoadingPanelAsync();
            gui.AppearTitleUI();
            _startDspTime = AudioSettings.dspTime + .5;
            bgmSource.PlayDelayed(0.5f);
        }
    }
}
