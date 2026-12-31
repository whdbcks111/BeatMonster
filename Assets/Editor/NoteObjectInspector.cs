using _02.Scripts.Level.Note;
using UnityEditor;

namespace Editor
{
    [CustomEditor(typeof(NoteObject))]
    public class NoteObjectInspector : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();

            var noteObject = (NoteObject)target;
            
            EditorGUILayout.LabelField("기본 입력", noteObject.hitType.ToString());
            EditorGUILayout.HelpBox("판정 박과 비행 시간은 레벨 에디터에서 노트별로 설정합니다.", MessageType.Info);
        }
    }
}
