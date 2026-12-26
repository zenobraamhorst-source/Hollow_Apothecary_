using UnityEngine;

namespace HollowApothecary
{
    public sealed partial class ApothecaryPrototype
    {
        private enum DialogueChoice { None, Examine, AskPrescription, Leave, FollowUp, AskAgain, TestRight, TestLeft, Lamp, Documents }
        private DialogueChoice chosenDialogueOption;
        private Visit speakingVisitor;
        private int revealed;
        private string customerLine;
        private Visit lineOwner;
        private float nextLetterAt, nextVoiceAt, voicePulseAt, dialogueStarted, dialogueView;
        private float answerDue = -1f, answerEnds = -1f;
        private int followUpCount;
        private Quaternion dialogueLook;
        private Texture2D dialogueGradient;
        private AudioSource dialogueVoice;
        private readonly AudioClip[] syllables = new AudioClip[6];
        private readonly AudioClip[] highBabble981 = new AudioClip[6];
        private static readonly float[] VoiceProfiles = { 1.07f, 1.09f, .86f, 1.03f, .91f, .96f, .99f, .83f, 1.13f, .94f, 1.15f };

        private void ResetDialogue()
        {
            EndDialogue();
            dialogueView = 0f;
            ResetQuestions();
        }

        private void BeginDialogue(Visit visit)
        {
            chosenDialogueOption = DialogueChoice.None;
            dialogueDocuments = false;
            speakingVisitor = visit;
            trainingTalked = true;
            revealed = 0;
            dialogueStarted = Time.time;
            voicePulseAt = -10f;
            dialogueVoice.transform.position = head.position;
            dialogueVoice.pitch = 1f;
            PlayCustomerLine(visit.Request);
            dialogueLook = Quaternion.LookRotation(ConversationAim() - roomCamera.transform.position, Vector3.up);
            subtitle = "";
            SetScreen(ScreenAt.Dialogue);
        }

        private void EndDialogue()
        {
            dialogueDocuments = false;
            speakingVisitor = null;
            answerDue = answerEnds = -1f;
            chosenDialogueOption = DialogueChoice.None;
            if (ListeningTestActive) ResetListeningExam();
            StopCustomerSpeech();
        }

        private bool EyeCloseUp => examRunning && activeExam == Exam.Light;

        // Never rotate the camera towards one of its own child objects.
        private bool FocusThroatCard => speakingVisitor != null && speakingVisitor.IsThroatCase &&
            visitCard != null && visitCard.activeInHierarchy && visitCard.transform.parent == room.transform;

        private Vector3 ConversationAim()
        {
            if (dialogueDocuments && FocusThroatCard)
                return visitCard.transform.position;
            if (dialogueDocuments) return (PaperDesk + CardPosition) * .5f;
            if(specialActor137!=null) return specialActor137.Root.transform.position+Vector3.up*Mathf.Min(specialActor137.Asset.Height-.12f,specialActor137.Asset.HeadHeight+.13f);
            if(examRunning && activeExam==Exam.Cheek)return head.TransformPoint(new Vector3(0,-.035f,-.088f));
            if (EyeCloseUp)
                return head.TransformPoint(new Vector3(0, CurrentLook.EyeHeight, -.084f));
            if (examRunning && (activeExam == Exam.Hand || activeExam == Exam.Scrape))
                return wrist.TransformPoint(new Vector3(0f, -.073f, 0f));
            if (BreathListeningActive)
                return body.TransformPoint(new Vector3(0, 1.48f, -.16f));
            if (mouthRequested)
                return head.TransformPoint(new Vector3(0f, speakingVisitor != null && speakingVisitor.IsThroatCase ? -.054f : -.092f, -.098f));
            return head.position + Vector3.down * .062f;
        }

