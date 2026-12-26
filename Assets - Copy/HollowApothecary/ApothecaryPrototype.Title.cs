using UnityEngine;

namespace HollowApothecary
{
    public sealed partial class ApothecaryPrototype
    {
        public const string ReleaseVersion = "0.16.6";
        // A missing or unreadable setting must never expose the developer menu.
        private bool FriendsBuild { get; set; } = true;

        private static bool UseFriendsMenu()
        {
#if HA_FRIENDS_BUILD
            // The dedicated ZIP always uses the public menu, even during development.
            return true;
#else
            TextAsset mode = Resources.Load<TextAsset>("HA_MenuMode76");
            return mode == null || mode.text.Trim() != "Developer";
#endif
        }

        private Transform parkedCar;
        private GameObject arrivalCar;
        private Light streetSignLight, driveFill, titleFacadeFill;
        private readonly Light[] driveHeadlights = new Light[2];
        private AudioSource titleAudio;
        private float driveStarted, signAt, signDarkUntil, titleGlimpseAt, titleGlimpseUntil;
        private TextMesh facadeWords;
        private Material facadeInk;
        private Texture2D titleFade;
        private GUIStyle titleType, menuType;
        private Font titleFont, menuFont;
        private float mouseSpeed = 2.1f, brightness = 1f, masterVolume = .85f;
        private bool OnTitle => screen == ScreenAt.Title || screen == ScreenAt.Options ||
            screen == ScreenAt.Credits || screen == ScreenAt.Drive || screen == ScreenAt.TestSetup;

        private void BuildTitlePresentation()
        {
            FriendsBuild = UseFriendsMenu();
            titleFont = Resources.Load<Font>("Typography/NotoSerif-Bold");
            menuFont = Resources.Load<Font>("Typography/OpenSans-ExtraBold");
            titleFade = new Texture2D(128, 1, TextureFormat.RGBA32, false);
            var vignette = new Color[128];
            for (int i = 0; i < vignette.Length; i++)
            {
                float shade = 1f - Mathf.SmoothStep(0f, 1f, i / (float)(vignette.Length - 1));
                vignette[i] = new Color(.015f, .020f, .024f, .87f * shade);
            }
            titleFade.SetPixels(vignette);
            titleFade.wrapMode = TextureWrapMode.Clamp;
            titleFade.Apply(false, true);
            runtimeAssets.Add(titleFade);
            Vector3 at = new Vector3(Entrance.x, 2.96f, 4.885f);
            Material signMaterial = MakeMaterial(new Color32(26, 46, 37, 255), .31f, emission: .38f);
            titleSignFinish = signMaterial;
            Cube("Old dispensary sign frame", room.transform, at, new Vector3(2.42f, .36f, .109f), iron);
            Cube("Sodium lit pharmacy sign", room.transform, at + Vector3.forward * .063f, new Vector3(2.32f, .29f, .045f), signMaterial);
            facadeWords = Sign(room.transform, at + Vector3.forward * .091f, "PHARMACY", .167f, new Color32(206, 211, 165,255));
            facadeWords.transform.localRotation = Quaternion.Euler(0, 180f, 0);
            facadeInk = new Material(Resources.Load<Shader>("FrontLettering"));
            runtimeAssets.Add(facadeInk);
            facadeInk.mainTexture = worldFont.material.mainTexture;
            facadeWords.GetComponent<MeshRenderer>().sharedMaterial = facadeInk;
            streetSignLight = PutLight("Flickering facade sign", LightType.Spot, at + new Vector3(0f, .07f, .27f),
                new Color32(183, 199, 144, 255), 2.4f, 5f);
            streetSignLight.transform.LookAt(new Vector3(Entrance.x, 1.05f, 4.55f));
            streetSignLight.spotAngle = 116f;
            streetSignLight.innerSpotAngle = 81f;
            titleFacadeFill = PutLight("Clouded night light on roof and car", LightType.Spot,
                new Vector3(1.7f, 10.1f, 13.9f), new Color32(147, 168, 189, 255), 21f, 24f);
            titleFacadeFill.transform.LookAt(new Vector3(-1.3f, .62f, 3.9f));
            titleFacadeFill.spotAngle = 83f;
            titleFacadeFill.innerSpotAngle = 71f;
            titleFacadeFill.shadows = LightShadows.Soft;
            titleFacadeFill.enabled = false;

            arrivalCar = Instantiate(parkedCar.gameObject, room.transform);
            arrivalCar.name = "Car on the drive to the night shift";
            foreach (Collider collision in arrivalCar.GetComponentsInChildren<Collider>()) collision.enabled = false;
            for (int i = 0; i < driveHeadlights.Length; i++)
            {
                Light lamp = driveHeadlights[i] = PutLight("Headlamp during the arrival drive", LightType.Spot, Vector3.zero,
                    new Color32(251, 224, 172, 255), 11f, 13f);
                lamp.transform.SetParent(arrivalCar.transform, false);
                lamp.transform.localPosition = new Vector3(1.94f, .70f, (i * 2 - 1) * .54f);
                lamp.transform.localRotation = Quaternion.Euler(5.5f, 90f, 0);
                lamp.spotAngle = 39f;
                lamp.innerSpotAngle = 23f;
            }
            arrivalCar.SetActive(false);
            driveFill = PutLight("Faint moon over the road", LightType.Spot, Vector3.zero,
                new Color32(145, 161, 175, 255), 7.8f, 23f);
            driveFill.transform.rotation = Quaternion.Euler(90f, 0, 0);
            driveFill.spotAngle = 90f;
            driveFill.enabled = false;
            for (int i = 0; i < 17; i++)
                Cube("Faded road centre line", room.transform, new Vector3(i * 1.83f - 15.6f, -.009f, 8.92f),
                    new Vector3(.92f, .005f, .073f), paintLabel);
        }

