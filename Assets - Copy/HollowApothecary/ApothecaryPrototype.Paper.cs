using UnityEngine;
using UnityEngine.Rendering;

namespace HollowApothecary
{
    public sealed partial class ApothecaryPrototype
    {
        private sealed class SheetObject
        {
            public GameObject Root;
            public Renderer Surface;
            public Collider Target;
            public Vector3 DeskPosition;
            public int Slot;
        }

        private const int VisitSheetSlot = 3, HeldPaperLayer = 8;
        private readonly SheetObject[] sheets = new SheetObject[4];
        private Mesh paperMesh;
        private Material prescriptionPaper;
        private SheetObject heldSheet, litSheet;
        private Transform lampSlot;
        private Light paperLight;
        private float sheetYaw, sheetPitch;
        private bool sheetFlipped, deskLampOn = true;
        private static readonly Vector3 PaperDesk = new Vector3(-.45f, 1.164f, -.185f);

        private void BuildPaperInspection()
        {
            // All prescriptions use the same matte stock; paper colour is not evidence.
            prescriptionPaper = MakeMaterial(new Color32(214, 209, 195, 255), .05f, PaperTexture());
            paperMesh = SheetMesh();

            Vector3 at = new Vector3(.459f, 1.159f, -.150f);
            Transform lamp = Node("Bureaulamp voor papier", room.transform, at).transform;
            Shape("Bureaulamp voet", PrimitiveType.Cylinder, lamp, new Vector3(0, .011f, .094f),
                new Vector3(.234f, .016f, .204f), iron);
            Cube("Bureaulamp stang", lamp, new Vector3(.071f, .163f, .102f), new Vector3(.027f, .315f, .027f), brass);
            Shape("Groene bureaulampkap", PrimitiveType.Sphere, lamp, new Vector3(0, .329f, .049f),
                new Vector3(.278f, .120f, .195f), painted);
            Shape("Milk glass diffuser", PrimitiveType.Sphere, lamp, new Vector3(0, .285f, .037f),
                new Vector3(.182f, .018f, .121f), MainsGlow);
            var switchPlate = Cube("Bureaulamp knop", lamp, new Vector3(.105f, .033f, -.139f),
                new Vector3(.092f, .038f, .10f), brass);
            Register(switchPlate, ActionAt.PaperLamp);
            lampSlot = Node("Papiertest sleuf", lamp, new Vector3(0, .155f, -.075f)).transform;
            HitArea("Bureaulamp inspectiepunt", lamp, new Vector3(0, .173f, -.095f),
                new Vector3(.251f, .310f, .054f), ActionAt.PaperLamp);
            paperLight = PutLight("Green desk lamp downlight", LightType.Spot, at + new Vector3(0, .259f, .041f),
                new Color32(255, 214, 148, 255), 1.35f, 1.25f);
            paperLight.transform.LookAt(at + new Vector3(-.10f, 0, -.21f));
            paperLight.spotAngle = 105f;
            paperLight.innerSpotAngle = 48f;
            SetContactShadows(paperLight, .035f);

        }

        private Texture2D PaperTexture()
        {
            const int size = 256;
            var texture = new Texture2D(size, size, TextureFormat.RGB24, true);
            texture.name = "Ordinary prescription paper";
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                byte tone = (byte)(230 + 13 * Mathf.PerlinNoise(x * .11f, y * .14f));
                pixels[y * size + x] = new Color32(tone, tone, tone, 255);
            }
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.SetPixels32(pixels);
            texture.Apply(true, true);
            runtimeAssets.Add(texture);
            return texture;
        }

        private void PresentPaper(Visit visit)
        {
            ClearVisitSheet();
            if (visit.Rx == null) return;
            // The physical document uses its own original contents, not the result of the database lookup.
            Prescription rx = ApothecaryShift.FindPrescription(visit.Name, visit.MedicineCode);
            if (rx == null) return;
            Medicine medicine = System.Array.Find(ApothecaryShift.Medicines, item => item.Code == rx.Code);
            string date = visit.ForgedDate ? "11/14/1998" : rx.DateIssued;
            sheets[VisitSheetSlot] = BuildSheet(VisitSheetSlot, PaperDesk, rx.Practice, visit, rx, date, medicine);
        }

