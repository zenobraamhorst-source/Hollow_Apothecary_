using UnityEngine;
using UnityEngine.Rendering;

namespace HollowApothecary
{
    public sealed partial class ApothecaryPrototype
    {
        private sealed class Closure
        {
            public Transform Pivot, Handle, Bolt;
            public Renderer LockFlag;
            public bool Locked, Open;
            public float Angle, Rattle, Position, ClosedYaw, Throw, BoltAmount, UseUntil;
            public Vector3 Contact, BoltRest, OutsideFoot, InsideFoot;
            public bool Shut => !Open && Mathf.Abs(Position) < 9;
            public bool OpenForPassage => Mathf.Abs(Position) >= 65f;
        }

        private const int FrontDoor = 0, FrontWindow = 1, WorkroomWindow = 2;
        private const float WorkroomWall = 4.56f, WorkroomWindowZ = -2.35f;
        private const float FrontWallZ = 4.72f, FrontWallDepth = .23f;
        private const float FrontWallInside = FrontWallZ - FrontWallDepth * .5f;
        private const float FrontDoorOpeningLeft = -1.58f, FrontDoorOpeningRight = -.22f;
        private const float FrontDoorOpeningTop = 2.54f;
        private Closure frontDoor;
        private Material lockedHardware, unlockedHardware;
        private Closure staff;
        private GameObject staffKey;
        private bool hasStaffKey;
        private float customerDoorUntil, customerKnockAt;
        private static readonly Vector3 StaffDoorContact = new Vector3(3.93f, 1.45f, .38f);
        private bool InBooth => Mathf.Abs(controller.transform.position.x) < 4.5f &&
            controller.transform.position.z < .23f;

        private void BuildArchitecture()
        {
            lockedHardware = MakeMaterial(new Color32(148, 56, 37, 255), .45f, emission: .21f);
            unlockedHardware = MakeMaterial(new Color32(119, 156, 139, 255), .44f, emission: .15f);
            BuildInterior();
            BuildFrontage();
            BuildWorkroomWindow();
            BuildExterior();
            BuildStaffDoor();
            DressRoom();
        }

        private Material Glazing(Color tint, float gloss, Texture texture = null)
        {
            Material glass = MakeMaterial(tint, gloss, texture);
            glass.SetOverrideTag("RenderType", "Transparent");
            glass.SetFloat("_Mode", 2);
            glass.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
            glass.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
            glass.SetInt("_ZWrite", 0);
            glass.EnableKeyword("_ALPHABLEND_ON");
            glass.SetShaderPassEnabled("ShadowCaster", false);
            glass.renderQueue = (int)RenderQueue.Transparent;
            return glass;
        }

        private GameObject Pane(string title, Transform parent, Vector3 at, Vector3 size, Material material)
        {
            GameObject panel = Cube(title, parent, at, size, material);
            panel.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            panel.GetComponent<Collider>().enabled = true;
            if (IsExteriorBoardWindow(title)) BuildBoardWindow(panel, parent, at, size);
            return panel;
        }

