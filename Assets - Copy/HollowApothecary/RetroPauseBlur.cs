using UnityEngine;
namespace HollowApothecary
{
    // Built-in renderer image effect; UI is drawn afterward at full resolution.
    public sealed class RetroPauseBlur : MonoBehaviour
    {
        private void OnRenderImage(RenderTexture source, RenderTexture destination)
        {
            RenderTexture small=RenderTexture.GetTemporary(Mathf.Max(1,source.width/12),Mathf.Max(1,source.height/12),0,source.format);
            small.filterMode=FilterMode.Bilinear;
            try { Graphics.Blit(source,small); Graphics.Blit(small,destination); }
            finally { RenderTexture.ReleaseTemporary(small); }
        }
    }
}