        private void UpdateDialogue()
        {
            if (Input.GetMouseButtonDown(1) || Input.GetKeyDown(KeyCode.E) || !CanExamine)
            {
                SetScreen(ScreenAt.None);
                return;
            }

            ReadRetroDialogueKeys();
            DialogueChoice choice = chosenDialogueOption;
            chosenDialogueOption = DialogueChoice.None;
            switch (choice)
            {
                case DialogueChoice.Examine:
                    dialogueDocuments = false;
                    StartOrEndExam(examRunning ? activeExam : speakingVisitor.Examination);
                    break;
                case DialogueChoice.FollowUp: RequestExamAction(); break;
                case DialogueChoice.AskAgain: dialogueDocuments = false; AskAnotherQuestion(); break;
                case DialogueChoice.TestRight: PlayListeningTrial(TestSide.Right); break;
                case DialogueChoice.TestLeft: PlayListeningTrial(TestSide.Left); break;
                case DialogueChoice.Lamp: ToggleUtilityLight(); break;
                case DialogueChoice.Documents:
                    if (examRunning) StartOrEndExam(activeExam);
                    dialogueDocuments = !dialogueDocuments;
                    break;
                case DialogueChoice.AskPrescription:
                    const string forgot = "I left it at home. I thought I would remember it.";
                    answerEnds = Time.time + SayCustomer(forgot, 1.65f);
                    break;
                case DialogueChoice.Leave:
                    SetScreen(ScreenAt.None);
                    return;
            }

            if (Input.GetKeyDown(KeyCode.T)) RequestExamAction();
            if (ListeningTestActive) return;
            UpdateQuestion();
        }

        private void ResetQuestions()
        {
            followUpCount = 0;
            answerDue = answerEnds = -1f;
        }

        private void AskAnotherQuestion()
        {
            if (examRunning || answerDue > 0 || speakingVisitor == null) return;
            bool began = followUpCount % 2 == 0;
            bool rehearsed = speakingVisitor.Kind != VisitorKind.Human && speakingVisitor.Response != Signal.Typical;
            StopCustomerSpeech();
            Say(QuestionFor(speakingVisitor, began), .95f);
            answerDue = Time.time + (rehearsed ? .95f : Random.Range(.70f, 1.13f));
        }

        private void UpdateQuestion()
        {
            if (answerDue < 0 || Time.time < answerDue) return;
            bool rehearsed = speakingVisitor.Kind != VisitorKind.Human && speakingVisitor.Response != Signal.Typical;
            string reply = ReplyFor(speakingVisitor, followUpCount % 2 == 0, rehearsed);
            float duration = SayCustomer(reply, 1.8f);
            answerDue = -1f;
            answerEnds = Time.time + duration;
            followUpCount++;
        }

        private string QuestionFor(Visit visit, bool first)
        {
            if(visit.MedicineCode=="L-05")return first?"When do your eyes water?":"Do they feel gritty?";
            if(visit.Examination==Exam.Cheek)return first?"When did this happen?":"Does it sting?";
            switch (visit.Examination)
            {
                case Exam.Scrape: return first ? "How did you scrape it?" : "Anything else hurt when it happened?";
                case Exam.Hand: return first ? "Which fingers feel numb?" : "Did warming them help?";
                case Exam.Light: return first ? "Is the lamp bothering you?" : "Do both eyes feel the same?";
                case Exam.Hearing: return first ? "When did the ringing start?" : "Is it there even in a quiet room?";
                case Exam.Throat: return first ? "Where does it hurt?" : "Is swallowing painful?";
                case Exam.Cough: return first ? "How long have you had the cough?" : "Has it kept you up?";
                case Exam.Breath: return first ? "When does breathing feel worse?" : "Does it ease when you sit?";
                default: return first ? "When does it happen?" : "What seems to set it off?";
            }
        }

        private string ReplyFor(Visit visit, bool first, bool rehearsed)
        {
            if(visit.MedicineCode=="L-05")return first?"When I go outside. Especially in the wind.":"Yes. Like sand under my eyelids.";
            if(visit.Examination==Exam.Cheek)return first?"On my way here. I barely felt it.":"A little, when I touch it.";
            if (visit.MedicineCode == "R-80")
                return first || rehearsed ? "When I bend my fingers, the skin cracks." : "It gets worse when I wash my hands.";
            if (visit.MedicineCode == "D-12")
                return first || rehearsed ? "When I turn my head. It passes if I stay still." : "It happened getting out of bed, too.";
            switch (visit.Examination)
            {
                case Exam.Scrape: return first || rehearsed ? "I caught it on the edge of a crate." : "Just the scrape, I think.";
                case Exam.Hand: return first || rehearsed ? "The last two fingers, mostly." : "They still feel prickly.";
                case Exam.Light: return first || rehearsed ? "Yes. Bright light stings." : "The right one is a little worse.";
                case Exam.Hearing: return first || rehearsed ? "Just after I got home." : "Especially when it is quiet.";
                case Exam.Throat: return first || rehearsed ? "Right here, low in my throat." : "Yes, every time I swallow.";
                case Exam.Cough: return first || rehearsed ? "Since this morning." : "Yes, it is worse when I lie down.";
                case Exam.Breath: return first || rehearsed ? "When I walk quickly." : "A little, if I sit for a minute.";
                default: return first || rehearsed ? "It started earlier this week." : "It seems worse late at night.";
            }
        }