        private void SetupTitleAudio()
        {
            titleAudio = AudioAt(roomCamera.transform, "Title buzz and distant engine", Vector3.zero, false);
            RestoreAudioSettings();
        }

        private void ShowTitle()
        {
            ResetClosingChase137(); RestoreSpecial137();
            ResetStory93();
            preview92 = false;
            ParkCollection();
            StopDeparturePresentation();
            SetPausePresentation(false);
            EndBloodWall();
            // Returning from a live shift must not leave the customer or threat audio running behind the menu.
            StopCustomerSpeech();
            phoneAudio.Stop(); roomReportAudio.Stop();
            StopBlackShape(); ResetThreatAudio91(); ResetNightHorror(); ResetHatchDisturbance();
            visitor.SetActive(false);
            if (playerGrip != null) playerGrip.SetActive(false);
            if (rightGrip != null) rightGrip.SetActive(false);
            if (torchModel != null) torchModel.SetActive(false);
            if (revolverInHand != null) revolverInHand.SetActive(false);
            if (batInHand != null) batInHand.SetActive(false);
            if (forestRefillAudio != null) forestRefillAudio.Stop();
            outdoorStalkerPreview = false;
            testMode = false;
            Time.timeScale = 1f;
            arrivalCar.SetActive(false);
            parkedCar.gameObject.SetActive(true);
            driveFill.enabled = false;
            titleAudio.Stop();
            windowShade.SetActive(false);
            titleGlimpseAt = Time.time + Random.Range(14f, 34f);
            SetMains(false);
            lampOn = false;
            examinationLamp.enabled = paperFill.enabled = false;
            titleFacadeFill.enabled = true;
            roomCamera.fieldOfView = 45f;
            roomCamera.farClipPlane = 43f;
            Vector3 view = new Vector3(9.2f, 8.15f, 16.9f);
            roomCamera.transform.SetPositionAndRotation(view,
                Quaternion.LookRotation(new Vector3(1.25f, .95f, 4.39f) - view));
            SetScreen(ScreenAt.Title);
            AudioListener.pause = false;
        }

