using _02.Scripts.UI;
using UnityEngine;
using UnityEngine.InputSystem;

namespace _02.Scripts.Input
{
    [RequireComponent(typeof(PlayerInput))]
    public sealed class LevelEditorInputBindings : MonoBehaviour
    {
        [SerializeField] private LevelEditorGUI editor;

        private void Start()
        {
            // 조합 키와 일반 키가 겹쳐도 프레임에 한 명령만 보낸다. 휠은 타임라인 영역이 받는다.
            var input = GetComponent<PlayerInput>();
            input.currentActionMap?.Disable();
        }

        private void Update()
        {
            var keyboard = Keyboard.current;
            if (editor && keyboard != null) editor.HandleKeyboard(keyboard);
        }
    }
}