        private float PlayCustomerLine(string line)
        {
            StopCustomerSpeech();
            lineOwner = speakingVisitor ?? visibleVisitor;
            customerLine = line;
            revealed = 0;
            nextLetterAt = Time.time + .075f;
            nextVoiceAt = nextLetterAt;
            float duration = .42f;
            foreach (char ch in line) duration += CharacterDelay(ch);
            return duration;
        }

        private float SayCustomer(string line, float minimumDuration)
        {
            float duration = Mathf.Max(minimumDuration, PlayCustomerLine(line));
            Say(line, duration);
            return duration;
        }

        private static float CharacterDelay(char ch)
        {
            if (ch == '.' || ch == '?' || ch == '!') return .19f;
            if (ch == ',' || ch == '—') return .095f;
            return char.IsWhiteSpace(ch) ? .043f : .039f;
        }

        private void StopCustomerSpeech()
        {
            customerLine = null;
            lineOwner = null;
            voicePulseAt = -10f;
            if (dialogueVoice != null) dialogueVoice.Stop();
        }

        // Text, mouth and sound advance on the same clock, including follow-up answers.
        // On a slow frame advance the text once, without replaying a backlog of syllables.
        private void UpdateCustomerSpeech()
        {
            if (customerLine == null) return;
            if (lineOwner != visibleVisitor || !visitor.activeInHierarchy || examRunning)
            {
                StopCustomerSpeech();
                return;
            }
            float now = Time.time;
            int vowel = -1;
            while (revealed < customerLine.Length && now >= nextLetterAt)
            {
                char ch = customerLine[revealed++];
                int soundIndex = "aeiouy".IndexOf(char.ToLowerInvariant(ch));
                if (soundIndex >= 0) vowel = soundIndex;
                nextLetterAt += CharacterDelay(ch);
            }
            if (vowel >= 0 && now >= nextVoiceAt)
            {
                int profile = lineOwner.Appearance % VoiceProfiles.Length;
                float stress = Mathf.Sin(revealed * .83f + profile);
                dialogueVoice.transform.position = head.position;
                dialogueVoice.pitch = VoiceProfiles[profile] * (1f + .065f * stress);
                // Use the original vowel synthesis and timing for both voices.
                int model = Roster96[profile];
                AudioClip sound = syllables[vowel];
                if (model == 8 || model == 6 || model == 10 || model == 4 || model == 2)
                {
                    if (highBabble981[vowel] == null)
                        highBabble981[vowel] = MakeBabble981(vowel, 1.48f);
                    sound = highBabble981[vowel];
                }
                dialogueVoice.PlayOneShot(sound, .94f + .04f * stress);
                voicePulseAt = now;
                nextVoiceAt = now + .115f;
            }
            if (revealed == customerLine.Length) customerLine = null;
        }

        private string CustomerCaption(string text)
        {
            return text != null && text == customerLine ? text.Substring(0, revealed) : text;
        }

        private float DialogueJaw(float now)
        {
            float syllableTime = Mathf.Clamp01((now - voicePulseAt) / .105f);
            return .20f * Mathf.Sin(Mathf.PI * syllableTime);
        }

