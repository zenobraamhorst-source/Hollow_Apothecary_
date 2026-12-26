using UnityEngine;

namespace HollowApothecary
{
    public sealed partial class ApothecaryPrototype
    {
        private GameObject wound, bareWrist;
        private bool examRunning, lightOnFace;
        private float throatEyeExposure;
        private Exam activeExam;
        private float actionAt, lightChangeAt, nextBlink, cornerLockedUntil, wristFollowAt, lastHandRequest;
        private float handReach, rolledSleeve;

        private void BuildExamProps()
        {
            // The Cast96 skin shader paints the abrasion. No extra geometry above the wrist.
            wound = Node("Hand examination marker",wrist,Vector3.zero);
            bareWrist = BuildBareWrist();

            BuildStethoscope();
            ResetExam();
        }

        private void ResetExam()
        {
            examRunning = lightOnFace = false;
            throatEyeExposure = 0f;
            cornerLockedUntil = wristFollowAt = lastHandRequest = 0f;
            actionAt = -100;
            lightChangeAt = -100;
            ResetListeningExam();
            ResetInspectionProgress();
            handReach = rolledSleeve = handSupination = 0;
            wound.SetActive(false);
            bareWrist.SetActive(false);
        }

        private string ExamPrompt()
        {
            if (examRunning) return "[Q] Return to examination";
            Exam exam = shift.Current.Examination;
            return exam == Exam.None ? null : "[Q] " + ExamLabel(exam, false);
        }

        private static string ExamLabel(Exam exam, bool running)
        {
            switch (exam)
            {
                case Exam.Throat: return running ? "Close mouth" : "Inspect throat";
                case Exam.Cheek: return running ? "Finish looking" : "Inspect cheek";
                case Exam.Scrape: return running ? "Finish looking" : "Show me the scrape";
                case Exam.Hand: return running ? "Lower hand" : "Check the numb hand";
                case Exam.Cough: return running ? "Finish listening" : "Listen to the cough";
                case Exam.Light: return running ? "End eye exam" : "Check light sensitivity";
                case Exam.Breath: return running ? "Put stethoscope down" : "Listen to breathing";
                case Exam.Hearing: return running ? "End hearing exam" : "Test hearing";
                default: return "";
            }
        }

        private void StartOrEndExam(Exam exam)
        {
            if (!VisitorReachable || exam == Exam.None) return;
            if (visibleVisitor.IsThroatCase && exam == Exam.Cough) exam = Exam.Throat;
            throatEyeExposure = 0f;
            bool closingMouth = mouthRequested && examRunning && activeExam == exam;
            if (closingMouth && visibleVisitor.Kind == VisitorKind.Double && visibleVisitor.Response != Signal.Typical)
                cornerLockedUntil = Time.time + .76f;
            examRunning = !examRunning || activeExam != exam;
            activeExam = exam;
            actionAt = -100;
            ResetListeningExam();
            ResetInspectionProgress();
            if (examRunning)
            {
                StopCustomerSpeech();
                answerDue = answerEnds = -1f;
            }
            mouthRequested = examRunning && exam == Exam.Throat;
            if (!examRunning) return;

            switch (exam)
            {
                case Exam.Throat: Say("‘Open your mouth, please.’", 1.8f); break;
                case Exam.Cheek: examSettlesAt=Time.time+.32f; Say("‘Let me see your cheek.’",1.5f); break;
                case Exam.Scrape:
                    examSettlesAt = Time.time + .49f;
                    Say("‘Show me where you scraped it.’", 1.8f);
                    break;
                case Exam.Hand: Say("‘Show me which fingers feel numb.’", 1.8f); break;
                case Exam.Cough:
                    actionAt = Time.time;
                    coughStartedAt = Time.time + .27f;
                    Say("‘Can I hear that cough?’", 1.8f);
                    break;
                case Exam.Light: Say("‘Look straight ahead.’", 1.8f); break;
                case Exam.Breath: Say("‘Lean forward and take a slow breath.’", 2f); break;
                case Exam.Hearing:
                    Say("Watch the patient’s reaction to each tap.", 2.4f);
                    QueuePrematureAnswer();
                    break;
            }
        }

        private void RequestExamAction()
        {
            if (!VisitorReachable || !examRunning || !AtCounter() || activeExam == Exam.Throat) return;
            if (activeExam == Exam.Hearing || activeExam == Exam.Breath)
            {
                PlayListeningTrial(nextListeningSide);
                return;
            }
            if (activeExam == Exam.Hand && Time.time < actionAt + PatientDelay + 1.67f) return;
            actionAt = Time.time;
            inspectionSince = -1;
            switch (activeExam)
            {
                case Exam.Hand:
                    lastHandRequest = Time.time;
                    // The hand is already presented. Do not flip the wrist on every fist request.
                    wristFollowAt = Time.time - .2f;
                    examSettlesAt = Time.time + PatientDelay + 1.67f;
                    Say("‘Can you make a fist for me?’", 1.5f);
                    break;
                case Exam.Cough:
                    coughStartedAt = Time.time + .18f;
                    break;
            }
        }

        private string ExamControlHint()
        {
            switch (activeExam)
            {
                case Exam.Throat: return "[F] Check for white patches and watch the eyes";
                case Exam.Hand: return "[T] Ask for a fist";
                case Exam.Scrape: return "Look closely at the scrape";
                case Exam.Light: return "[F] Toggle light";
                case Exam.Cough: return "[T] Listen again";
                case Exam.Breath: return "[1] Listen on their right   [2] Listen on their left";
                default: return "[1] Tap on their right   [2] Tap on their left";
            }
        }

