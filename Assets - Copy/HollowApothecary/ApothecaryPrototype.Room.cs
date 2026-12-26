using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace HollowApothecary
{
    public sealed partial class ApothecaryPrototype
    {
        private static readonly Color[] BoxColors =
        {
            new Color32(64, 125, 111, 255), new Color32(139, 71, 86, 255),
            new Color32(162, 87, 54, 255), new Color32(67, 104, 147, 255),
            new Color32(166, 139, 64, 255), new Color32(108, 77, 147, 255),
            new Color32(68, 120, 106, 255), new Color32(73, 106, 141, 255),
            new Color32(93, 109, 111, 255), new Color32(158, 88, 59, 255),
            new Color32(139, 75, 88, 255), new Color32(160, 133, 70, 255)
        };

        private readonly List<Object> runtimeAssets = new List<Object>();
        private readonly Material[] carton = new Material[ApothecaryShift.Medicines.Length];
        private readonly List<Transform> rain = new List<Transform>();
        private GameObject room, splitWood, playerGrip;
        private Transform medicineCabinet95;
        private Light counterLamp, outsideLight, customerLight;
        private const float CustomerLightIntensity = 1.36f;
        private Material customerDiffuser;
        private Material wood, darkWood, plaster, painted, floor, iron, brass, rubber, paperStock,
            creamInk, saltWhite, windowTrim, glow, calmGlass, silverGlass, paintLabel;
        private Font worldFont;
        private Material worldInk;
        private Material clearPane, rainPane, frostedPane, wetRoad;
        private float damageShownUntil;
        private static readonly Vector3 VisitorAtDesk = new Vector3(-.91f, 0, .79f);
        private static readonly Vector3 CabinetSite = new Vector3(VisitorAtDesk.x, 0, -4.43f);
        private static readonly Vector3 Entrance = new Vector3(-.9f, 0, 5.34f);


        private Shader roomShader77, terminalShader77;

        private static Shader BuildShader77(string id, string shaderName)
        {
            Material reference = Resources.Load<Material>("HA77/" + id);
            Shader result = reference == null ? null : reference.shader;
            if (result == null || result.name != shaderName || !result.isSupported)
                result = Shader.Find(shaderName);
            if (result == null || !result.isSupported)
                throw new System.InvalidOperationException("Missing or unsupported shader " + shaderName +
                    ". Run Hollow Apothecary > Prepare Build Materials in Unity and rebuild.");
            return result;
        }

        private void BuildRoom()
        {
            roomShader77 = BuildShader77("Room", "Standard");
            terminalShader77 = BuildShader77("Terminal", "Unlit/Color");
            room = Node("Apotheek", transform, Vector3.zero);
            worldFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            worldInk = new Material(Resources.Load<Shader>("WorldInk"));
            runtimeAssets.Add(worldInk);
            SyncWorldFont(worldFont);
            Font.textureRebuilt += SyncWorldFont;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = Color.black;
            RenderSettings.ambientIntensity = 0;
            RenderSettings.reflectionIntensity = 0;
            RenderSettings.skybox = null;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = Color.black;
            RenderSettings.fogDensity = .046f;
            QualitySettings.pixelLightCount = 12;
            QualitySettings.shadows = ShadowQuality.All;
            QualitySettings.shadowResolution = ShadowResolution.High;
            QualitySettings.shadowDistance = 23f;

            Texture2D grain = SurfaceTexture("AgedDarkWoodPlanks") ?? SurfaceTexture("ApothecaryOak") ?? MakePatina("Oak grain and worn varnish", true);
            Texture2D moldyPlanks = SurfaceTexture("AgedMoldyWoodPlanks") ?? grain;
            Texture2D wetPlanks = SurfaceTexture("AgedWetWoodPanels") ?? moldyPlanks;
            Texture2D packagePatina = SurfaceTexture("NightCard") ?? MakePatina("Rubbed cardboard", false);
            Texture2D speckle = MakeSurface("Pleister", false);
            wood = MakeMaterial(new Color32(120, 88, 62, 255), .24f, moldyPlanks);
            counterOak = MakeMaterial(new Color32(108, 78, 56, 255), .33f, wetPlanks);
            ApplyAgedWood(counterOak, .28f);
            ApplyAgedWood(wood, .24f);
            wornOak = MakeMaterial(new Color32(101, 71, 49, 255), .28f, wetPlanks);
            darkWood = MakeMaterial(new Color32(83, 58, 40, 255), .22f, grain);
            ApplyAgedWood(darkWood, .22f);
            floor = MakeMaterial(new Color32(148, 133, 111, 255), .22f, speckle);
            plaster = MakeMaterial(new Color32(241, 238, 232, 255), .16f,
                SurfaceTexture("ApothecaryPlaster") ?? ArchitecturalTexture(false));
            ApplySurfaceNormal(plaster, "ApothecaryPlasterNormal", .35f, Vector2.one);
            painted = MakeMaterial(new Color32(112, 81, 58, 255), .20f, moldyPlanks);
            ApplyAgedWood(painted, .18f);
            iron = MakeMaterial(new Color32(49, 55, 56, 255), .46f, speckle, .35f);
            brass = MakeMaterial(new Color32(140, 113, 70, 255), .48f, speckle, .55f);
            rubber = MakeMaterial(new Color32(24, 28, 27, 255), .15f);
            paperStock = MakeMaterial(new Color32(213, 192, 151, 255), .07f, packagePatina);
            paintLabel = MakeMaterial(new Color32(54, 49, 42, 255), .08f);
            creamInk = MakeMaterial(new Color32(239, 224, 178, 255), .13f, emission: .13f);
            windowTrim = MakeMaterial(new Color32(96, 68, 47, 255), .18f, wetPlanks);
            glow = MakeMaterial(new Color32(248, 200, 126, 255), .45f, emission: .8f);
            MainsGlow = MainsMaterial(new Color32(248, 200, 126, 255), .45f, .8f);
            calmGlass = MakeMaterial(new Color32(149, 90, 42, 255), .66f, packagePatina);
            for (int i = 0; i < carton.Length; i++)
                carton[i] = MakeMaterial(BoxColors[i], .16f, packagePatina);

            BuildPackageArt();
            clearPane = Glazing(new Color(.41f, .52f, .50f, .047f), .61f);
            rainPane = Glazing(new Color(.52f, .66f, .68f, .70f), .86f, RainGlassTexture());
            streetPane = new Material(Resources.Load<Shader>("NightGlass")) { mainTexture = rainPane.mainTexture };
            runtimeAssets.Add(streetPane);
            frostedPane = Glazing(new Color(.69f, .75f, .71f, .59f), .38f, speckle);
            wetRoad = MakeMaterial(new Color32(43, 49, 50, 255), .86f, packagePatina, .13f);
            BuildArchitecture();
            MakeDialogueBackdrop();
            BuildCounter();
            BuildHatchDisturbance();
            BuildCabinet();
            BuildStockroom();
            BuildDisposalRoom();
            BuildVisitor();
            BuildPlayer();
            BuildPaperInspection();
            BuildIdentityMaterials();
            outsideLight = PutLight("Sodium streetlight", LightType.Spot, StreetLampFoot + new Vector3(0f, 3.71f, .31f),
                new Color32(253, 194, 110, 255), 4.2f, 6.1f);
            outsideLight.transform.LookAt(StreetLampPool);
            outsideLight.spotAngle = 52f;
            outsideLight.innerSpotAngle = 32f;
            SetContactShadows(outsideLight, .13f);
            LightWorkroom();
            counterLamp = PutLight("Warm hatch pendant", LightType.Spot, new Vector3(-1.43f, 2.436f, -.76f),
                new Color32(255, 218, 169, 255), 1.75f, 3.8f);
            counterLamp.transform.LookAt(new Vector3(-.86f, 1.39f, .33f));
            counterLamp.spotAngle = 103;
            counterLamp.innerSpotAngle = 79;
            counterLamp.cullingMask = InteriorLightMask;
            Light pendantSpill145 = PutLight("Pendant reflected warm light", LightType.Point,
                new Vector3(-1.43f, 2.29f, -.76f), new Color32(255,218,169,255), .30f, 3.5f);
            pendantSpill145.cullingMask = InteriorLightMask;
            pendantSpill145.renderMode = LightRenderMode.ForcePixel;
            pendantSpill145.shadows = LightShadows.None;
            pendantSpill145.gameObject.AddComponent<RackBounce144>().Follow(counterLamp, pendantSpill145, .30f);
            SetContactShadows(counterLamp, .06f);
            counterLamp.shadowStrength = .65f;
            counterLamp.renderMode = LightRenderMode.ForcePixel;
            shelfLight = PutLight("Shelf light", LightType.Spot, CabinetSite + new Vector3(0f, 2.36f, .71f),
                new Color32(245, 213, 168, 255), 2.1f, 3.15f);
            shelfLight.transform.LookAt(CabinetSite + new Vector3(0f, 1.31f, -.01f));
            shelfLight.spotAngle = 113f;
            shelfLight.innerSpotAngle = 83f;
            shelfLight.cullingMask = InteriorLightMask;
            SetContactShadows(shelfLight, .055f);
            BuildCustomerLight();
            BuildInteriorLighting();
            BuildPowerQuest();
            BuildBlackShape();
            BuildScareDirector();
            BuildNightHorror();
            BuildNightStations();
            BuildEnvironmentDressing();
            BuildTitlePresentation();
        }

        private void BuildCustomerLight()
        {
            Vector3 at = new Vector3(-1.36f, 2.25f, .19f);
            Cube("Customer-side enamel light housing", room.transform, at + new Vector3(0, .10f, .065f),
                new Vector3(.61f, .085f, .19f), iron);
            customerDiffuser = MakeMaterial(new Color32(235, 231, 210, 255), .34f, emission: .46f);
            Cube("Customer-side mottled diffuser", room.transform, at + new Vector3(0, .047f, .045f),
                new Vector3(.54f, .033f, .136f), customerDiffuser);
            customerLight = PutLight("Customer-side examination fill", LightType.Spot, at,
                new Color32(235, 231, 210, 255), CustomerLightIntensity, 2.5f);
            customerLight.transform.LookAt(VisitorAtDesk + new Vector3(0, 1.47f, -.12f));
            customerLight.spotAngle = 91f;
            customerLight.innerSpotAngle = 64f;
            customerLight.cullingMask = InteriorLightMask;
            SetContactShadows(customerLight, .047f);
            customerLight.shadowStrength = .63f;
            customerLight.renderMode = LightRenderMode.ForcePixel;
        }

        private void BuildInterior()
        {
            Solid("Vloer", new Vector3(0, -.115f, .15f), new Vector3(9.4f, .21f, 9.9f), floor);
            LayIndoorTile(new Vector3(0, .002f, .013f), 22, 24, .414f);
            BuildVentedWestWall();
            BuildRearWall();
            Solid("Plafond", new Vector3(0, 3.12f, 0), new Vector3(9.22f, .2f, 9.45f), plaster).layer = CeilingLayer;
            Cube("Ceiling perimeter trim", room.transform, new Vector3(-4.45f, 2.95f, 0),
                new Vector3(.10f, .13f, 9.42f), painted).layer = CeilingLayer;
            Cube("Ceiling perimeter trim", room.transform, new Vector3(4.45f, 2.95f, 0),
                new Vector3(.10f, .13f, 9.42f), painted).layer = CeilingLayer;
            Cube("Rear ceiling perimeter trim", room.transform, new Vector3(0, 2.95f, -4.61f),
                new Vector3(9.0f, .13f, .10f), painted).layer = CeilingLayer;
            AddWainscotDetail();
            DressWaitingBench();
        }

        private void BuildCounter()
        {
            Solid("Baliefundament", new Vector3(-.51f, .52f, -.03f), new Vector3(7.96f, 1.05f, .72f), darkWood);
            BuildOakCountertop();
            DressCounterEdge();
            Solid("Loketregel", new Vector3(-.91f, 2.35f, .36f), new Vector3(2.03f, .16f, .13f), iron);
            for (int i = -1; i <= 1; i += 2)
                Solid("Loket rail", new Vector3(-.91f + i * 1.011f, 1.72f, .36f), new Vector3(.055f, 1.25f, .11f), iron);

            Cube("Lampkabel", room.transform, new Vector3(-1.43f, 2.74f, -.76f), new Vector3(.028f, .41f, .028f), iron);
            Shape("Metalen lampenkap", PrimitiveType.Sphere, room.transform, new Vector3(-1.43f, 2.55f, -.76f),
                new Vector3(.49f, .18f, .49f), brass);
            hatchBulbMaterial = MakeMaterial(new Color32(248, 200, 126, 255), .45f, emission: .8f);
            Shape("Hatch pendant diffuser", PrimitiveType.Sphere, room.transform, new Vector3(-1.43f, 2.50f, -.76f),
                new Vector3(.35f, .09f, .35f), hatchBulbMaterial);

            Material dispensingMat125=MakeMaterial(Color.white,.22f,SurfaceTexture("CounterMat125"));
            ApplySurfaceNormal(dispensingMat125,"CounterMat125N",.65f,Vector2.one);
            Register(Cube("Uitgiftetray", room.transform, new Vector3(-.83f, 1.151f, -.18f),
                new Vector3(.48f, .035f, .37f), dispensingMat125), ActionAt.Hands);

            BuildCounterBell();
            BuildCounterGlass();
            BuildTerminal();
            splitWood = Node("Gebarsten blad", room.transform, new Vector3(-.75f, 1.147f, .03f));
            for (int i = 0; i < 7; i++)
            {
                float x = -.43f + i * .115f;
                Cube("Versplintering", splitWood.transform, new Vector3(x, .015f, Mathf.Sin(i * 1.1f) * .063f),
                    new Vector3(.16f, .029f, .023f), rubber).transform.localRotation = Quaternion.Euler(0, -13 + i * 8, 0);
            }
            splitWood.SetActive(false);
        }

        private void BuildTerminal()
        {
            Transform terminal = Node("Apotheekterminal", room.transform, new Vector3(1.14f, 1.145f, -.017f)).transform;
            terminal.localRotation = Quaternion.Euler(0, -8, 0);
            Cube("Voet", terminal, new Vector3(0, .055f, 0), new Vector3(.62f, .11f, .42f), iron);
            Texture2D crtCase = SurfaceTexture("CreepyCRTBody");
            Material beige = MakeMaterial(Color.white, .19f, crtCase);
            Material keyboardKeys = MakeMaterial(Color.white, .17f, SurfaceTexture("CounterTerminalKeys42"));
            Material keyboardCase = MakeMaterial(new Color32(83, 80, 68, 255), .17f, crtCase);
            BeveledBlock("Rounded cream CRT enclosure", terminal, new Vector3(0, .35f, .04f),
                new Vector3(.81f, .52f, .47f), .031f, beige);
            BeveledBlock("Tapered rear housing", terminal, new Vector3(0, .35f, .30f),
                new Vector3(.66f, .43f, .24f), .036f, beige);
            for (int i = 0; i < 8; i++)
                Cube("Ventilatie beeldbuis", terminal, new Vector3(-.29f + i * .079f, .612f, .10f),
                    new Vector3(.035f, .006f, .184f), rubber);
            Cube("Onderste monitorrand", terminal, new Vector3(0, .134f, -.222f), new Vector3(.76f, .073f, .06f), beige);
            Shape("Standby", PrimitiveType.Sphere, terminal, new Vector3(.303f, .129f, -.258f),
                new Vector3(.018f, .014f, .009f), MainsGlow);
            Cube("Rand beeldscherm", terminal, new Vector3(0, .38f, -.202f), new Vector3(.75f, .415f, .04f), rubber);
            Material crt = MainsMaterial(new Color32(45, 104, 85, 255), .28f, .55f);
            Register(Cube("Computerscherm", terminal, new Vector3(0, .38f, -.232f),
                new Vector3(.66f, .335f, .032f), crt), ActionAt.Computer);
            BuildPhysicalTerminal(terminal);
            Cube("Toetsenbord", terminal, new Vector3(0, .023f, -.322f), new Vector3(.66f, .046f, .25f), keyboardCase);
            for (int row = 0; row < 4; row++)
                for (int col = 0; col < 13; col++)
                    Cube("Toets", terminal, new Vector3(-.283f + col * .047f, .05f, -.41f + row * .05f),
                        new Vector3(.036f, .016f, .034f), row == 0 ? rubber : keyboardKeys);
        }

        private void BuildCabinet()
        {
            Transform cabinet = Node("Medicine cabinet", room.transform, CabinetSite).transform;
            medicineCabinet95 = cabinet;
            cabinet.localRotation = Quaternion.Euler(0, 180f, 0);
            Solid("Achterwand kast", cabinet, new Vector3(0, 1.25f, .17f), new Vector3(2.13f, 2.48f, .15f), darkWood);
            for (int side = -1; side <= 1; side += 2)
                Solid("Kaststijl", cabinet, new Vector3(side * 1.05f, 1.25f, -.06f), new Vector3(.11f, 2.48f, .58f), wood);
            for (int i = 0; i < 3; i++)
            {
                Solid("Medicijnplank", cabinet, new Vector3(0, .93f + i * .68f, -.08f), new Vector3(2.16f, .06f, .54f), wood);
                if (i < 2)
                    LayOakScuffs(cabinet, new Vector3(i == 0 ? -.22f : .26f, .9606f + i * .68f, -.309f), .48f, 13);
            }
            Solid("Onderkast", cabinet, new Vector3(0, .46f, -.065f), new Vector3(2.02f, .87f, .46f), darkWood);
            MedicineCaseTrim(cabinet);
            for (int back = 0; back < 11; back++)
            {
                BeveledBlock("Painted vertical cabinet boarding", cabinet,
                    new Vector3(-.94f + back * .188f,1.574f,.086f),
                    new Vector3(.184f,1.387f,.022f), .004f, painted);
            }
            for (int i = 0; i < ApothecaryShift.Medicines.Length; i++)
            {
                Medicine item = ApothecaryShift.Medicines[i];
                float x = (i % 6 - 2.5f) * .270f;
                float height = i < 6 ? 1.61f : .93f;
                // The narrow front rail can also receive a refill while one pack is still on the shelf.
                Register(Cube("Label " + item.Code, cabinet, new Vector3(x, height - .012f, -.394f),
                    new Vector3(.198f, .056f, .024f), brass), ActionAt.StockSlot, i);
                string rowName = (i < 6 ? "A" : "B") + (i % 6 + 1);
                Sign(cabinet, new Vector3(x, height - .012f, -.410f), rowName + "  " + item.Code, .034f, paintLabel.color);
                var empty = emptySlots[i] = Node("Empty " + item.Code, cabinet, new Vector3(x, height + .132f, -.197f));
                HitArea("Empty shelf slot", empty.transform, Vector3.zero, new Vector3(.222f, .198f, .18f),
                    ActionAt.StockSlot, i);
                for (int j = 0; j < ApothecaryShift.ShelfCapacity; j++)
                {
                    GameObject box = BuildPackage(item.Code, i, cabinet,
                        new Vector3(x, height + .030f + PackageSize(i).y * .35f +
                            (.346f - PackageSize(i).y) * .23f, -.280f + j * .099f), ActionAt.Box,
                        i * ApothecaryShift.ShelfCapacity + j);
                    box.transform.localScale = Vector3.one * .70f;
                    shelfPacks[i, j] = box;
                }
            }
        }

        private GameObject BuildBottle(string title, Transform parent, Vector3 position, Material vial,
            float width, ActionAt? action = null)
        {
            GameObject container = Node(title, parent, position);
            GameObject glass = Shape("Glas", PrimitiveType.Cylinder, container.transform, new Vector3(0, .11f, 0),
                new Vector3(width, .103f, width), vial);
            if (action.HasValue) Register(glass, action.Value);
            Shape("Hals", PrimitiveType.Cylinder, container.transform, new Vector3(0, .22f, 0),
                new Vector3(width * .51f, .041f, width * .51f), vial);
            Shape("Kurk", PrimitiveType.Cylinder, container.transform, new Vector3(0, .263f, 0),
                new Vector3(width * .56f, .028f, width * .56f), wood);
            Shape("Etiket", PrimitiveType.Cylinder, container.transform, new Vector3(0, .105f, 0),
                new Vector3(width * 1.015f, .036f, width * 1.015f), paperStock);
            return container;
        }

        private void BuildPlayer()
        {
            GameObject person = Node("Speler", room.transform, Vector3.zero);
            controller = person.AddComponent<CharacterController>();
            controller.height = 1.73f;
            controller.radius = .265f;
            controller.center = new Vector3(0, .88f, 0);
            controller.stepOffset = .24f;
            person.layer = 2;
            GameObject eyes = Node("Spelerogen", person.transform, new Vector3(0, 1.63f, 0));
            roomCamera = eyes.AddComponent<Camera>();
            roomCamera.clearFlags = CameraClearFlags.SolidColor;
            roomCamera.backgroundColor = Color.black;
            roomCamera.renderingPath = RenderingPath.Forward;
            roomCamera.nearClipPlane = .045f;
            roomCamera.farClipPlane = 27;
            roomCamera.fieldOfView = 62;
            eyes.AddComponent<HorrorGrade144>();
            eyes.AddComponent<AudioListener>();

            BuildFlashlight(eyes.transform);
            paperFill = Node("Reading light restricted to the held document", eyes.transform,
                new Vector3(.06f, .03f, .12f)).AddComponent<Light>();
            paperFill.type = LightType.Point;
            paperFill.color = new Color32(218, 209, 188, 255);
            paperFill.range = .67f;
            paperFill.intensity = .82f;
            paperFill.renderMode = LightRenderMode.ForcePixel;
            paperFill.cullingMask = 1 << HeldPaperLayer;

            playerGrip = Node("Rechterhand", eyes.transform, new Vector3(.245f, -.344f, .53f));
            Material workCloth = MakeMaterial(new Color32(74, 80, 72, 255), .17f);
            Material handSkin = MakeMaterial(new Color32(170, 127, 102, 255), .27f, SurfaceTexture("SkinPores"));
            ApplySurfaceNormal(handSkin, "SkinPoresNormal", .24f, Vector2.one);
            Shape("Werksmouw", PrimitiveType.Capsule, playerGrip.transform, new Vector3(.05f, -.062f, -.092f),
                new Vector3(.097f, .154f, .101f), workCloth).transform.localRotation = Quaternion.Euler(-55, 0, 22);
            Shape("Handpalm", PrimitiveType.Sphere, playerGrip.transform, new Vector3(.01f, .012f, -.015f),
                new Vector3(.092f, .07f, .104f), handSkin);
            for (int i = 0; i < 4; i++)
                Shape("Vinger", PrimitiveType.Sphere, playerGrip.transform, new Vector3(-.026f + i * .018f, .032f, .024f),
                    new Vector3(.022f, .037f, .064f), handSkin).transform.localRotation = Quaternion.Euler(17, 0, 0);
            SetViewModelCasting(playerGrip, false);
            rightGrip = Instantiate(playerGrip, eyes.transform);
            rightGrip.name = "Right hand";
            rightGrip.SetActive(false);
            playerGrip.name = "Left hand";
            playerGrip.transform.localPosition = new Vector3(-.245f, -.344f, .53f);
            // Mirror the art only. The mop socket retains an unscaled, right-handed transform.
            foreach (Transform piece in playerGrip.transform)
            {
                Vector3 p = piece.localPosition, r = piece.localEulerAngles;
                piece.localPosition = new Vector3(-p.x,p.y,p.z);
                piece.localRotation = Quaternion.Euler(r.x,-r.y,-r.z);
            }
            playerGrip.SetActive(false);
            torchModel = MakePocketTorch(eyes.transform);
            torchModel.SetActive(false);
        }

        private void AnimateRoom()
        {
            float time = Time.time;
            float flicker = Mathf.PerlinNoise(time * 11f, 1.68f);
            float power = !mainsOn ? 0f : brightness * HatchPower(time, 1f);
            counterLamp.intensity = (1.70f + flicker * .08f) * power;
            float shopPower = !mainsOn ? 0f : brightness * CustomerLightPower(time, flicker) * Mathf.Lerp(.26f, 1f, power);
            customerLight.intensity = CustomerLightIntensity * shopPower;
            customerDiffuser.SetColor("_EmissionColor", customerDiffuser.color * (.46f * shopPower));
            hatchBulbMaterial.SetColor("_EmissionColor", hatchBulbMaterial.color * (.8f * power));
            outsideLight.intensity = 4.11f + flicker * .11f;
            UpdateFlashlight();
            UpdateInkLighting();
            playerGrip.SetActive(HasItem && heldSheet == null && !holdingCard && carriedBody < 0);
            rightGrip.SetActive(ActiveGun);
            torchModel.SetActive(lampOn);
            AnimateClosures();
            AnimateStockroomDoor();
            AnimateDisposalRoom(time);
            AnimateCounterBell(time);
            splitWood.SetActive(shift.Damage > 0);
            AnimateRain();
        }

        private void AnimateRain()
        {
            for (int i = 0; i < rain.Count; i++)
            {
                Transform drop = rain[i];
                Vector3 p = drop.localPosition;
                float speed = 5.4f + (i % 13) * .34f;
                p.y -= Time.deltaTime * speed;
                p.x += Time.deltaTime * .95f;
                if (p.y < -.10f)
                {
                    p.y += 6.8f * (1f + Mathf.Floor((-p.y - .10f) / 6.8f));
                    p.x -= .95f * 6.8f / speed;
                }
                drop.localPosition = p;
            }
        }

        private Texture2D MakeSurface(string title, bool grain)
        {
            const int size = 128;
            var texture = new Texture2D(size, size, TextureFormat.RGB24, true);
            texture.name = title;
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float variation = grain ? Mathf.PerlinNoise(x * .28f, y * .038f)
                        : Mathf.PerlinNoise(x * .15f, y * .14f);
                    float specks = Mathf.PerlinNoise(x * .57f + 31, y * .62f);
                    byte value = (byte)Mathf.Clamp(160 + variation * 70 + specks * 24, 0, 255);
                    pixels[y * size + x] = new Color32(value, value, value, 255);
                }
            texture.SetPixels32(pixels);
            texture.Apply(true, true);
            runtimeAssets.Add(texture);
            return texture;
        }

        private Material MakeMaterial(Color color, float gloss, Texture texture = null, float metal = 0, float emission = 0)
        {
            Material material = new Material(roomShader77);
            material.color = color;
            material.mainTexture = texture;
            material.SetFloat("_Glossiness", gloss);
            material.SetFloat("_Metallic", metal);
            if (emission > 0)
            {
                material.EnableKeyword("_EMISSION");
                material.SetColor("_EmissionColor", color * emission);
            }
            runtimeAssets.Add(material);
            return material;
        }

        private static GameObject Node(string title, Transform parent, Vector3 position)
        {
            GameObject result = new GameObject(title);
            result.transform.SetParent(parent, false);
            result.transform.localPosition = position;
            return result;
        }

        private static GameObject Shape(string title, PrimitiveType shape, Transform parent, Vector3 position,
            Vector3 size, Material material)
        {
            GameObject obj = GameObject.CreatePrimitive(shape);
            obj.name = title;
            obj.transform.SetParent(parent, false);
            obj.transform.localPosition = position;
            obj.transform.localScale = size;
            obj.GetComponent<Renderer>().sharedMaterial = material;
            // Explicit concrete references keep CreatePrimitive dependencies in player builds.
            if (!obj.TryGetComponent<Collider>(out var collider))
            {
                if (shape == PrimitiveType.Sphere) collider = obj.AddComponent<SphereCollider>();
                else if (shape == PrimitiveType.Cube) collider = obj.AddComponent<BoxCollider>();
                else collider = obj.AddComponent<CapsuleCollider>();
            }
            collider.enabled = false;
            return obj;
        }

        private static GameObject Cube(string title, Transform parent, Vector3 position, Vector3 size, Material material)
            => Shape(title, PrimitiveType.Cube, parent, position, size, material);

        private GameObject Solid(string title, Vector3 position, Vector3 size, Material material)
            => Solid(title, room.transform, position, size, material);

        private static GameObject Solid(string title, Transform parent, Vector3 position, Vector3 size, Material material)
        {
            GameObject solid = Cube(title, parent, position, size, material);
            solid.GetComponent<Collider>().enabled = true;
            return solid;
        }

        private void SyncWorldFont(Font font)
        {
            if (font == worldFont && worldInk != null) worldInk.mainTexture = font.material.mainTexture;
            if (font == terminalFont && terminalInk != null) terminalInk.mainTexture = font.material.mainTexture;
            if (font == worldFont && facadeInk != null) facadeInk.mainTexture = font.material.mainTexture;
        }

        private TextMesh Sign(Transform parent, Vector3 pos, string text, float size, Color color)
        {
            GameObject label = Node(text, parent, pos);
            TextMesh lettering = label.AddComponent<TextMesh>();
            lettering.font = worldFont;
            var textRenderer = label.GetComponent<MeshRenderer>();
            textRenderer.sharedMaterial = worldInk;
            textRenderer.shadowCastingMode = ShadowCastingMode.Off;
            textRenderer.receiveShadows = false;
            lettering.anchor = TextAnchor.MiddleCenter;
            lettering.alignment = TextAlignment.Center;
            lettering.color = color;
            lettering.fontSize = 48;
            lettering.characterSize = size * .16f;
            lettering.text = text;
            return lettering;
        }

        private Light PutLight(string title, LightType type, Vector3 position, Color color, float intensity, float range)
        {
            Light light = Node(title, room.transform, position).AddComponent<Light>();
            light.type = type;
            light.color = color;
            light.intensity = intensity;
            light.range = range;
            return light;
        }
    }
}