        private void AnimateDialogueCamera()
        {
            bool active = screen == ScreenAt.Dialogue;
            if (!active && dialogueView <= 0) return;
            dialogueView = Mathf.MoveTowards(dialogueView, active ? 1f : 0f, Time.deltaTime * (active ? 3.2f : 4.2f));
            float blend = Mathf.SmoothStep(0, 1, dialogueView);
            if (active)
                dialogueLook = Quaternion.Slerp(dialogueLook, Quaternion.LookRotation(ConversationAim() - roomCamera.transform.position,
                    Vector3.up), Time.deltaTime * 10f);
            Quaternion resting = controller.transform.rotation * Quaternion.Euler(pitch, 0, 0);
            roomCamera.transform.rotation = Quaternion.Slerp(resting, dialogueLook, blend);
            float documentSpan = FocusThroatCard ? .126f : .24f;
            float detail = dialogueDocuments ? Mathf.Clamp(2f * Mathf.Atan(documentSpan / Mathf.Max(.12f, Vector3.Distance(roomCamera.transform.position, ConversationAim()))) * Mathf.Rad2Deg, 12f, 38f) : (counterTestView148 && testMode ? 35f : 44f);
            if (active && (EyeCloseUp || (examRunning && activeExam==Exam.Cheek) || mouthRequested || examRunning &&
                (activeExam == Exam.Hand || activeExam == Exam.Scrape)))
            {
                // Frame the examined features consistently no matter where the player stands along the hatch.
                float distance = Vector3.Distance(roomCamera.transform.position, ConversationAim());
                float halfHeight = mouthRequested ? .143f : activeExam==Exam.Cheek ? .124f : EyeCloseUp ? .110f : .235f;
                detail = Mathf.Clamp(2 * Mathf.Atan(halfHeight / distance) * Mathf.Rad2Deg, 6f, 18f);
            }
            roomCamera.fieldOfView = Mathf.Lerp(roomCamera.fieldOfView, active ? detail : 62f, Time.deltaTime * 10f);
        }

        private void MakeDialogueBackdrop()
        {
            const int height = 96;
            var gradient = new Texture2D(1, height, TextureFormat.RGBA32, false)
            {
                name = "Dialogue falloff", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear
            };
            var pixels = new Color[height];
            for (int i = 0; i < height; i++)
            {
                float u = 1f - i / (float)(height - 1);
                pixels[i] = new Color(.021f, .029f, .027f, Mathf.SmoothStep(0f, .91f, u));
            }
            gradient.SetPixels(pixels);
            gradient.Apply(false, true);
            runtimeAssets.Add(gradient);
            dialogueGradient = gradient;
        }

        private void DrawDialogue()
        {
            if (speakingVisitor == null) return;
            float fade = Mathf.SmoothStep(0, 1, Mathf.Clamp01((Time.time - dialogueStarted) / .23f));
            Color old = GUI.color;
            GUI.color = new Color(1, 1, 1, fade);
            GUI.DrawTexture(new Rect(-4000, 475, 9280, 287), dialogueGradient);
            Caption(new Rect(280, 536, 720, 28), speakingVisitor.Name.ToUpperInvariant(), 13, Amber, TextAnchor.MiddleCenter);
            string line = speakingVisitor.Request;
            string heard = (examRunning || answerDue > 0 || answerEnds > Time.time) && Time.time < subtitleUntil ? subtitle : null;
            Caption(new Rect(239, 565, 802, 55), CustomerCaption(heard ?? line),
                23, Cream, TextAnchor.UpperCenter);
            GUI.color = old;
            if (shift.IsGuidedVisit && examRunning)
            {
                string instruction = activeExam == Exam.Light ?
                    (completedExams.Contains(Exam.Light) ? "In bright light, pupils should get smaller." : PupilGuide()) :
                    activeExam == Exam.Hearing ? "Watch the patient’s reaction." : null;
                if (instruction != null)
                {
                    Fill(new Rect(335, 29, 610, 30), Dusk);
                    Caption(new Rect(343, 29, 594, 30), instruction, 14, Cream, TextAnchor.MiddleCenter);
                }
            }
            bool canExam = speakingVisitor.Examination != Exam.None || examRunning;
            if (examRunning) DrawExamButtons();
            bool replyFinished = answerDue < 0f && answerEnds < Time.time;
            if (!examRunning && replyFinished && TextChoice(new Rect(390, 611, 500, 33),
                QuestionFor(speakingVisitor, followUpCount % 2 == 0), !canExam))
                chosenDialogueOption = DialogueChoice.AskAgain;
            if (canExam && TextChoice(new Rect(405, 649, 470, 31),
                ExamLabel(examRunning ? activeExam : speakingVisitor.Examination, examRunning), true))
                chosenDialogueOption = DialogueChoice.Examine;
            if (!examRunning && replyFinished && speakingVisitor.PrescriptionRequired && speakingVisitor.Rx == null &&
                TextChoice(new Rect(405, 682, 470, 28), "Ask for the prescription"))
                chosenDialogueOption = DialogueChoice.AskPrescription;
            if (TextChoice(new Rect(70, 680, 174, 28), "Back [Esc]")) chosenDialogueOption = DialogueChoice.Leave;
        }

