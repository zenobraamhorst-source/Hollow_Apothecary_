using UnityEngine;

namespace HollowApothecary
{
    // Single full-screen pass on the gameplay camera; no changes to world lights,
    // menu UI, portrait camera or render textures used for hand inspection.
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Camera))]
    public sealed class HorrorGrade144 : MonoBehaviour
    {
        private Material grade;

        private void OnEnable()
        {
            Shader shader = Resources.Load<Shader>("HorrorGrade144");
            if (shader != null && shader.isSupported && grade == null)
                grade = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
        }

        private void OnRenderImage(RenderTexture source, RenderTexture destination)
        {
            if (grade == null || !grade.shader.isSupported)
            {
                Graphics.Blit(source, destination);
                return;
            }
            Graphics.Blit(source, destination, grade, 0);
        }

        private void OnDestroy()
        {
            if (grade != null) Destroy(grade);
        }
    }
}
