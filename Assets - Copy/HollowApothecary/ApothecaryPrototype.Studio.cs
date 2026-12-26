using UnityEngine;

namespace HollowApothecary
{
    public sealed partial class ApothecaryPrototype
    {
        // The studio is a prologue within the arrival presentation. No shift clock,
        // AI, inventory actions or autosave can run before the actual drive ends.
        private enum StudioTarget { None, Keys, Flashlight, Note, Exit, Evidence }
        private Transform studio;
        private CharacterController studioWalker;
        private Collider studioKeys, studioTorch, studioNote, studioDoor;
        private static readonly Vector3 StudioFeet = new Vector3(-1.32f, .01f, -1.60f);
        private const float RiseTime = 4.25f;
        private bool studioActive, readingNote, tookKeys, tookTorch;
        private float studioBrightness;
        private float homeTime, homeYaw, homePitch, homeStride, messageUntil;
        private string homeMessage;
        private StudioTarget homeTarget;

        private bool continuingNight;
        private TextMesh studioReminder;
        private int HomeNight => preview92 ? 2 : continuingNight ? shift.Stage + 2 : 1;
        private System.DateTime HomeDate => new System.DateTime(1998,11,19).AddDays(HomeNight-1);

        private void BeginStudio(bool advance = false, bool startled = false)
        {
            continuingNight = advance;
            startled92 = startled;
            if (!advance && !preview92) dreamDone92 = false;
            if (advance && shift.Stage >= 1) dreamDone92 = true;
            reading92 = aim92 = -1;
            StopDeparturePresentation();
            if (studio == null) BuildStudio();
            photoDamage92.SetActive(dreamDone92);
            // No synthetic gasp at the start of the wake-up; use the existing room ambience.
            studio.name = "Home | Night " + HomeNight;
            studioReminder.text = "NOV " + HomeDate.Day + "    1998\n\n" +
                (advance ? "Night " + HomeNight + " at" : "First day at") +
                "\nThe Hollow Apothecary\n\nDon't forget the keys\nand your flashlight.";
            foreach (Light light in studio.GetComponentsInChildren<Light>(true))
            {
                // A later new game may follow a brightness change in Options.
                light.intensity *= brightness / studioBrightness;
            }
            studioBrightness = brightness;
            studioWalker.enabled = false;
            studioWalker.transform.localPosition = StudioFeet;
            studioKeys.gameObject.SetActive(true);
            studioTorch.gameObject.SetActive(true);
            studio.gameObject.SetActive(true);
            Physics.SyncTransforms();
            studioActive = true;
            HideHands100();
            readingNote = tookKeys = tookTorch = false;
            homeTime = homeStride = messageUntil = 0f;
            homeYaw = 18f;
            homePitch = 10f;
            homeTarget = StudioTarget.None;
            windowShade.SetActive(false);
            titleFacadeFill.enabled = examinationLamp.enabled = false;
            roomCamera.fieldOfView = 62f;
            roomCamera.farClipPlane = 24f;
            SetScreen(ScreenAt.Drive);
            LockCursor(true);
            Clues93();
            if(HomeNight==5 && !startled){Flat93();return;}
            WakeInStudio();
        }

        private void EndStudio(bool depart)
        {
            studioActive = readingNote = false;
            studioWalker.enabled = false;
            studio.gameObject.SetActive(false);
            examinationLamp.enabled = false;
            torchModel.SetActive(false);
            roomCamera.farClipPlane = 43f;
            if (!depart) { ShowTitle(); return; }
            // No door animation, street, or loading screen between the two shots.
            StartArrivalDrive();
            UpdateTitleScene();
        }

        private float Rise(float start, float end)
            => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(start, end, homeTime));

        private void WakeInStudio()
        {
            float sit = Rise(1.48f, 2.85f), turn = Rise(2.13f, 3.34f);
            float lean = Rise(2.85f, 3.42f), stand = Rise(3.28f, 4.09f);
            float settle = Rise(3.97f, RiseTime);
            Vector3 eye = new Vector3(-2.51f, .78f, -2.29f);
            eye += new Vector3(.09f, .48f, .66f) * sit;
            eye += new Vector3(.64f, 0, .03f) * turn;
            eye += new Vector3(.26f, -.115f, 0) * lean;
            eye += new Vector3(.20f, .56f, 0) * stand;
            eye = Vector3.Lerp(eye, StudioFeet + Vector3.up * 1.66f, settle);
            float roll = -12f * (1f - sit) + 4f * (turn - stand);
            float tilt = -52f + 61f * sit + 22f * lean - 21f * stand;
            float facing = 5f + 58f * turn - 45f * Rise(3.24f, RiseTime);
            roomCamera.transform.SetPositionAndRotation(studio.TransformPoint(eye),
                Quaternion.Euler(tilt, facing, roll));
        }