        private float PatientDelay => visibleVisitor.Response == Signal.Delayed
            ? (visibleVisitor.Kind == VisitorKind.Human ? .44f : .91f)
            : visibleVisitor.Response == Signal.Asymmetric ? .29f : .18f;

        private void AnimateExam(float now, float walk, float reach, bool silverReaction)
        {
            handReach = Mathf.MoveTowards(handReach, reach, Time.deltaTime * 6.5f);
            reach = handReach;
            bool scrape = examRunning && activeExam == Exam.Scrape && VisitorReachable;
            bool hand = examRunning && (activeExam == Exam.Hand || scrape) && VisitorReachable;
            handSupination = Mathf.MoveTowards(handSupination, hand ? 1f : 0f, Time.deltaTime * 4.6f);
            float display = handSupination * reach;
            float shake = reach > 0 && visibleVisitor.Nervous ? Mathf.Sin(now * 21f) * .95f : 0;
            float lift = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0, .64f, reach));
            float extend = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.28f, 1f, reach));
            rightArm.localRotation = Quaternion.Euler(walk * 13f + extend * 57f + shake, 0, Mathf.Lerp(7f, -5f, reach));
            forearm.localRotation = Quaternion.Euler(6f + lift * 103f - extend * 72f, reach * 3f, reach * 6f);
            float wristLift = Mathf.Sin(reach * Mathf.PI) * 56f;
            Quaternion offer = Quaternion.Euler(wristLift - reach * 16f, reach * 7f, reach * 4f);
            if (scrape)
                AimArm(rightArm, forearm, wrist, new Vector3(.218f, 1.28f, -.405f),
                    new Vector3(.61f, -.89f, .19f), display);
            Quaternion palmUp = Quaternion.LookRotation(scrape ? Vector3.down : Vector3.up, Vector3.forward);
            Quaternion palmInElbow = Quaternion.Inverse(rightArm.localRotation * forearm.localRotation) * palmUp;
            float followWrist = Mathf.SmoothStep(.59f, 1f, Mathf.InverseLerp(wristFollowAt, wristFollowAt + .18f, now));
            wrist.localRotation = Quaternion.Slerp(offer, palmInElbow, display * followWrist);
            rolledSleeve = Mathf.MoveTowards(rolledSleeve, hand ? 1f : 0f, Time.deltaTime * 3.5f);
            bareWrist.transform.localRotation = Quaternion.AngleAxis(126f * display, Vector3.down);
            bareWrist.SetActive(actor96 == null && rolledSleeve > .12f);
            wound.SetActive(false);
            PoseFingers(now, hand && !scrape);
            if (hand && actor96 == null) examinationHand.SetActive(true);

            AnimateListeningProp(now);
            if (silverReaction)
                rightArm.localRotation *= Quaternion.Euler(3f * Mathf.Sin(now * 31f), 0, 0);
        }

        private void AnimateEyes(float now, bool silverReaction)
        {
            Vector3 toFace = head.position - roomCamera.transform.position;
            bool aimed = lampOn && toFace.sqrMagnitude < 8.5f &&
                Vector3.Dot(toFace.normalized, roomCamera.transform.forward) > .951f;
            if (aimed != lightOnFace)
            {
                lightOnFace = aimed;
                lightChangeAt = now;
            }
            if (now >= nextBlink)
            {
                lastBlink = now;
                nextBlink = now + Random.Range(2.3f, 5.2f);
            }
            // A sustained look reveals the eyes. Closing the exam clears the effect.
            bool inspecting = visibleVisitor.HasDemonEyes && examRunning &&
                activeExam == Exam.Throat && mouthRequested && opening > .60f;
            if (!inspecting) throatEyeExposure = 0f;
            else if (aimed) throatEyeExposure = Mathf.Min(.60f, throatEyeExposure + Time.deltaTime);
            else if (throatEyeExposure < .60f) throatEyeExposure = 0f;
            float reveal = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.21f, .60f, throatEyeExposure));
            float glance = examRunning ? 0f : Mathf.Sin((now - visitTime) * 1.13f + visibleVisitor.Appearance) * .0012f;
            for (int i = 0; i < visitorEyes.Length; i++)
            {
                // Hearing and finger-response flags do not imply abnormal pupils in human visitors.
                Signal response = visibleVisitor.Kind == VisitorKind.Human ? Signal.Typical : visibleVisitor.Response;
                float delay = response == Signal.Delayed ? PatientDelay : (response == Signal.Asymmetric && i == 1 ? .42f : .11f);
                bool constrict = lightOnFace && now - lightChangeAt > delay;
                float wanted = .0080f;
                if (constrict)
                    wanted = response == Signal.Reversed || (response == Signal.Asymmetric && i == 1)
                        ? (visibleVisitor.Kind == VisitorKind.Human ? .0057f : .0097f) : .0031f;
                float radius = Mathf.Lerp(visitorEyes[i].PupilRadius, wanted * .5f, Time.deltaTime * 10f);
                float age = now - lastBlink - (response == Signal.Asymmetric && i == 1 ? .055f : 0);
                float blink = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0, .061f, age)) *
                    Mathf.SmoothStep(1, 0, Mathf.InverseLerp(.061f, .18f, age));
                ShapeEye(i, blink);
                // Index 0 is the patient's right, just like the stethoscope.
                bool affected = i == (visibleVisitor.AnomalyLeft ? 1 : 0);
                SetEye(i, glance, radius, silverReaction, affected ? reveal : 0f);
            }
        }
    }
}
