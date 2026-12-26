using System.Collections.Generic;
using UnityEngine;

namespace HollowApothecary
{
    public sealed partial class ApothecaryPrototype
    {
        private readonly HashSet<Exam> completedExams = new HashSet<Exam>();
        private bool trainingTalked, trainingSearched, observedUnlitPupils;
        private int heardSides, breathSides;
        private float examSettlesAt = -1, inspectionSince = -1;

        private void ResetTrainingVisit()
        {
            trainingTalked = trainingSearched = false;
            ResetQuestions();
            heardSides = breathSides = 0;
            completedExams.Clear();
            ResetInspectionProgress();
        }

        private string TrainingGoal()
        {
            if (!shift.IsGuidedVisit || shift.Mode != TurnMode.Customer) return null;
            if (!visitorArrived) return frontDoor.Locked ? "Unbolt the front door for the customer." : "Wait for the customer at the hatch.";
            if (!trainingTalked) return "Speak to " + shift.Current.Name + " at the hatch.";
            if (shift.Completed == 0)
            {
                if (stagedMedicine != null) return "Press Charge on the old cash register.";
                if (heldMedicine != null) return "Put the box on the dispensing table.";
                return trainingSearched ? "Turn around and take the matching box from the cabinet." :
                    "Use the register. Search for the customer's symptom.";
            }
            if (shift.Completed == 1 && !completedExams.Contains(Exam.Hearing))
                return "Test the customer's hearing on both sides.";
            if (shift.Completed == 2 && !completedExams.Contains(Exam.Light))
                return examRunning && activeExam == Exam.Light ? PupilGuide() :
                    "Check light sensitivity to take a closer look.";
            if (stagedMedicine != null) return "Press Charge on the old cash register.";
                if (heldMedicine != null) return "Put the box on the dispensing table.";
            return "Check the ID and any prescription before charging. Stop any imitators.";
        }

        private string PupilGuide()
        {
            if (!observedUnlitPupils) return lampOn ? "Switch the light off and watch their pupils." :
                "Look at the pupils before shining the flashlight.";
            return lampOn ? "Watch how their pupils react to the light." : "Shine the flashlight and compare.";
        }

        private void ResetInspectionProgress()
        {
            examSettlesAt = inspectionSince = -1;
            observedUnlitPupils = false;
        }

        private void FinishListeningTrial(Exam exam, TestSide side)
        {
            int sideBit = side == TestSide.Right ? 1 : 2;
            if (exam == Exam.Hearing)
            {
                heardSides |= sideBit;
                if (heardSides == 3) completedExams.Add(exam);
            }
            else
            {
                breathSides |= sideBit;
                if (breathSides == 3) completedExams.Add(exam);
            }
        }

        private void TrackVisibleExam(float now)
        {
            if (!examRunning || !CanExamine || completedExams.Contains(activeExam))
            {
                inspectionSince = -1;
                return;
            }

            Transform camera = roomCamera.transform;
            switch (activeExam)
            {
                case Exam.Cheek:
                case Exam.Scrape:
                    if (now >= examSettlesAt + .39f && Framed(ConversationAim(), .06f))
                        completedExams.Add(activeExam);
                    break;
                case Exam.Hand:
                    Vector3 aim = ConversationAim();
                    if (examSettlesAt < 0 || !Framed(aim, .06f) ||
                        !ClearScareSight(camera.position, aim, false))
                    {
                        inspectionSince = -1;
                        break;
                    }
                    if (inspectionSince < 0) inspectionSince = now;
                    if (now >= examSettlesAt && now - inspectionSince >= 1.16f &&
                        inspectionSince <= actionAt + PatientDelay + .15f)
                        completedExams.Add(activeExam);
                    break;
                case Exam.Throat:
                    if (opening >= .83f && lampOn && Framed(ConversationAim(), .08f) &&
                        ClearScareSight(camera.position, ConversationAim(), false))
                    {
                        if (inspectionSince < 0) inspectionSince = now;
                        if (now - inspectionSince >= (visibleVisitor.Kind == VisitorKind.Double && visibleVisitor.Response != Signal.Typical ? 1.12f : .79f)) completedExams.Add(Exam.Throat);
                    }
                    else inspectionSince = -1;
                    break;
                case Exam.Light:
                    if (screen != ScreenAt.Dialogue || dialogueView < .88f || !Framed(ConversationAim(), .08f) ||
                        !ClearScareSight(camera.position, ConversationAim(), false)) return;
                    if (now - lightChangeAt < Mathf.Max(.48f, PatientDelay + .37f)) return;
                    if (!lampOn && !lightOnFace) observedUnlitPupils = true;
                    if (lightOnFace && observedUnlitPupils) completedExams.Add(Exam.Light);
                    break;
            }
        }

        private void DrawCurrentGoal()
        {
            string goal = shift.Mode == TurnMode.Closing ? ShiftFlowGoal() :
                PowerQuestGoal() ?? ShiftFlowGoal() ?? TrainingGoal();
            if (goal != null)
                Caption(new Rect(26, 51, 570, 37), goal, 15, Cream, TextAnchor.MiddleLeft);
        }
    }
}
