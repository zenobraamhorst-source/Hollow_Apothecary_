using System.Collections.Generic;
using System.IO;
using UnityEngine;
namespace HollowApothecary
{
    public sealed partial class ApothecaryPrototype
    {
        private readonly float[] levels94=new float[128];

        // Mesh data and clothing are immutable. Each instance has its own pose and face material.
        private void Bind94(Figure93 f)
        {
            Transform[] bones={f.hips,f.torso,f.head,f.arms[0],f.arms[1],f.elbows[0],f.elbows[1],
                f.thighs[0],f.thighs[1],f.shins[0],f.shins[1]};
            Evelyn96(f,bones);
        }
        private void Speak94(Figure93 f)
        {
            float power=0;
            if(sound93!=null && sound93.isPlaying)
            {
                sound93.GetOutputData(levels94,0);
                for(int i=0;i<levels94.Length;i++)power+=levels94[i]*levels94[i];
            }
            float target=Mathf.Clamp01(Mathf.Sqrt(power/levels94.Length)*12f)*100;
            f.model.SetBlendShapeWeight(0,Mathf.MoveTowards(f.model.GetBlendShapeWeight(0),target,Time.deltaTime*780));
        }
    }
}
