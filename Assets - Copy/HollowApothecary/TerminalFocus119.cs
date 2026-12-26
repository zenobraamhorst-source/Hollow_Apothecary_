using UnityEngine;

namespace HollowApothecary
{
    // Live, depth-aware focus for the physical computer. OnRenderImage is the
    // same Built-in Render Pipeline hook as RetroPauseBlur; GUI stays unblurred.
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Camera))]
    public sealed class TerminalFocus119 : MonoBehaviour
    {
        private Camera view;
        private Material focus;
        private ApothecaryPrototype owner;
        private float depth, strength;
        private bool addedDepth, attempted;

        internal bool Ready => focus != null && focus.shader != null && focus.shader.isSupported;

        internal void SetFocus(ApothecaryPrototype game, float focalDepth, float amount)
        {
            owner = game;
            depth = Mathf.Max(.045f, focalDepth);
            strength = Mathf.Clamp01(amount);
        }

        private void OnEnable()
        {
            view = GetComponent<Camera>();
            if (!attempted)
            {
                attempted = true;
                Shader shader = Resources.Load<Shader>("TerminalFocus119");
                if (shader != null && shader.isSupported && SystemInfo.SupportsRenderTextureFormat(RenderTextureFormat.Depth))
                    focus = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
                else
                    Debug.LogWarning("Terminal focus is unsupported; the wider computer view will remain usable.");
            }
            if (!Ready) return;
            addedDepth = (view.depthTextureMode & DepthTextureMode.Depth) == 0;
            view.depthTextureMode |= DepthTextureMode.Depth;
        }

        private void OnDisable()
        {
            if (view != null && addedDepth) view.depthTextureMode &= ~DepthTextureMode.Depth;
            addedDepth = false;
        }

        private void OnDestroy()
        {
            if (focus != null) Destroy(focus);
        }

        private void OnRenderImage(RenderTexture source, RenderTexture destination)
        {
            // A jumpscare, pause or transition can interrupt UpdateTerminalView.
            // Never blur those screens, even if the exit happened this frame.
            if (!Ready || owner == null || !owner.TerminalFocusActive119 || strength <= .001f)
            {
                Graphics.Blit(source, destination);
                return;
            }

            focus.SetFloat("_FocusDepth", depth);
            focus.SetFloat("_Strength", strength);
            // Approximately 12 pixels at 1080p, scaled with resolution.
            // Preserve a soft, recognisable outline for movement behind the CRT.
            focus.SetFloat("_Radius", Mathf.Clamp(source.height * .012f, 5f, 21f));
            Graphics.Blit(source, destination, focus, 0);
        }
    }
}