        private void UpdateStudio()
        {
            bool escape = Input.GetKeyDown(KeyCode.Escape);
            bool use = Input.GetKeyDown(KeyCode.E) || Input.GetMouseButtonDown(0);
            if (reading92 >= 0)
            {
                if (use || escape) { reading92=-1; LockCursor(true); }
                else
                {
                    if(reading92==11)return;
                    Vector3 pin = pins92[reading92].bounds.center;
                    var cam=roomCamera.transform;
                    float blend=1f-Mathf.Exp(-11f*Time.unscaledDeltaTime);
                    cam.position=Vector3.Lerp(cam.position,pin-Vector3.forward*.73f,blend);
                    cam.rotation=Quaternion.Slerp(cam.rotation,Quaternion.identity,blend);
                    roomCamera.fieldOfView=Mathf.Lerp(roomCamera.fieldOfView,42f,blend);
                }
                return;
            }
            if (readingNote)
            {
                if (use || escape) { readingNote = false; LockCursor(true); }
                return;
            }
            float dt = Mathf.Min(.06f, Time.unscaledDeltaTime);
            homeTime += dt * (startled92 && !studioWalker.enabled ? 2.25f : 1f);
            if (!studioWalker.enabled)
            {
                WakeInStudio();
                if (homeTime >= RiseTime) studioWalker.enabled = true;
                return;
            }

            if (Cursor.lockState != CursorLockMode.Locked)
            {
                if (Input.GetMouseButtonDown(0)) LockCursor(true);
                return;
            }
            homeYaw += Input.GetAxisRaw("Mouse X") * mouseSpeed;
            homePitch = Mathf.Clamp(homePitch - Input.GetAxisRaw("Mouse Y") * mouseSpeed, -79f, 84f);
            Vector3 move = new Vector3(Input.GetAxisRaw("Horizontal"), 0, Input.GetAxisRaw("Vertical"));
            Vector3 travel = Quaternion.Euler(0, homeYaw, 0) * Vector3.ClampMagnitude(move, 1f);
            Vector3 before = studioWalker.transform.position;
            studioWalker.Move((travel * 2.32f + Vector3.down * 2f) * dt);
            Vector3 feet = studioWalker.transform.position;
            float distance = Vector2.Distance(new Vector2(before.x, before.z), new Vector2(feet.x, feet.z));
            homeStride += distance;
            if (homeStride >= .92f)
            {
                homeStride -= .92f;
                AudioClip step = NextRecordedStep();
                if (sound && step != null) effects.PlayOneShot(step, .24f);
            }
            roomCamera.transform.SetPositionAndRotation(feet + Vector3.up * 1.66f,
                Quaternion.Euler(homePitch, homeYaw, 0));
            roomCamera.fieldOfView = Mathf.MoveTowards(roomCamera.fieldOfView,
                Input.GetMouseButton(1) ? 39f : 62f, dt * 145f);
            if (tookTorch && Input.GetKeyDown(KeyCode.F))
            {
                examinationLamp.enabled = !examinationLamp.enabled;
                examinationLamp.intensity = 2.45f * brightness;
                torchModel.SetActive(examinationLamp.enabled);
                RetroClick();
            }

            homeTarget = LookAtStudioObject();
            if (!use) return;
            switch (homeTarget)
            {
                case StudioTarget.Evidence:
                    reading92=aim92;
                    LockCursor(false);
                    break;
                case StudioTarget.Note:
                    readingNote = true;
                    LockCursor(false);
                    messageUntil = 0;
                    break;
                case StudioTarget.Keys:
                    tookKeys = true;
                    studioKeys.gameObject.SetActive(false);
                    RetroClick();
                    StudioMessage(tookTorch ? "Keys collected. Ready to leave." : "Keys collected.");
                    break;
                case StudioTarget.Flashlight:
                    tookTorch = true;
                    studioTorch.gameObject.SetActive(false);
                    RetroClick();
                    StudioMessage("Flashlight collected.    [F]  Toggle light");
                    break;
                case StudioTarget.Exit:
                    if (tookKeys && tookTorch) { EndStudio(true); return; }
                    StudioMessage(!tookKeys && !tookTorch ? "I need my keys and flashlight before I can leave."
                        : !tookKeys ? "I still need my keys before I can leave."
                        : "I still need my flashlight before I can leave.");
                    break;
            }
            homeTarget = StudioTarget.None;
        }