        private bool TextChoice(Rect area, string caption, bool primary = false)
        {
            bool hover = area.Contains(Event.current.mousePosition);
            if (hover || primary)
                Fill(new Rect(area.x + 12, area.yMax - 3, area.width - 24, 1), hover ? Mint : new Color(1, 1, 1, .30f));
            buttonStyle.normal.textColor = primary ? Cream : Muted;
            bool clicked = GUI.Button(area, caption, buttonStyle);
            buttonStyle.normal.textColor = Cream;
            return clicked;
        }

        private void DrawExamButtons()
        {
            if (ListeningTestActive)
            {
                if (ListeningBusy)
                {
                    Caption(new Rect(390, 612, 500, 33), HearingActive ? "Wait for their answer…" : "Listening…",
                        15, Muted, TextAnchor.MiddleCenter);
                    return;
                }
                string action = HearingActive ? "Tap" : "Listen";
                if (TextChoice(new Rect(402, 612, 230, 34), action + " on their right [1]"))
                    chosenDialogueOption = DialogueChoice.TestRight;
                if (TextChoice(new Rect(648, 612, 230, 34), action + " on their left [2]"))
                    chosenDialogueOption = DialogueChoice.TestLeft;
                return;
            }

            string label;
            DialogueChoice actionChoice;
            switch (activeExam)
            {
                case Exam.Scrape: return;
                case Exam.Hand:
                    label = "Ask for a fist [T]";
                    actionChoice = DialogueChoice.FollowUp;
                    break;
                case Exam.Cough:
                    label = "Listen again [T]";
                    actionChoice = DialogueChoice.FollowUp;
                    break;
                default:
                    label = lampOn ? "Switch light off [F]" : "Shine light [F]";
                    actionChoice = DialogueChoice.Lamp;
                    break;
            }
            if (TextChoice(new Rect(503, 612, 274, 34), label)) chosenDialogueOption = actionChoice;
        }

        private void Caption(Rect area, string text, int size, Color color, TextAnchor align)
        {
            Label(area.x + 1f, area.y + 1.5f, area.width, area.height, text, size,
                new Color(0, 0, 0, .8f), false, align);
            Label(area.x, area.y, area.width, area.height, text, size, color, false, align);
        }

        private AudioClip SpeechSyllable(int vowel) => MakeBabble981(vowel, 1f);

        private AudioClip MakeBabble981(int vowel, float pitchScale)
        {
            const int rate = 24000, samples = rate / 8;
            var wave = new float[samples];
            float[] first = { 658, 434, 298, 483, 350, 390 };
            float[] second = { 1210, 1640, 2050, 920, 813, 1560 };
            float phase = 0f, airBand = 0f;
            var breath = new System.Random(715 + vowel * 31);
            for (int i = 0; i < wave.Length; i++)
            {
                float u = i / (float)wave.Length;
                float pitch = 111f + (vowel % 3) * 5f + 5.5f * Mathf.Sin(u * 4f) - u * 4f;
                pitch *= pitchScale;
                phase += 2f * Mathf.PI * pitch / rate;
                float voicedBand = 0;
                for (int harmonic = 1; harmonic <= 21; harmonic++)
                {
                    float frequency = pitch * harmonic;
                    float f = (frequency - first[vowel]) / 195f;
                    float g = (frequency - second[vowel]) / 286f;
                    float resonance = .73f * Mathf.Exp(-f * f) + .54f * Mathf.Exp(-g * g);
                    voicedBand += Mathf.Sin(phase * harmonic) * (resonance + (harmonic == 1 ? .51f : 0)) / harmonic;
                }
                airBand += ((float)(breath.NextDouble() * 2 - 1) - airBand) * .17f;
                float envelope = Mathf.Sin(Mathf.PI * u) * Mathf.SmoothStep(0, 1, Mathf.Clamp01(u * 6f));
                wave[i] = envelope * (.33f * voicedBand + airBand * .11f * (1f - u));
            }
            // Normalize only the synthesized customer babble; cough/test cues are untouched.
            float peak = 0f;
            for (int i = 0; i < wave.Length; i++) peak = Mathf.Max(peak, Mathf.Abs(wave[i]));
            if (peak > .0001f)
            {
                float gain = .88f / peak;
                for (int i = 0; i < wave.Length; i++) wave[i] *= gain;
            }
            return MakeClip("Speech texture " + vowel, wave, rate);
        }
    }
}