        private SheetObject BuildSheet(int slot, Vector3 position, Practice issuer,
            Visit visit, Prescription rx, string date, Medicine medicine)
        {
            var sheet = new SheetObject
            {
                DeskPosition = position, Slot = slot,
                Root = Node("Prescription " + visit.Rx, room.transform, position)
            };
            var surface = Node("Dubbelzijdig vel", sheet.Root.transform, Vector3.zero);
            surface.AddComponent<MeshFilter>().sharedMesh = paperMesh;
            sheet.Surface = surface.AddComponent<MeshRenderer>();
            sheet.Surface.sharedMaterial = prescriptionPaper;
            sheet.Surface.shadowCastingMode = ShadowCastingMode.Off;
            sheet.Surface.receiveShadows = false;
            Color ink = Color.black;
            Color mutedInk = Color.black;
            Transform print = sheet.Root.transform;
            PrintField(print, -.091f, .118f, "PRESCRIPTION", .027f, ink, FontStyle.Bold);
            PrintField(print, -.091f, .098f, issuer.Name, .013f, mutedInk);
            Cube("Rule below the prescription header", print, new Vector3(0f, .086f, -.00143f),
                new Vector3(.181f, .0009f, .00015f), paintLabel);

            PrintField(print, -.091f, .068f, "Prescription number", .0123f, mutedInk);
            PrintField(print, .025f, .068f, "Date issued", .0123f, mutedInk);
            PrintField(print, -.091f, .050f, visit.Rx, .021f, ink, FontStyle.Bold);
            PrintField(print, .025f, .050f, date, .015f, ink, FontStyle.Bold);

            PrintField(print, -.091f, .023f, "Patient name", .0123f, mutedInk);
            PrintField(print, .025f, .023f, "Patient ID", .0123f, mutedInk);
            PrintField(print, -.091f, .006f, visit.PrintedName, .017f, ink, FontStyle.Bold);
            PrintField(print, .025f, .006f, rx.PatientId, .015f, ink);

            PrintField(print, -.091f, -.021f, "Medication", .0123f, mutedInk);
            PrintField(print, -.091f, -.040f, medicine.Name + "    " + medicine.Code, .019f, ink, FontStyle.Bold);
            PrintField(print, -.091f, -.059f, "Strength: " + rx.Strength + "     Qty: " + rx.Quantity, .0123f, ink);
            PrintField(print, -.091f, -.076f, "Directions: " + rx.Directions, .0128f, ink);

            PrintField(print, -.091f, -.103f, "Prescriber  " + rx.Prescriber, .0132f, ink);
            PrintField(print, -.091f, -.122f, "ID: " + rx.PrescriberId, .0123f, mutedInk);
            PrintField(print, -.008f, -.123f, "Signature: " + rx.Prescriber, .0105f, ink, FontStyle.Italic);
            sheet.Target = HitArea("Pick up prescription " + visit.Rx, sheet.Root.transform, Vector3.zero, new Vector3(.219f, .298f, .018f),
                ActionAt.Paper, slot);
            PutSheetDown(sheet);
            return sheet;
        }

        private void PrintField(Transform parent, float x, float y, string value, float size, Color ink,
            FontStyle style = FontStyle.Normal)
        {
            TextMesh line = Sign(parent, new Vector3(x, y, -.00152f), value, size, ink);
            line.anchor = TextAnchor.MiddleLeft;
            line.alignment = TextAlignment.Left;
            line.fontStyle = style;
        }

        private Mesh SheetMesh()
        {
            const int across = 5;
            const int high = 7;
            const int face = across * high;
            var vertices = new Vector3[face * 2];
            var uv = new Vector2[vertices.Length];
            var indices = new int[(across - 1) * (high - 1) * 12];
            int next = 0;
            for (int side = 0; side < 2; side++)
            {
                int start = side * face;
                for (int y = 0; y < high; y++)
                for (int x = 0; x < across; x++)
                {
                    float u = x / (float)(across - 1), v = y / (float)(high - 1);
                    int i = start + y * across + x;
                    vertices[i] = new Vector3((u - .5f) * .211f, (v - .5f) * .291f,
                        side == 0 ? -.0013f : .0013f);
                    uv[i] = new Vector2(u, v);
                    if (x == across - 1 || y == high - 1) continue;
                    indices[next++] = i;
                    indices[next++] = side == 0 ? i + across : i + 1;
                    indices[next++] = side == 0 ? i + 1 : i + across;
                    indices[next++] = i + across + 1;
                    indices[next++] = side == 0 ? i + 1 : i + across;
                    indices[next++] = side == 0 ? i + across : i + 1;
                }
            }
            var mesh = new Mesh { name = "Papier met voor- en achterzijde", vertices = vertices, uv = uv, triangles = indices };
            mesh.RecalculateNormals();
            runtimeAssets.Add(mesh);
            return mesh;
        }

        private void PickSheet(int slot)
        {
            if (sheets[slot] == null || (slot == VisitSheetSlot && !VisitorReachable)) return;
            SheetObject sheet = sheets[slot];
            if (heldSheet == sheet || pockets[1-selectedSlot].Sheet == sheet) return;
            if (!EnsureInventorySpace()) return;
            StopItemPhysics(sheet.Root);
            if (litSheet == sheet) litSheet = null;
            SetBacklight(sheet, false);
            heldSheet = sheet;
            sheetYaw = sheetPitch = 0;
            sheetFlipped = false;
            sheet.Root.transform.SetParent(roomCamera.transform, false);
            sheet.Root.transform.localPosition = new Vector3(.054f, -.022f, .326f);
            sheet.Root.transform.localRotation = Quaternion.identity;
            sheet.Target.enabled = false;
            SetSheetLayer(sheet, HeldPaperLayer);
            effects.PlayOneShot(latch, .11f);
        }