        private void StartArrivalDrive()
        {
            saveNotice = "";
            driveStarted = Time.time;
            titleFacadeFill.enabled = false;
            windowShade.SetActive(false);
            parkedCar.gameObject.SetActive(false);
            arrivalCar.SetActive(true);
            driveFill.enabled = true;
            titleAudio.clip = generatorAudio.clip;
            titleAudio.pitch = 1.34f;
            titleAudio.volume = .44f;
            titleAudio.loop = true;
            titleAudio.Play();
            SetScreen(ScreenAt.Drive);
        }

        private void UpdateTitleScene()
        {
            if (dream92!=0) { Tick92(); return; }
            if (studioActive) { UpdateStudio(); return; }
            float now = Time.time;
            if (now >= signAt)
            {
                signAt = now + Random.Range(1.55f, 6.7f);
                signDarkUntil = now + Random.Range(.048f, .23f);
            }
            bool dim = now < signDarkUntil;
            streetSignLight.intensity = (dim ? .18f : 2.4f) * brightness;
            facadeWords.color = Color.Lerp(Color.black, new Color32(206, 211, 165, 255), dim ? .12f : Mathf.Clamp01(brightness));
            titleSignFinish.SetColor("_EmissionColor", titleSignFinish.color * (dim ? .015f : .45f));
            if (screen != ScreenAt.Drive)
            {
                AnimateRain();
                if (now >= titleGlimpseAt)
                {
                    titleGlimpseUntil = now + .54f;
                    titleGlimpseAt = now + Random.Range(20f, 43f);
                    windowShade.SetActive(true);
                    LightWindowShade(0f);
                    windowShade.transform.rotation = Quaternion.Euler(0, 154f, 0);
                }
                if (windowShade.activeSelf)
                {
                    if (now >= titleGlimpseUntil) windowShade.SetActive(false);
                    else
                    {
                        windowShade.transform.position = new Vector3(3.21f + (titleGlimpseUntil - now) * 1.7f, -.08f, 5.09f);
                        PoseShadowRig(windowShadowSkin.bones, "Peek", now - titleGlimpseUntil + .54f);
                        KeepShadowOutside(windowShade.transform, "Peek", false);
                    }
                }
                return;
            }
            float t = Mathf.InverseLerp(0, 2.3f, now - driveStarted);
            Vector3 car = new Vector3(Mathf.Lerp(13.0f, 9.20f, t), 0f, 10.06f);
            arrivalCar.transform.SetPositionAndRotation(car, Quaternion.Euler(0, 180f, 0));
            // Start inside the road-end bramble barrier (x=17.55), not above it.
            // The old straight-down shot was too close to the forest:
            // its camera travelled at z=11.01 through the overhanging canopy.
            // Track from the opposite, pharmacy side of the road instead.
            Vector3 eye = car + new Vector3(-.45f, 6.75f, -2.20f);
            Vector3 focus = car + new Vector3(-.45f, .60f, -.70f);
            roomCamera.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(focus-eye, Vector3.up));
            roomCamera.fieldOfView = 38f;
            driveFill.transform.position = car + Vector3.up * 10f;
            AnimateRain();
            if (t < 1f) return;
            arrivalCar.SetActive(false);
            parkedCar.gameObject.SetActive(true);
            driveFill.enabled = false;
            titleAudio.Stop();
            roomCamera.farClipPlane = 27f;
            if (HomeNight==2 && !dreamDone92) { Street92(); return; }
            session = preview92 ? 1 : continuingNight ? shift.Stage + 1 : 0;
            preview92=false;
            continuingNight = false;
            NewShift();

        }

