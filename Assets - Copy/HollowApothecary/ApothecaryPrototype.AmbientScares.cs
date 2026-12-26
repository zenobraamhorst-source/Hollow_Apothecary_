using UnityEngine;

namespace HollowApothecary
{
    public sealed partial class ApothecaryPrototype
    {
        private enum QuietScare
        {
            PrematureAnswer, BreathAfterSilence, StockroomBell, CounterShape, HatchHand,
            HearingEcho, ExtraFootstep, StockroomShadow, AlleyStarter,
            EyesAtWindow, EyesAtStreetWindow, EyesByGutter, EyesInTrees, EyesBehindGenerator, EyesBehindVisitor
        }
        private int quietScaresThisShift;
        private float quietScareAfter;
        private float behindDoorSince;
        private Visit lastScareVisit, unaskedCardVisit;
        private bool cardAppearsOnReturn;

        private bool UnaskedCardForCurrentVisit => unaskedCardVisit != null && unaskedCardVisit == visibleVisitor;

        private void ResetAmbientScares()
        {
            quietScaresThisShift = 0;
            quietScareAfter = Time.time + Random.Range(8f, 19f);
            behindDoorSince = -1f;
            lastScareVisit = unaskedCardVisit = null;
            cardAppearsOnReturn = false;
        }

        private bool ScareAvailable(QuietScare scare, float now)
        {
            return VisitorReachable && quietScaresThisShift < 2 && now >= quietScareAfter &&
                !playedScares.Contains(scare) && shift.Current != lastScareVisit &&
                !SafeScareInProgress && !HorrorSceneInProgress && !MainsOff &&
                !counterGlimpseActive && !hatchScareActive;
        }

        private bool TryTakeScare(QuietScare scare, float now)
        {
            if (!ScareAvailable(scare, now)) return false;
            playedScares.Add(scare);
            quietScaresThisShift++;
            quietScareAfter = now + Random.Range(18f, 30f);
            tryScareAt = Mathf.Max(tryScareAt, now + 11f);
            lastScareVisit = shift.Current;
            return true;
        }

        private void UpdateStockroomScare()
        {
            if (!InStockroom)
                behindDoorSince = -1f;
            else if (behindDoorSince < 0)
                behindDoorSince = Time.time;

            if (cardAppearsOnReturn)
            {
                if (!VisitorReachable || !UnaskedCardForCurrentVisit)
                {
                    cardAppearsOnReturn = false;
                    unaskedCardVisit = null;
                }
                else if (!InStockroom && controller.transform.position.z > StockroomFront + .4f)
                {
                    cardAppearsOnReturn = false;
                    if (visitCard == null) PresentVisitCard(shift.Current, true);
                    else if (!holdingCard) SetCardOnCounter();
                }
                return;
            }
            if (!InStockroom || Time.time < behindDoorSince + 1.65f || !VisitorReachable || holdingCard ||
                (shift.Stage > 0 && shift.Completed >= 3 && shift.Current.Kind == VisitorKind.Demon)) return;
            if (!TryTakeScare(QuietScare.StockroomBell, Time.time)) return;
            unaskedCardVisit = shift.Current;
            cardAppearsOnReturn = true;
            atCounter.PlayOneShot(doorbell, .40f);
        }
    }
}