        private void UpdateHeldSheet()
        {
            if (heldSheet == null) return;
            if (Input.GetKeyDown(KeyCode.T)) sheetFlipped = !sheetFlipped;
            if (Input.GetMouseButton(1))
            {
                sheetYaw = Mathf.Repeat(sheetYaw + Input.GetAxisRaw("Mouse X") * 4f + 180f, 360f) - 180f;
                sheetPitch = Mathf.Clamp(sheetPitch - Input.GetAxisRaw("Mouse Y") * 4f, -66f, 66f);
            }
            Transform sheet = heldSheet.Root.transform;
            sheet.localRotation = Quaternion.Slerp(sheet.localRotation,
                Quaternion.Euler(sheetPitch, sheetYaw + (sheetFlipped ? 180f : 0), 0), Time.deltaTime * 17f);
        }

        private bool CanUsePaperLamp => mainsOn && paperLight.enabled;

        private void UsePaperLamp()
        {
            if (mainsOn && heldSheet == null && litSheet == null)
            {
                deskLampOn = !deskLampOn;
                paperLight.enabled = deskLampOn;
                Say(deskLampOn ? "Desk lamp on." : "Desk lamp off.", 1.5f);
                return;
            }
            if (mainsOn && heldSheet != null && !deskLampOn)
            {
                deskLampOn = true;
                paperLight.enabled = true;
            }
            if (!CanUsePaperLamp)
            {
                if (litSheet != null && heldSheet == null) PickSheet(litSheet.Slot);
                else Say("The desk lamp has no power.", 2.5f);
                return;
            }
            if (litSheet != null)
            {
                if (heldSheet != null)
                {
                    PutSheetDown(litSheet);
                    litSheet = null;
                }
                else
                {
                    PickSheet(litSheet.Slot);
                    return;
                }
            }
            if (heldSheet == null)
            {
                Say("Pick up a prescription to read it at the desk lamp.", 2.8f);
                return;
            }

            litSheet = heldSheet;
            heldSheet = null;
            Transform sheet = litSheet.Root.transform;
            sheet.SetParent(lampSlot, false);
            sheet.localPosition = Vector3.zero;
            sheet.localRotation = Quaternion.Euler(-14, sheetFlipped ? 180 : 0, -4);
            SetSheetLayer(litSheet, 0);
            SetBacklight(litSheet, true);
            effects.PlayOneShot(latch, .25f);
        }

        private static void SetSheetLayer(SheetObject sheet, int layer)
        {
            foreach (Transform part in sheet.Root.GetComponentsInChildren<Transform>(true))
                part.gameObject.layer = layer;
        }

        private void SetBacklight(SheetObject sheet, bool backlit)
        {
            // Lamp is only a reading light now, never a document authenticity test.
            paperLight.intensity = backlit && CanUsePaperLamp ? 1.35f : 1.2f;
        }

        private void ReturnDocumentsForTerminal()
        {
            // Return both the selected and the pocketed documents; leave other
            // inventory alone. A hidden pocket document must be made visible again.
            if (heldSheet != null)
            {
                var sheet = heldSheet;
                heldSheet = null;
                PutSheetDown(sheet);
            }
            if (holdingCard) SetCardOnCounter();
            holdingCard = false;
            foreach (var pocket in pockets)
            {
                if (pocket.Sheet != null)
                {
                    var sheet = pocket.Sheet;
                    pocket.Sheet = null;
                    if (sheet.Root != null) PutSheetDown(sheet);
                }
                if (pocket.Card != null && pocket.Card == visitCard)
                {
                    visitCard.SetActive(true);
                    SetCardOnCounter();
                }
                pocket.Card = null;
            }
        }

        private void PutSheetDown(SheetObject sheet)
        {
            sheet.Root.SetActive(true);
            Transform item = sheet.Root.transform;
            item.SetParent(room.transform, false);
            item.localPosition = sheet.DeskPosition;
            item.localRotation = sheet.Slot == VisitSheetSlot
                ? Quaternion.Euler(90, 5, 0) : Quaternion.Euler(-6, -6, (sheet.Slot - 1) * -9);
            item.localScale = Vector3.one;
            sheet.Target.enabled = true;
            SetSheetLayer(sheet, 0);
            SetBacklight(sheet, false);
        }

        private void ClearVisitSheet()
        {
            SheetObject sheet = sheets[VisitSheetSlot];
            if (sheet == null) return;
            if (heldSheet == sheet) heldSheet = null;
            foreach (var pocket in pockets) if (pocket.Sheet == sheet) pocket.Sheet = null;
            if (litSheet == sheet)
            {
                litSheet = null;
                paperLight.intensity = 1.2f;
            }
            targets.Remove(sheet.Target);
            sheet.Root.SetActive(false);
            Destroy(sheet.Root);
            sheets[VisitSheetSlot] = null;
        }

        private void ResetSheets()
        {
            ClearVisitSheet();
            if (litSheet != null) PutSheetDown(litSheet);
            litSheet = null;
        }
    }
}
