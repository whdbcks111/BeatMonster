namespace _02.Scripts.Utils
{
    public static class SceneTransitionData
    {
        public static Manager.Level levelData = null;
        public static int currentWorldIndex = 0;
        public static int currentStageIndex = 0;
        public static string returnSceneName = null;
        public static bool testingLevel;
        public static Manager.Level editorReturnLevel;
        public static Manager.ChartDocument editorDocument;
        public static float editorReturnBeat;
        public static float editorLeftBeat;
        public static float previewStartBeat;
    }
}
