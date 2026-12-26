using UnityEngine;

namespace HollowApothecary
{
    // Independent of the room and its font, camera and materials.
    public sealed class ApothecaryStartupError77 : MonoBehaviour
    {
        private string message;

        public void Show(System.Exception error)
        {
            message = error.GetType().Name + "   " + error.Message;
            Debug.LogException(error);
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        private void OnGUI()
        {
            float width = Mathf.Min(700f, Screen.width - 30f);
            GUILayout.BeginArea(new Rect((Screen.width - width) / 2f, Mathf.Max(8f, Screen.height * .32f),
                width, Screen.height * .65f));
            GUILayout.BeginVertical(GUI.skin.box);
            GUILayout.Label("THE HOLLOW APOTHECARY   /   Startup failed");
            GUILayout.Space(10);
            GUILayout.Label(message);
            GUILayout.Space(10);
            GUILayout.Label("Please send the developer a screenshot or Player.log.");
            if (GUILayout.Button("Copy error details")) GUIUtility.systemCopyBuffer = message;
            if (GUILayout.Button("Quit")) Application.Quit();
            GUILayout.EndVertical();
            GUILayout.EndArea();
        }
    }
}
