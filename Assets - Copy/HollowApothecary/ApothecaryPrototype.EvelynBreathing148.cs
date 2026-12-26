using UnityEngine;

namespace HollowApothecary
{
    public sealed partial class ApothecaryPrototype
    {
        private AudioSource apartmentBreath148;
        private AudioSource evelynBreathActive148;
        private float nextEvelynBreath148;
        private const float BreathLevel148=.63f;

        private AudioSource CreateEvelynBreath148(Transform parent,Vector3 offset)
        {
            AudioSource source=AudioAt(parent,"Evelyn - terrified breathing",offset,true);
            source.clip=Resources.Load<AudioClip>("Story138/EvelynBreath148");
            source.spatialBlend=1f;
            source.rolloffMode=AudioRolloffMode.Logarithmic;
            source.minDistance=.85f;
            source.maxDistance=7f;
            source.loop=false;
            source.volume=0f;
            return source;
        }

        private void BeginEvelynBreathing148(AudioSource source,float startDelay)
        {
            StopEvelynBreathing148();
            if(source==null || source.clip==null)return;
            evelynBreathActive148=source;
            nextEvelynBreath148=Time.unscaledTime+startDelay;
        }

        // Real source position, no pitch shift, and occasional natural silence.
        // Do not loop a six-second recording on an obvious hard seam.
        private void TickEvelynBreathing148(float dt,bool retreat)
        {
            AudioSource source=evelynBreathActive148;
            if(source==null)return;
            if(!sound){source.Stop();return;}
            float target=retreat?0f:BreathLevel148;
            source.volume=Mathf.MoveTowards(source.volume,target,dt*(retreat?2.8f:1.75f));
            if(retreat)
            {
                if(source.volume<.005f)StopEvelynBreathing148();
                return;
            }
            if(!source.isPlaying&&Time.unscaledTime>=nextEvelynBreath148)
            {
                source.Play();
                nextEvelynBreath148=Time.unscaledTime+source.clip.length+Random.Range(.65f,1.65f);
            }
        }

        private void StopEvelynBreathing148()
        {
            if(evelynBreathActive148!=null)
            {
                evelynBreathActive148.Stop();
                evelynBreathActive148.volume=0f;
            }
            evelynBreathActive148=null;
        }
    }
}
