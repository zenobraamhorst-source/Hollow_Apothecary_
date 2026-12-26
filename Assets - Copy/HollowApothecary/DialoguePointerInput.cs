using UnityEngine.EventSystems;

namespace HollowApothecary
{
    // Keep the normal BaseInput mouse and touch implementation. Only suppress
    // named legacy navigation inputs; dialogue shortcuts are read by the game.
    public sealed class DialoguePointerInput : BaseInput
    {
        public override bool GetButtonDown(string buttonName) => false;
        public override float GetAxisRaw(string axisName) => 0f;
    }
}
