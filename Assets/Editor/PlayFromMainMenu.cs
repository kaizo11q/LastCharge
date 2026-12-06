using UnityEditor;
using UnityEditor.SceneManagement;

/// <summary>
/// Editor only: pressing Play always starts the game from the Main Menu,
/// like the real build does, whatever scene is open in the editor.
/// </summary>
[InitializeOnLoad]
public static class PlayFromMainMenu
{
    private const string MainMenuPath = "Assets/Scenes/MainMenu.unity";

    static PlayFromMainMenu()
    {
        // Wait one editor tick so the asset database is ready
        EditorApplication.delayCall += SetStartScene;
    }

    private static void SetStartScene()
    {
        EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>(MainMenuPath);
    }
}