        private void LayIndoorTile(Vector3 center, int columns, int rows, float module)
        {
            const int count = 8;
            const int step = 96;
            const int size = count * step;
            var texture = new Texture2D(size, size, TextureFormat.RGB24, true);
            var colors = new Color32[size * size];
            Texture2D materialTile = SurfaceTexture("WorkshopTile");
            Color32[] palette = materialTile != null && materialTile.isReadable ? materialTile.GetPixels32() : null;
            int samples = materialTile != null ? materialTile.width : 1;
            var grout = new Color32(69, 64, 52, 255);
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                int tx = x % step, ty = y % step;
                int edge = Mathf.Min(Mathf.Min(tx, step - 1 - tx), Mathf.Min(ty, step - 1 - ty));
                int column = x / step, row = y / step;
                int turn = (column * 5 + row * 3) % 4;
                int ix = (turn == 0 ? tx : turn == 1 ? ty : turn == 2 ? step - 1 - tx : step - 1 - ty) * samples / step;
                int iy = (turn == 0 ? ty : turn == 1 ? step - 1 - tx : turn == 2 ? step - 1 - ty : tx) * samples / step;
                Color ceramic = palette == null ? new Color32(164, 151, 129, 255) : palette[iy * samples + ix];
                float tone = .88f + .22f * Mathf.PerlinNoise(column * .97f + 32f, row * 1.56f);
                bool green = (column + row * 3) % 4 == 0 || (column + row * 5 + 2) % 7 == 0;
                ceramic = green ? ceramic * new Color(.56f, .72f, .63f) * tone : ceramic * tone;
                colors[y * size + x] = Color.Lerp(grout, ceramic, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.4f, 2.85f, edge)));
            }
            texture.name = "Geglazuurde tegels met verkleurde voegen";
            texture.SetPixels32(colors);
            texture.Apply(true, true);
            texture.anisoLevel = 8;
            runtimeAssets.Add(texture);
            Material tile = MakeMaterial(Color.white, .18f, texture);
            tile.mainTextureScale = new Vector2(columns / (float)count, rows / (float)count);
            tile.SetTexture("_BumpMap", TileNormals(size, step));
            tile.SetTextureScale("_BumpMap", tile.mainTextureScale);
            tile.SetFloat("_BumpScale", .59f);
            tile.EnableKeyword("_NORMALMAP");
            var surface = Node("Vloertegels", room.transform, center);
            var mesh = new Mesh { name = "Tegelvloer" };
            float xHalf = columns * module / 2, zHalf = rows * module / 2;
            mesh.vertices = new[] { new Vector3(-xHalf, 0, -zHalf), new Vector3(-xHalf, 0, zHalf),
                new Vector3(xHalf, 0, zHalf), new Vector3(xHalf, 0, -zHalf) };
            mesh.uv = new[] { Vector2.zero, Vector2.up, Vector2.one, Vector2.right };
            mesh.triangles = new[] { 0, 1, 2, 0, 2, 3 };
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            runtimeAssets.Add(mesh);
            surface.AddComponent<MeshFilter>().sharedMesh = mesh;
            surface.AddComponent<MeshRenderer>().sharedMaterial = tile;
        }

        private void AddWainscotDetail()
        {
            Transform notice = Node("Opening hours on the solid waiting-room wall",room.transform,new Vector3(-4.39f,1.86f,3.55f)).transform;
            notice.localRotation = Quaternion.Euler(0,-90f,0);
            Cube("Framed opening hours",notice,Vector3.zero,new Vector3(.56f,.77f,.038f),darkWood);
            Cube("Aged notice paper",notice,new Vector3(0,0,-.028f),new Vector3(.505f,.703f,.015f),paperStock);
            Sign(notice,new Vector3(0,.13f,-.043f),"DE BRINK\nPHARMACY",.062f,paintLabel.color);
            Sign(notice,new Vector3(0,-.175f,-.043f),"Night window  22:00–06:00",.038f,paintLabel.color);
        }

        private void BuildFrontage()
        {
            // One watertight plaster shell, with disjoint cells around real openings.
            // Previously the header overlapped the left pier and missed the right one.
            BuildJoinedWall("Gevel continuous plaster", true, FrontWallZ, FrontWallDepth,
                -4.67f, 4.688f, -.06f, 3.14f, new[]
                {
                    Rect.MinMaxRect(-3.61f, 1.05f, -2.29f, 2.49f),
                    Rect.MinMaxRect(FrontDoorOpeningLeft, -.06f, FrontDoorOpeningRight, FrontDoorOpeningTop),
                    Rect.MinMaxRect(.417f, .746f, 3.79f, 2.54f)
                });
            BuildBoardRun("West facade pier continuous",
                new Vector3((-4.58f + FrontDoorOpeningLeft) * .5f, 0, FrontWallInside - .002f),
                Vector3.back, FrontDoorOpeningLeft + 4.58f, .69f);
            BuildBoardRun("Gevel tussen deur en raam continuous",
                new Vector3((FrontDoorOpeningRight + 4.57f) * .5f, 0, FrontWallInside - .002f),
                Vector3.back, 4.57f - FrontDoorOpeningRight, .69f);
            BuildCopyWindow();
            Cube("Natuurstenen vensterbank", room.transform, new Vector3(2.10f, .738f, 4.68f),
                new Vector3(3.50f, .088f, .50f), darkWood);
            Cube("Deurmat", room.transform, new Vector3(-.9f, .009f, 3.96f),
                new Vector3(1.31f, .017f, .71f), rubber);
            for (int side = -1; side <= 1; side += 2)
                Cube("Kozijn buitendeur", room.transform, new Vector3(Entrance.x + side * .68f, 1.25f, 4.61f),
                    new Vector3(.095f, 2.50f, .25f), darkWood);
            foreach (float side in new[] { -1f, 1f })
            {
                float x = Entrance.x + side * .727f;
                Cube("Oak casing covering the wall joint", room.transform, new Vector3(x, 1.245f, 4.855f),
                    new Vector3(.152f, 2.49f, .041f), darkWood);
            }
            // The stop hides the clearance behind the leaf without narrowing its sweep.
            foreach (float x in new[] { -1.558f, -.226f })
            {
                Solid("Rebated front door stop", new Vector3(x, 1.234f, 4.564f),
                    new Vector3(.086f, 2.466f, .039f), darkWood);
                Cube("Black draught seal at the stop", room.transform, new Vector3(x, 1.237f, 4.590f),
                    new Vector3(.056f, 2.441f, .026f), rubber);
            }
            Solid("Oak threshold", new Vector3(Entrance.x, .020f, 4.655f),
                new Vector3(1.43f, .046f, .319f), darkWood);
            Solid("Aanslag boven buitendeur", new Vector3(Entrance.x, 2.496f, 4.63f),
                new Vector3(1.46f, .147f, .25f), darkWood);
            Closure door = new Closure
            {
                Pivot = Node("Buitendeur", room.transform, new Vector3(-1.55f, 0, 4.66f)).transform,
                Angle = 83f, Throw = .108f,
                OutsideFoot = new Vector3(-.90f, 0f, 5.34f),
                InsideFoot = new Vector3(-.90f, 0f, 3.89f),
                Contact = new Vector3(-.40f, 1.20f, 4.80f)
            };
            frontDoor = door;
            Solid("Massief onderpaneel", door.Pivot, new Vector3(.655f, .588f, 0), new Vector3(1.30f, 1.171f, .086f), painted);
            Cube("Geprofileerd deurpaneel", door.Pivot, new Vector3(.655f, .535f, -.048f), new Vector3(1.03f, .72f, .019f), wood);
            Frame(door.Pivot, .055f, 1.26f, 1.13f, 2.46f, 0, darkWood);
            Pane("Getrokken deurglas", door.Pivot, new Vector3(.655f, 1.785f, 0), new Vector3(1.156f, 1.22f, .033f), clearPane);
            for (int face = -1; face <= 1; face += 2)
            {
                for (int side = -1; side <= 1; side += 2)
                    BeveledBlock("Oak glass retaining bead", door.Pivot,
                        new Vector3(.654f + side * .565f,1.790f,.064f * face),
                        new Vector3(.028f,1.203f,.025f), .006f, darkWood);
                for (int top = 0; top <= 1; top++)
                    BeveledBlock("Molded horizontal glazing rail", door.Pivot,
                        new Vector3(.654f,1.194f + top * 1.201f,.063f * face),
                        new Vector3(1.151f,.041f,.029f), .008f, wood);
                BeveledBlock("Recessed oak lower door trim", door.Pivot, new Vector3(.65f,.555f,.058f * face),
                    new Vector3(1.091f,.832f,.043f), .017f, darkWood);
                BeveledBlock("Olive door field inside the oak edging", door.Pivot, new Vector3(.65f,.555f,.083f * face),
                    new Vector3(.996f,.741f,.017f), .007f, painted);
            }
            AddFrontDoorHardware(door, new Vector3(1.15f, 1.15f, -.084f));
            FitDoorPlate(door.Pivot, new Vector3(1.15f, 1.15f, .049f), 1f, true);
            Transform outsideLever = Node("Exterior front door lever", door.Handle, Vector3.forward * .131f).transform;
            FitDoorLever(outsideLever, -.128f, 1f, ActionAt.StreetPanel, FrontDoor);
            HitArea("Use the existing front door key", door.Pivot, new Vector3(1.15f, 1.053f, .065f),
                new Vector3(.066f, .055f, .055f), ActionAt.OutsideKey, 0);
            DressDoorHinges(door.Pivot, 2.45f, -1f);

            for (int i = 0; i < 2; i++)
            {
                float x = i == 0 ? .41f : 3.79f;
                Cube("Stijl winkelraam", room.transform, new Vector3(x, 1.640f, 4.68f),
                    new Vector3(.085f, 1.81f, .21f), painted);
            }
            Frame(room.transform, .438f, 3.765f, .761f, 2.54f, 4.68f, painted);
            Solid("Central shop window mullion", new Vector3(2.291f, 1.650f, 4.681f),
                new Vector3(.085f, 1.78f, .116f), wood);
            Pane("Vaste ruit straat", room.transform, new Vector3(3.017f, 1.650f, 4.69f),
                new Vector3(1.42f, 1.702f, .033f), streetPane);
            Pane("Fixed shop window", room.transform, new Vector3(1.366f, 1.650f, 4.68f),
                new Vector3(1.82f, 1.703f, .034f), streetPane);
        }

        private void Frame(Transform parent, float left, float right, float low, float high, float z, Material finish)
        {
            foreach (float x in new[] { left, right })
                Solid("Kozijnstijl", parent, new Vector3(x, (low + high) * .5f, z),
                    new Vector3(.064f, high - low + .07f, .092f), finish);
            foreach (float y in new[] { low, high })
                Solid("Kozijnregel", parent, new Vector3((left + right) * .5f, y, z),
                    new Vector3(Mathf.Max(.001f, right - left - .064f), .062f, .092f), finish);
        }

        private void AddFrontDoorHardware(Closure closure, Vector3 position)
        {
            closure.Handle = Node("Kruk", closure.Pivot, position).transform;
            FitDoorPlate(closure.Pivot, position + Vector3.forward * .039f, -1f, true);
            FitDoorLever(closure.Handle, -.128f, -1f, ActionAt.StreetPanel, FrontDoor);
            closure.BoltRest = position + new Vector3(-.012f, -.155f, -.012f);
            closure.Bolt = Node("Nachtsluiting", closure.Pivot, closure.BoltRest).transform;
            Register(Cube("Geveerde schuifgrendel", closure.Bolt, Vector3.zero,
                new Vector3(.14f, .084f, .071f), iron), ActionAt.StreetLatch, FrontDoor);
            BuildLockFlag(closure);
            float catchDirection = Mathf.Sign(closure.Throw);
            Vector3 keeper = closure.Pivot.TransformPoint(
                closure.BoltRest + new Vector3(catchDirection * .161f, 0, .003f));
            GameObject strike = Cube("Fixed bolt keeper", room.transform, keeper,
                new Vector3(.051f, .115f, .059f), brass);
            strike.transform.localRotation = Quaternion.Euler(0, closure.ClosedYaw, 0);
            Cube("Sliding bolt tongue", closure.Bolt, new Vector3(catchDirection * .046f, 0, -.026f),
                new Vector3(.107f, .024f, .033f), brass);
        }

        private void BuildCounterGlass()
        {
            SurfaceWall("Loket bovenbouw", new Vector3(-.51f, 2.719f, .37f), new Vector3(7.96f, .58f, .115f), plaster);
            BuildCounterPanel(-4.49f, -1.92f);
            BuildCounterPanel(.10f, 3.48f);
            BuildBoardRun("Counter customer face", new Vector3(-.51f, 0, .33f), Vector3.forward, 7.96f, 1.035f);
            BuildBoardRun("Counter staff face", new Vector3(-.51f, 0, -.39f), Vector3.back, 7.96f, 1.035f);
        }

        private void BuildCounterPanel(float left, float right)
        {
            Frame(room.transform, left, right, 1.17f, 2.41f, .365f, darkWood);
            GameObject pane = Pane("Vast veiligheidsglas", room.transform, new Vector3((left + right) * .5f, 1.79f, .37f),
                new Vector3(right - left, 1.24f, .026f), clearPane);
            if (BuildCounterWireGlass(left, right))
                pane.GetComponent<Renderer>().enabled = false;
            float divider = (left + right) / 2;
            Cube("Messing glaslat", room.transform, new Vector3(divider, 1.79f, .365f),
                new Vector3(.033f, 1.24f, .061f), brass);
        }

        // A single visible surface combines the clear pane and embedded wires.
        // The original cube remains as a collider with clearPane material identity
        // for inspection, flashlight and raycast logic, but is no longer drawn.
        private Material counterWireFinish;
        private bool BuildCounterWireGlass(float left, float right)
        {
            if (counterWireFinish == null)
            {
                Texture2D grid = Resources.Load<Texture2D>("Surfaces/CounterWireGlass");
                Shader shader = Resources.Load<Shader>("CounterWireGlass");
                if (grid == null || shader == null || !shader.isSupported) return false;
                grid.wrapMode = TextureWrapMode.Repeat;
                grid.anisoLevel = 8;
                counterWireFinish = new Material(shader);
                counterWireFinish.mainTexture = grid;
                counterWireFinish.renderQueue = (int)RenderQueue.AlphaTest;
                counterWireFinish.SetShaderPassEnabled("ShadowCaster", false);
                runtimeAssets.Add(counterWireFinish);
            }
            const float h = 1.24f;
            float w = right - left;
            // Same physical square spacing on both panels, without stretching the image.
            float tileU = w / (h * 1.5f);
            Vector3 a = new Vector3(-w * .5f, -h * .5f, 0f);
            Vector3 b = new Vector3( w * .5f, -h * .5f, 0f);
            Vector3 c = new Vector3( w * .5f,  h * .5f, 0f);
            Vector3 d = new Vector3(-w * .5f,  h * .5f, 0f);
            var mesh = new Mesh { name = "Double-sided counter wire glass" };
            mesh.vertices = new[] { a,b,c,d,a,b,c,d };
            mesh.uv = new[] { new Vector2(0,0), new Vector2(tileU,0), new Vector2(tileU,1), new Vector2(0,1),
                              new Vector2(0,0), new Vector2(tileU,0), new Vector2(tileU,1), new Vector2(0,1) };
            mesh.triangles = new[] { 0,2,1, 0,3,2, 4,5,6, 4,6,7 };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            runtimeAssets.Add(mesh);
            GameObject layer = Node("Embedded steel wire - counter only", room.transform,
                new Vector3((left + right) * .5f, 1.79f, .37f));
            layer.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = layer.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = counterWireFinish;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = true;
            renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
            return true;
        }

        private void BuildStaffDoor()
        {
            // The frame, lintel and upper panel butt together exactly. The old
            // configuration had an 8 cm gap over the lintel and coplanar overlaps.
            const float jambLeft=3.5215f, jambRight=4.365f;
            const float jambTop=2.35f, openingTop=2.145f;
            Solid("Stijl personeelsdeur links", new Vector3(3.47f, jambTop*.5f, .369f), new Vector3(.103f, jambTop, .24f), darkWood);
            Solid("Stijl personeelsdeur rechts", new Vector3(4.43f, jambTop*.5f, .369f), new Vector3(.13f, jambTop, .24f), darkWood);
            Solid("Bovenpaneel personeelsdeur", new Vector3((3.4185f+4.495f)*.5f, (jambTop+3.03f)*.5f, .369f),
                new Vector3(4.495f-3.4185f, 3.03f-jambTop, .24f), painted);
            Solid("Aanslag personeelsdeur", new Vector3((jambLeft+jambRight)*.5f,(openingTop+jambTop)*.5f,.369f),
                new Vector3(jambRight-jambLeft,jambTop-openingTop,.24f),darkWood);
            // Cosmetic stops hide the small required movement clearance on the
            // non-swing side, without adding colliders that could jam the door.
            foreach(float x in new[] { jambLeft+.004f, jambRight-.004f })
                Cube("Staff door rebated side stop",room.transform,new Vector3(x,1.0525f,.435f),
                    new Vector3(.036f,2.105f,.022f),darkWood);
            Cube("Staff door rebated head stop",room.transform,new Vector3((jambLeft+jambRight)*.5f,2.125f,.435f),
                new Vector3(jambRight-jambLeft+.028f,.040f,.022f),darkWood);
            staff = new Closure
            {
                Pivot = Node("Personeelsdeur", room.transform, new Vector3(4.36f, 0, .37f)).transform,
                Angle = -95f, Throw = -.098f, Contact = StaffDoorContact
            };
            // A single continuous solid timber shell with a genuine glazed cutout.
            // Every part follows the same hinge, as before; no overlapping door panels.
            Rect aperture = Rect.MinMaxRect(-.625f,1.435f,-.229f,1.817f);
            BuildJoinedWall("Continuous staff door leaf", true, 0f, .10f,
                -.831f, -.003f, .006f, 2.137f, new[] { aperture }, staff.Pivot, painted, true);
            Rect beadOpening=Rect.MinMaxRect(aperture.xMin+.015f,aperture.yMin+.015f,
                aperture.xMax-.015f,aperture.yMax-.015f);
            foreach(float side in new[] {-1f,1f})
                BuildJoinedWall("Seated oak glazing bead",true,side*.052f,.020f,
                    aperture.xMin-.031f,aperture.xMax+.031f,aperture.yMin-.031f,aperture.yMax+.031f,
                    new[] { beadOpening },staff.Pivot,darkWood,true,false);
            BuildStaffGlass120(staff.Pivot,aperture);
            staff.Handle = Node("Personeelskruk", staff.Pivot, new Vector3(-.711f, 1.135f, 0)).transform;
            foreach (int side in new[] { -1, 1 })
            {
                FitDoorPlate(staff.Pivot, new Vector3(-.711f, 1.135f, side * .054f), side, side > 0);
                Transform lever = Node("Staff door handle", staff.Handle, Vector3.forward * (side * .055f)).transform;
                FitDoorLever(lever, .125f, side, ActionAt.StaffDoor);
            }
            staff.BoltRest = new Vector3(-.718f, .994f, -.079f);
            staff.Bolt = Node("Binnenste schuifgrendel", staff.Pivot, staff.BoltRest).transform;
            Register(Cube("Personeelsgrendel", staff.Bolt, Vector3.zero, new Vector3(.211f, .082f, .071f), iron),
                ActionAt.StaffBolt);
            BuildLockFlag(staff);
            Register(Cube("Staff door outside key cylinder", staff.Pivot, new Vector3(-.69f, .982f, .069f),
                new Vector3(.081f, .076f, .053f), brass), ActionAt.OutsideKey, 1);
            Cube("Inside bolt tongue", staff.Bolt, new Vector3(-.045f, 0, -.036f), new Vector3(.13f, .029f, .027f), brass);
            Cube("Inside bolt keeper", room.transform, new Vector3(3.466f, .994f, .287f),
                new Vector3(.106f, .114f, .061f), brass);
            Sign(room.transform, new Vector3(3.94f, 2.34f, .234f), "STAFF ONLY", .08f, new Color32(227, 212, 180, 255));
            staffKey = Node("Personeelssleutel", room.transform, new Vector3(3.30f, 1.87f, .234f));
            Shape("Sleutelring", PrimitiveType.Sphere, staffKey.transform, Vector3.zero,
                new Vector3(.087f, .087f, .029f), brass);
            Cube("Baard", staffKey.transform, new Vector3(.062f, -.054f, -.006f), new Vector3(.056f, .034f, .027f), brass);
            Cube("Sleutelsteel", staffKey.transform, new Vector3(.034f, -.025f, -.006f), new Vector3(.018f, .085f, .027f), brass)
                .transform.localRotation = Quaternion.Euler(0, 0, 45);
            HitArea("Sleutel oppakken", staffKey.transform, Vector3.zero, new Vector3(.24f, .18f, .14f), ActionAt.StaffKey);
        }

        private void BuildStaffGlass120(Transform pivot, Rect aperture)
        {
            // Mottled, gently frosted glass rather than the old high-contrast
            // speckle texture. The visible faces occupy a single plane, with
            // opposite winding so only one face is rendered from either side.
            const int size=96;
            var texture=new Texture2D(size,size,TextureFormat.RGB24,true);
            texture.name="Soft staff-door frost";
            texture.wrapMode=TextureWrapMode.Clamp;
            texture.filterMode=FilterMode.Bilinear;
            var pixels=new Color32[size*size];
            for(int y=0;y<size;y++)
            for(int x=0;x<size;x++)
            {
                float broad=Mathf.PerlinNoise(17f+x*.043f,31f+y*.043f);
                float fine=Mathf.PerlinNoise(51f+x*.22f,12f+y*.22f);
                byte tone=(byte)Mathf.RoundToInt(190f+30f*broad+8f*fine);
                pixels[y*size+x]=new Color32(tone,tone,tone,255);
            }
            texture.SetPixels32(pixels); texture.Apply(true,true);
            runtimeAssets.Add(texture);
            frostedPane.mainTexture=texture;
            frostedPane.SetFloat("_Glossiness",.27f);

            // Embed the edge of the glass into the rebate; no uncovered slit
            // between timber and glass, and no second overlapping transparent cube.
            var glass=Node("Matglas personeelsdeur",pivot,new Vector3(aperture.center.x,aperture.center.y,0f));
            float w=aperture.width+.018f,h=aperture.height+.018f;
            Vector3 a=new Vector3(-w*.5f,-h*.5f,0f),b=new Vector3(w*.5f,-h*.5f,0f),
                c=new Vector3(w*.5f,h*.5f,0f),d=new Vector3(-w*.5f,h*.5f,0f);
            var mesh=new Mesh {name="Single seated frosted pane"};
            mesh.vertices=new[] {a,b,c,d,a,b,c,d};
            mesh.uv=new[] {Vector2.zero,Vector2.right,Vector2.one,Vector2.up,
                Vector2.zero,Vector2.right,Vector2.one,Vector2.up};
            mesh.triangles=new[] {0,1,2,0,2,3,4,6,5,4,7,6};
            mesh.RecalculateNormals(); mesh.RecalculateTangents(); mesh.RecalculateBounds();
            runtimeAssets.Add(mesh);
            glass.AddComponent<MeshFilter>().sharedMesh=mesh;
            var renderer=glass.AddComponent<MeshRenderer>();
            renderer.sharedMaterial=frostedPane;
            renderer.shadowCastingMode=ShadowCastingMode.Off;
            renderer.receiveShadows=false;
            glass.AddComponent<BoxCollider>().size=new Vector3(w,h,.026f);
        }

        private void BuildStreet()
        {
            BuildVillageBlock();
            BuildArrivalExterior();
            BuildPuddles();
            var random = new System.Random(563);
            Material rainInk = Glazing(new Color(.57f, .67f, .68f, .16f), .64f);
            for (int i = 0; i < 390; i++)
            {
                float x = i < 280 ? -4.2f + (float)random.NextDouble() * 9.6f : 4.78f + (float)random.NextDouble() * 2.5f;
                float y = (float)random.NextDouble() * 6.65f;
                float z = i < 280 ? 4.99f + (float)random.NextDouble() * 7.6f : -5.42f + (float)random.NextDouble() * 10.6f;
                Transform streak = Cube("Regen", room.transform, new Vector3(x, y, z),
                    new Vector3(.0019f, .057f + (float)random.NextDouble() * .13f, .0019f), rainInk).transform;
                streak.localRotation = Quaternion.Euler(0, 0, 8);
                streak.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
                rain.Add(streak);
            }
        }

        private void BuildPuddles()
        {
            const int sides = 30;
            Material water = MakeMaterial(new Color32(37, 43, 43, 255), .95f, metal: .39f);
            var random = new System.Random(313);
            for (int puddle = 0; puddle < 14; puddle++)
            {
                float x = -4.8f + (float)random.NextDouble() * 10.9f;
                float z = 6.88f + (float)random.NextDouble() * 3.85f;
                float width = .19f + (float)random.NextDouble() * .58f;
                float depth = .10f + (float)random.NextDouble() * .38f;
                var vertices = new Vector3[sides + 1];
                var triangles = new int[sides * 3];
                for (int i = 0; i < sides; i++)
                {
                    float theta = i * Mathf.PI * 2f / sides;
                    float bank = .86f + Mathf.Sin(theta * 3 + puddle) * .12f + Mathf.Sin(theta * 7) * .057f;
                    vertices[i + 1] = new Vector3(Mathf.Cos(theta) * width * bank, 0, Mathf.Sin(theta) * depth * bank);
                    triangles[i * 3 + 1] = (i + 1) % sides + 1;
                    triangles[i * 3 + 2] = i + 1;
                }
                var mesh = new Mesh { name = "Onregelmatige regenplas", vertices = vertices, triangles = triangles };
                mesh.RecalculateNormals();
                runtimeAssets.Add(mesh);
                GameObject puddleObject = Node("Regenplas", room.transform, new Vector3(x, -.010f, z));
                puddleObject.AddComponent<MeshFilter>().sharedMesh = mesh;
                puddleObject.AddComponent<MeshRenderer>().sharedMaterial = water;
            }
        }

        private void ResetClosures()
        {
            hasStaffKey = true;
            staffKey.SetActive(false);
            customerDoorUntil = customerKnockAt = 0;
            ResetDoorVoice(frontVoice);
            ResetDoorVoice(staffVoice);
            ResetClosure(frontDoor);
            ResetClosure(staff);
        }

        private void BuildLockFlag(Closure closure)
        {
            GameObject flag = Cube("Mechanical lock indicator", closure.Bolt, new Vector3(0, 0, -.041f),
                new Vector3(.032f, .038f, .013f), unlockedHardware);
            closure.LockFlag = flag.GetComponent<Renderer>();
        }

        private void ResetClosure(Closure closure)
        {
            closure.Open = closure.Locked = false;
            closure.Position = closure.Rattle = closure.BoltAmount = closure.UseUntil = 0;
            closure.Pivot.localRotation = Quaternion.Euler(0, closure.ClosedYaw, 0);
            closure.Handle.localRotation = Quaternion.identity;
            closure.Bolt.localPosition = closure.BoltRest;
            closure.LockFlag.sharedMaterial = unlockedHardware;
        }

        private void AnimateClosures()
        {
            AnimateClosure(frontDoor, Time.time < customerDoorUntil);
            AnimateClosure(staff, false);
        }

        private void AnimateClosure(Closure closure, bool byCustomer)
        {
            float desired = closure.Open || (byCustomer && !closure.Locked) ? closure.Angle : 0;
            float previousAngle = closure.Position;
            closure.Position = Mathf.MoveTowards(closure.Position, desired, Time.deltaTime * 198f);
            SoundDoorMovement(closure == frontDoor ? frontVoice : staffVoice, previousAngle, closure.Position);
            float rattle = Mathf.Clamp01(closure.Rattle - Time.time);
            closure.Pivot.localRotation = Quaternion.Euler(0,
                closure.ClosedYaw + closure.Position + Mathf.Sin(Time.time * 41f) * rattle * (closure.Locked ? 1.2f : 4.3f), 0);
            float handlePush = Mathf.Sin(Mathf.Clamp01((closure.UseUntil - Time.time) / .29f) * Mathf.PI) * -25f;
            closure.Handle.localRotation = Quaternion.Euler(0, 0, handlePush + Mathf.Sin(Time.time * 26f) * rattle * 29f);
            closure.BoltAmount = Mathf.MoveTowards(closure.BoltAmount, closure.Locked ? 1f : 0f, Time.deltaTime * 6f);
            closure.Bolt.localPosition = closure.BoltRest + Vector3.right * (closure.BoltAmount * closure.Throw);
            closure.LockFlag.sharedMaterial = closure.BoltAmount > .5f ? lockedHardware : unlockedHardware;
        }

        private void UseFrontDoor(bool bolt)
        {
            if (bolt)
            {
                if (controller.transform.position.z > 4.61f)
                {
                    Say("The bolt is on the inside.", 2f);
                    return;
                }
                if (!frontDoor.Shut || Time.time < customerDoorUntil)
                {
                    Say("Close the front door first.", 2f);
                    return;
                }
                frontDoor.Locked = !frontDoor.Locked;
                Say(frontDoor.Locked ? "Bolt engaged." : "Bolt released.", 1.45f);
            }
            else
            {
                if (frontDoor.Locked)
                {
                    Say("The bolt is engaged.", 2f);
                    return;
                }
                bool wasOpen = frontDoor.Open || Time.time < customerDoorUntil;
                customerDoorUntil = 0;
                frontDoor.UseUntil = Time.time + .29f;
                frontDoor.Open = !wasOpen;
            }
            if (bolt) effects.PlayOneShot(latch, .40f);
        }

        private void UseOutsideKey(int index)
        {
            Closure door = index == 0 ? frontDoor : staff;
            if (!door.Shut || index == 0 && Time.time < customerDoorUntil)
            {
                Say("Close the door first.", 2f);
                return;
            }
            door.Locked = !door.Locked;
            effects.PlayOneShot(latch, .43f);
            Say(door.Locked ? "Door locked." : "Door unlocked.", 1.9f);
        }

        private void UseStaff(bool bolt)
        {
            if (bolt)
            {
                if (!InBooth) return;
                if (!staff.Shut)
                {
                    Say("Close the staff door first.", 2f);
                    return;
                }
                staff.Locked = !staff.Locked;
                Say(staff.Locked ? "Staff door bolted." : "Staff bolt released.", 1.45f);
            }
            else
            {
                if (staff.Locked && !InBooth && !hasStaffKey)
                {
                    Say("The staff door needs a key.", 2f);
                    return;
                }
                if (staff.Locked)
                {
                    if (InBooth)
                    {
                        Say("Release the inside bolt first.", 2f);
                        return;
                    }
                    staff.Locked = false;
                }
                staff.UseUntil = Time.time + .29f;
                staff.Open = !staff.Open;
            }
            if (bolt) effects.PlayOneShot(latch, .44f);
        }
    }
}