        private void DrawTitle()
        {
            if (dream92!=0) { Hud92(); return; }
            if (studioActive) { DrawStudio(); return; }
            if (screen == ScreenAt.Drive)
            {
                float t = Mathf.InverseLerp(0, 2.3f, Time.time - driveStarted);
                Fill(new Rect(0, 0, 1280, 720), new Color(0, 0, 0,
                    Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(.86f,1f,t))));
                Label(39, 625, 520, 47, "On the road to the night shift", 24, Cream);
                return;
            }

            GUI.DrawTexture(new Rect(-16, 0, 817, 720), titleFade);
            if (titleType == null)
            {
                titleType = new GUIStyle(GUIStyle.none) { font = titleFont, fontSize = 76, alignment = TextAnchor.MiddleLeft };
                titleType.normal.textColor = Color.white;
                menuType = new GUIStyle(GUIStyle.none) { font = menuFont, fontSize = 30, alignment = TextAnchor.MiddleLeft };
                menuType.normal.textColor = Color.white;
                menuType.hover.textColor = new Color32(223, 239, 218, 255);
                menuType.active.textColor = new Color32(174, 218, 182, 255);
            }

            GUI.Label(new Rect(68, 96, 624, 95), "The Hollow", titleType);
            GUI.Label(new Rect(64, 177, 670, 106), "Apothecary", titleType);
            switch (screen)
            {
                case ScreenAt.Options:
                    Label(74, 317, 331, 32, "Master volume   " + Mathf.RoundToInt(masterVolume * 100f) + "%", 18, Color.white);
                    float changed = GUI.HorizontalSlider(new Rect(76, 353, 333, 20), masterVolume, 0, 1);
                    if (Mathf.Abs(changed - masterVolume) > .0001f) ChangeAudioVolume(changed);
                    if (TitleItem(374, "Play audio test", 20)) PlayAudioTest();
                    Label(74, 425, 341, 24, "Mouse sensitivity", 18, Color.white);
                    mouseSpeed = GUI.HorizontalSlider(new Rect(76, 454, 333, 16), mouseSpeed, .7f, 4.6f);
                    Label(74, 486, 341, 24, "Brightness", 18, Color.white);
                    brightness = GUI.HorizontalSlider(new Rect(76, 515, 333, 16), brightness, .65f, 1.5f);
                    if (TitleItem(569, "Back", 26)) SetScreen(ScreenAt.Title);
                    break;
                case ScreenAt.Credits:
                    Label(74, 320, 455, 178, "Game design by Zeno Braamhorst\nVersion " + ReleaseVersion + "\nOriginal project shaders and charcoal artwork\nCustomer voices: original synthesized syllables\nTelephone voice generated with ElevenLabs\nTypefaces: Noto Serif, Noto Sans Mono and Open Sans", 18, Color.white);
                    if (TitleItem(544, "Back", 26)) SetScreen(ScreenAt.Title);
                    break;
                default:
                    if (TitleItem(350, HasSavedShift ? "Continue" : "Play", 32))
                    {
                        if (HasSavedShift) RestoreSavedShift(); else BeginStudio();
                    }
                    if (HasSavedShift && TitleItem(612, "New game", 23)) BeginStudio();
                    if (!string.IsNullOrEmpty(saveNotice)) Label(74, 666, 750, 30, saveNotice, 16, Color.white);
                    if (TitleItem(405, "Options", 28)) SetScreen(ScreenAt.Options);
                    if (TitleItem(458, "Credits", 28)) SetScreen(ScreenAt.Credits);
                    if (!FriendsBuild && TitleItem(511, "Test Mode", 28)) SetScreen(ScreenAt.TestSetup);
                    if (TitleItem(FriendsBuild ? 511 : 564, "Quit", 28)) Application.Quit();
                    break;
            }
        }

        private bool TitleItem(float y, string label, int size)
        {
            menuType.fontSize = size;
            Rect hit = new Rect(73, y, 275, 46);
            if (hit.Contains(Event.current.mousePosition))
                Fill(new Rect(59, y + 9, 3, 29), new Color32(203, 224, 201, 255));
            return GUI.Button(hit, label, menuType);
        }
    }
}
