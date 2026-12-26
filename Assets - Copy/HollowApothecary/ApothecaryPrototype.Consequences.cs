using UnityEngine;

namespace HollowApothecary
{
    public sealed partial class ApothecaryPrototype
    {
        private AudioSource reactionVoice, fromAnnex;
        private float reactionUntil, echoAt, brokenLightUntil;
        private float DepartureHold => Time.time < reactionUntil ? 1f - Mathf.InverseLerp(reactionUntil - 1.1f, reactionUntil, Time.time) : 0;

        private void BuildReactionAudio()
        {
            reactionVoice = AudioAt(room.transform, "Breath at the counter", VisitorAtDesk + Vector3.up * 1.50f, true);
            reactionVoice.minDistance = 1.8f;
            fromAnnex = AudioAt(room.transform, "Knocks from inside the stockroom", StockroomSound, true);
            fromAnnex.minDistance = 2.65f;
            fromAnnex.maxDistance = 16f;
        }

        private void ResetDecisionEffects()
        {
            reactionUntil = echoAt = brokenLightUntil = -1f;
            reactionVoice.Stop();
            fromAnnex.Stop();
        }

        private void ReactToDecision()
        {
            DecisionReaction result = shift.Reaction;
            if (result == DecisionReaction.None || result == DecisionReaction.SuppliedIntruder) return;
            float now = Time.time;
            reactionUntil = now + .65f;
            reactionVoice.pitch = result == DecisionReaction.RefusedHuman ? .84f : 1.13f;
            reactionVoice.transform.position = head.position + Vector3.down * .07f;
            reactionVoice.PlayOneShot(breathSting, .27f);
            if (result != DecisionReaction.RefusedHuman)
                lightDipStarted = now + .09f;
            echoAt = now + (result == DecisionReaction.RefusedHuman ? 1.10f : 1.43f);
        }

        private void UpdateDecisionEffects()
        {
            if (echoAt < 0 || Time.time < echoAt) return;
            echoAt = -1f;
            fromAnnex.pitch = stockroomDoorOpen ? .89f : .73f;
            fromAnnex.PlayOneShot(woodImpact, stockroomDoorOpen ? .36f : .44f);
        }

        private void BreakCustomerLight()
        {
            brokenLightUntil = Time.time + 12f + shift.Pressure * 2f;
            lightDipStarted = Time.time + .08f;
        }

        private float CustomerLightPower(float now, float flicker)
        {
            float settled = Mathf.Lerp(1f, .72f, shift.Pressure / 5f);
            if (now < brokenLightUntil)
            {
                float fault = Mathf.PerlinNoise(now * 4f, 2.16f);
                return settled * (fault < .55f ? .10f : .37f + fault * .43f);
            }
            if (DepartureHold > 0) return settled * (.56f + .40f * flicker);
            return settled;
        }
    }
}