        private StudioTarget LookAtStudioObject()
        {
            Ray ray = roomCamera.ViewportPointToRay(new Vector3(.5f, .5f, 0));
            if (!Physics.Raycast(ray, out RaycastHit hit, 2.25f, Physics.DefaultRaycastLayers,
                QueryTriggerInteraction.Collide)) return StudioTarget.None;
            aim92=System.Array.IndexOf(pins92,hit.collider);
            if(aim92>=0) return StudioTarget.Evidence;
            if(hit.collider==report93){aim92=11;return StudioTarget.Evidence;}
            if (hit.collider == studioDoor) return StudioTarget.Exit;
            if (hit.collider == studioNote) return StudioTarget.Note;
            if (hit.collider == studioKeys && !tookKeys) return StudioTarget.Keys;
            if (hit.collider == studioTorch && !tookTorch) return StudioTarget.Flashlight;
            return StudioTarget.None;
        }

        private void StudioMessage(string words)
        {
            homeMessage = words;
            messageUntil = homeTime + 2.7f;
        }

        private void DrawStudio()
        {
            if (homeTime < 1.9f && Event.current.type == EventType.Repaint)
            {
                // Both eyelids meet just below centre, opening wider on the second blink.
                float open = .54f * (Rise(.19f, .72f) - Rise(.82f, 1.01f))
                    + .90f * (Rise(1.05f, 1.45f) - Rise(1.48f, 1.60f)) + Rise(1.61f, 1.90f);
                Matrix4x4 old = GUI.matrix;
                GUI.matrix = Matrix4x4.identity;
                float w = Screen.width / 80f, h = Screen.height;
                for (int i = 0; i < 80; ++i)
                {
                    float x = (i + .5f) / 40f - 1f;
                    float gap = open * (1.21f - .20f * x * x);
                    float top = h * .55f * (1f - gap), bottom = h * .45f * (1f - gap);
                    if (top > 0) Fill(new Rect(i*w, 0, w+1, top+1), Color.black);
                    if (bottom > 0) Fill(new Rect(i*w, h-bottom, w+1, bottom+1), Color.black);
                }
                GUI.matrix = old;
            }
            if (reading92>=0) { Read92(reading92); return; }
            if (readingNote)
            {
                Backdrop();
                var ink = new Color32(58, 46, 34, 255);
                Fill(new Rect(339, 158, 620, 424), new Color(0, 0, 0, .4f));
                Fill(new Rect(330, 148, 620, 424), new Color32(231, 217, 180, 255));
                Label(376, 187, 534, 37, HomeDate.ToString("dddd, MMMM d, yyyy", System.Globalization.CultureInfo.InvariantCulture), 17, ink);
                Fill(new Rect(376, 234, 528, 2), new Color32(147, 121, 82, 255));
                Label(376, 270, 542, 46, continuingNight ? "Night " + HomeNight + " at The Hollow Apothecary" : "First day at The Hollow Apothecary", 25, ink, true);
                Label(376, 345, 544, 60, "Don't forget the keys and your flashlight.", 23, ink);
                if (continuingNight) Label(376, 424, 530, 36, "Carried over: " + Dollars(wallet), 22, ink, true);
                Label(376, 500, 530, 32, "[E]   Put down", 16, ink, false, TextAnchor.MiddleRight);
                return;
            }
            if (homeTime < RiseTime) return;
            if (StudioTestAccess141)
                Caption(new Rect(1040, 60, 214, 27), "TEST TOOLS [F8]", 14, Amber, TextAnchor.MiddleRight);
            if (continuingNight)
            {
                Fill(new Rect(30,26,408,52),Dusk);
                Label(45,34,385,36,"NIGHT " + HomeNight + "    /    Carried over: " + Dollars(wallet),20,Cream,true);
            }
            string prompt = homeTarget == StudioTarget.Evidence ? aim92==11 ? "Read torn report" : "Inspect " + titles92[aim92] : homeTarget == StudioTarget.Keys ? "Take keys" :
                homeTarget == StudioTarget.Flashlight ? "Take flashlight" :
                homeTarget == StudioTarget.Note ? "Read note" :
                homeTarget == StudioTarget.Exit ? "Leave for the pharmacy" : "";
            Fill(new Rect(637,357,6,6), Ink);
            Fill(new Rect(638,358,4,4), prompt == "" ? Cream : Amber);
            if (prompt != "")
            {
                Fill(new Rect(458,398,364,39), Dusk);
                Label(458,398,364,39,"[E]   " + prompt, 18, Cream, true, TextAnchor.MiddleCenter);
            }
            string hint = homeTime < messageUntil ? homeMessage :
                Cursor.lockState != CursorLockMode.Locked ? "Click to resume" :
                tookKeys && tookTorch ? "Leave for the pharmacy." :
                tookKeys ? "Take your flashlight." : tookTorch ? "Take your keys." :
                homeTime < RiseTime + 8f ? "Check the desk.    [WASD]  Move     [E]  Interact" : "";
            if (hint != "")
            {
                Fill(new Rect(325,624,630,44), Dusk);
                Label(325,624,630,44,hint,19,Cream,false,TextAnchor.MiddleCenter);
            }
        }
    }
}
