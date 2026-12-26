using System.Collections.Generic;
using UnityEngine;

namespace HollowApothecary
{
    public sealed partial class ApothecaryPrototype
    {
        private const float CrtWidth = .640f, CrtHeight = .315f, CrtPixelsX = 880f, CrtPixelsY = 432f;
        private const int CrtRows = 8;
        private static readonly Color CrtBright = new Color32(179, 236, 171, 255);
        private static readonly Color CrtDim = new Color32(118, 166, 119, 255);
        private static readonly Color CrtAlert = new Color32(245, 204, 139, 255);
        private static readonly Rect[] CrtTabs =
        {
            new Rect(16, 55, 175, 41), new Rect(196, 55, 175, 41),
            new Rect(376, 55, 175, 41), new Rect(556, 55, 185, 41)
        };
        private static readonly Rect CrtBack = new Rect(746, 55, 118, 41);
        private static readonly Rect CrtField = new Rect(17, 114, 846, 43);
        private readonly TextMesh[] crtRows = new TextMesh[CrtRows];
        private readonly MeshRenderer[] tabPanels = new MeshRenderer[CrtTabs.Length];
        private readonly List<int> terminalMatches = new List<int>();
        private Transform terminalDisplay, terminalField;
        private Font terminalFont;
        private Material terminalInk, terminalBox, terminalSelected, terminalCanvas;
        private TextMesh terminalHeader;
        private readonly TextMesh[] terminalTabs91 = new TextMesh[CrtTabs.Length];
        private bool wasOnBackup91;
        private bool OnBackup => !shopSwitch || MainsOff;
        private TextMesh terminalFuel, terminalQuota, terminalSubhead, terminalQueryLabel, terminalScrollLabel;
        private string terminalMedicineQuery = "", terminalRxQuery = "";
        private int terminalTab, terminalOffset;
        private bool terminalTyping;
        private float refreshTerminalAt, terminalView;
        private TerminalFocus119 terminalFocus119;

        // A later background scare can use this while the live pharmacist's view
        // is engaged. It does not change the timing of any existing horror events.
        internal bool TerminalFocusActive119 => screen == ScreenAt.Computer && !pause100 &&
            !ShadowAttackActive && !Breach73 && !Falling111 && !OnTitle;
        private bool TerminalBackgroundScareReady119 => TerminalFocusActive119 && terminalView >= .95f;

        private void BuildPhysicalTerminal(Transform terminal)
        {
            terminalDisplay = Node("Interactive CRT phosphor", terminal, new Vector3(0, .38f, -.250f)).transform;
            terminalCanvas = TerminalMaterial("CRT black level", new Color32(7, 24, 16, 255));
            terminalBox = TerminalMaterial("CRT key", new Color32(20, 54, 33, 255));
            terminalSelected = TerminalMaterial("Selected CRT key", new Color32(43, 82, 50, 255));
            terminalInk = new Material(Resources.Load<Shader>("FrontLettering"));
            runtimeAssets.Add(terminalInk);
            terminalFont = Resources.Load<Font>("Typography/NotoSansMono-Regular");
            if (terminalFont == null) terminalFont = worldFont;
            terminalInk.mainTexture = terminalFont.material.mainTexture;

            PanelOnCrt("Phosphor background", new Rect(0, 0, CrtPixelsX, CrtPixelsY), terminalCanvas, .0011f);
            terminalHeader = PlaceCrtText(19, 15, "PHARMACY REGISTER", 21, CrtBright);
            terminalFuel = PlaceCrtText(548, 15, "", 18, CrtBright);
            terminalQuota = PlaceCrtText(19, 38, "", 17, CrtBright);
            string[] tabs = { "Medicines", "Prescription", "Rating", "Supplies" };
            for (int i = 0; i < tabs.Length; i++)
            {
                tabPanels[i] = PanelOnCrt(tabs[i], CrtTabs[i], terminalBox, .0019f);
                terminalTabs91[i] = PlaceCrtText(CrtTabs[i].x + 12, 75.5f, tabs[i], 18, CrtBright);
            }
            PanelOnCrt("Return to the pharmacy", CrtBack, terminalBox, .0019f);
            PlaceCrtText(760, 75.5f, "Esc Back", 17, CrtBright);
            terminalField = PanelOnCrt("Keyboard input line", CrtField, terminalBox, .0019f).transform;
            terminalQueryLabel = PlaceCrtText(30, 135f, "", 20, CrtBright);
            terminalSubhead = PlaceCrtText(20, 177, "", 16, CrtDim);
            for (int i = 0; i < crtRows.Length; i++)
                crtRows[i] = PlaceCrtText(20, 210 + i * 25, "", 17, CrtBright);
            terminalScrollLabel = PlaceCrtText(20, 416, "", 15, CrtDim);
            BuildSupplyScreen();
            terminalDisplay.gameObject.SetActive(false);
        }

        private Material TerminalMaterial(string title, Color tint)
        {
            var material = new Material(terminalShader77) { name = title, color = tint };
            runtimeAssets.Add(material);
            return material;
        }

        private static Vector3 CrtPoint(Vector2 pixel, float depth) => new Vector3(
            (pixel.x / CrtPixelsX - .5f) * CrtWidth, (.5f - pixel.y / CrtPixelsY) * CrtHeight, -depth);

        private MeshRenderer PanelOnCrt(string title, Rect screenRect, Material tint, float depth)
        {
            return Cube(title, terminalDisplay, CrtPoint(screenRect.center, depth),
                new Vector3(screenRect.width * CrtWidth / CrtPixelsX, screenRect.height * CrtHeight / CrtPixelsY, .0005f),
                tint).GetComponent<MeshRenderer>();
        }

        private TextMesh PlaceCrtText(float x, float y, string text, float size, Color tint)
        {
            TextMesh label = Sign(terminalDisplay, CrtPoint(new Vector2(x, y), .0029f), text, size * .00113f, tint);
            label.font = terminalFont;
            label.anchor = TextAnchor.MiddleLeft;
            label.alignment = TextAlignment.Left;
            label.GetComponent<MeshRenderer>().sharedMaterial = terminalInk;
            return label;
        }

        private void ResetTerminal()
        {
            ResetCrawler127();
            terminalTab = terminalOffset = 0;
            terminalMedicineQuery = terminalRxQuery = "";
            terminalTyping = false;
            terminalView = 0f;
            StopTerminalFocus119();
            refreshTerminalAt = 0f;

            supplyFeedbackUntil = 0f;
            auditScroll = Vector2.zero;
            if (terminalDisplay != null) RefreshPhysicalTerminal();
        }

        private void OpenPhysicalTerminal()
        {
            ReturnDocumentsForTerminal();
            if (OnBackup) { terminalTab = SupplyTab; terminalOffset = 0; }
            terminalTyping = terminalTab < 2;
            terminalView = 0;
            SetScreen(ScreenAt.Computer);
            RefreshPhysicalTerminal();
            effects.PlayOneShot(latch, .28f);
        }

        private void RestoreFromTerminal()
        {
            HideCrawler127();
            terminalView = 0f;
            terminalTyping = false;
            StopTerminalFocus119();
            roomCamera.transform.localPosition = Vector3.up * 1.66f;
            roomCamera.transform.localRotation = Quaternion.Euler(pitch, 0f, 0f);
            roomCamera.fieldOfView = 62f;
        }

        private void StopTerminalFocus119()
        {
            if (terminalFocus119 != null) terminalFocus119.enabled = false;
        }

        private void UpdateTerminalFocus119(float focusDepth, float strength)
        {
            if (terminalFocus119 == null)
                terminalFocus119 = roomCamera.gameObject.AddComponent<TerminalFocus119>();
            terminalFocus119.SetFocus(this, focusDepth, strength);
            terminalFocus119.enabled = true;
        }

        private void UpdateTerminalView()
        {
            if (screen != ScreenAt.Computer)
            {
                StopTerminalFocus119();
                if (Time.time >= refreshTerminalAt)
                {
                    RefreshPhysicalTerminal();
                    refreshTerminalAt = Time.time + .75f;
                }
                return;
            }
            Transform camera = roomCamera.transform;
            terminalView = Mathf.MoveTowards(terminalView, 1f, Time.deltaTime * 2.75f);
            float blend = Mathf.SmoothStep(0f, 1f, terminalView);
            Vector3 eye = controller.transform.TransformPoint(Vector3.up * 1.66f);
            // Keep the actual CRT casing and the live room in frame, rather than
            // filling the entire view with phosphor. A minimum vertical field
            // preserves legibility at ultrawide aspect ratios; a horizontal
            // minimum prevents the casing clipping at narrower resolutions.
            const float closeFov = 51f;
            float viewHeight = Mathf.Max(.80f, 1.24f / Mathf.Max(.6f, roomCamera.aspect));
            float opticDepth = viewHeight / (2f * Mathf.Tan(closeFov * .5f * Mathf.Deg2Rad));
            Vector3 focusedEye = terminalDisplay.position - terminalDisplay.forward * opticDepth +
                terminalDisplay.up * .105f;
            Vector3 focusedAt = terminalDisplay.position + terminalDisplay.up * .075f;
            camera.position = Vector3.Lerp(eye, focusedEye, blend);
            Quaternion resting = controller.transform.rotation * Quaternion.Euler(pitch, 0, 0);
            camera.rotation = Quaternion.Slerp(resting,
                Quaternion.LookRotation(focusedAt - focusedEye, terminalDisplay.up), blend);
            roomCamera.fieldOfView = Mathf.Lerp(62f, closeFov, blend);

            // Focus uses the same physical screen and camera as the real pointer.
            // Only the background softens, with a smooth focus pull on entry.
            float focusDepth = Vector3.Dot(terminalDisplay.position - camera.position, camera.forward);
            float focusStrength = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.30f, .94f, blend));
            UpdateTerminalFocus119(focusDepth, focusStrength);
            TickCrawler127();

            bool changed = false;
            if (terminalView > .67f && CrtPointer(out Vector2 cursor))
            {
                if (Input.GetMouseButtonDown(0))
                {
                    if (CrtBack.Contains(cursor)) { SetScreen(ScreenAt.None); return; }
                    for (int i = 0; i < CrtTabs.Length; i++)
                    {
                        if ((OnBackup && i != SupplyTab) || !CrtTabs[i].Contains(cursor)) continue;
                        terminalTab = i;
                        terminalOffset = 0;
                        terminalTyping = i < 2;
                        changed = true;
                        effects.PlayOneShot(latch, .14f);
                        break;
                    }
                    if (terminalTab < 2 && CrtField.Contains(cursor)) terminalTyping = true;
                    if (terminalTab == SupplyTab && HandleSupplyClick(cursor)) changed = true;
                }
                float wheel = Input.mouseScrollDelta.y;
                if (Mathf.Abs(wheel) > .05f)
                {
                    terminalOffset = Mathf.Max(0, terminalOffset - (int)Mathf.Sign(wheel));
                    changed = true;
                }
            }

            if (terminalView > .67f && terminalTyping && terminalTab < 2)
            {
                string query = terminalTab == 0 ? terminalMedicineQuery : terminalRxQuery;
                string revised = ReadTerminalKeys(query);
                if (revised != query)
                {
                    if (terminalTab == 0) terminalMedicineQuery = revised;
                    else terminalRxQuery = revised;
                    terminalOffset = 0;
                    changed = true;
                }
            }
            if (changed || Time.time >= refreshTerminalAt) RefreshPhysicalTerminal();
        }

        private bool CrtPointer(out Vector2 pixel)
        {
            pixel = Vector2.zero;
            return CrtPointerAt119(Input.mousePosition, out pixel);
        }

        private bool CrtPointerAt119(Vector3 screenPosition, out Vector2 pixel)
        {
            pixel = Vector2.zero;
            var plane = new Plane(-terminalDisplay.forward, terminalDisplay.position);
            Ray ray = roomCamera.ScreenPointToRay(screenPosition);
            if (!plane.Raycast(ray, out float distance)) return false;
            Vector3 local = terminalDisplay.InverseTransformPoint(ray.GetPoint(distance));
            pixel = new Vector2((.5f + local.x / CrtWidth) * CrtPixelsX,
                (.5f - local.y / CrtHeight) * CrtPixelsY);
            return pixel.x >= 0f && pixel.x <= CrtPixelsX && pixel.y >= 0f && pixel.y <= CrtPixelsY;
        }

#if UNITY_EDITOR
        [UnityEditor.MenuItem("Hollow Apothecary/Check Hotfix 119 terminal focus in Play Mode")]
        private static void CheckTerminal119Editor()
        {
            var game = UnityEngine.Object.FindFirstObjectByType<ApothecaryPrototype>();
            if (!Application.isPlaying || game == null || !game.TerminalBackgroundScareReady119)
            {
                Debug.LogWarning("Open the computer in Play Mode and wait until the camera stops moving.");
                return;
            }
            if (game.terminalFocus119 == null || !game.terminalFocus119.enabled ||
                !game.terminalFocus119.Ready)
                throw new System.InvalidOperationException("Terminal focus shader is not active.");
            // Projection and click coordinates are tested against the physical screen.
            foreach (Vector2 expected in new[] { new Vector2(32,32), new Vector2(848,400),
                new Vector2(440,216), new Vector2(219,75) })
            {
                Vector3 world = game.terminalDisplay.TransformPoint(CrtPoint(expected,0));
                Vector3 viewport = game.roomCamera.WorldToViewportPoint(world);
                Vector3 pointer = game.roomCamera.WorldToScreenPoint(world);
                if (viewport.z <= 0f || viewport.x <= 0f || viewport.x >= 1f ||
                    viewport.y <= 0f || viewport.y >= 1f ||
                    !game.CrtPointerAt119(pointer,out Vector2 actual) ||
                    Vector2.Distance(actual,expected) > .25f)
                    throw new System.InvalidOperationException("Terminal projection / pointer mismatch: " + expected);
            }
            Debug.Log("Hotfix 119 terminal focus, live screen framing and pointer checks passed.");
        }
#endif

        private static string ReadTerminalKeys(string value)
        {
            bool shortcut = Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl) ||
                Input.GetKey(KeyCode.LeftCommand) || Input.GetKey(KeyCode.RightCommand);
            if (shortcut && Input.GetKeyDown(KeyCode.A)) return "";
            string incoming = shortcut ? (Input.GetKeyDown(KeyCode.V) ? GUIUtility.systemCopyBuffer : "") : Input.inputString;
            foreach (char character in incoming)
            {
                if (character == '\b')
                {
                    if (value.Length > 0) value = value.Substring(0, value.Length - 1);
                }
                else if (value.Length < 38 && (char.IsLetterOrDigit(character) || character == ' ' || character == '-'))
                    value += character;
            }
            return value;
        }

        private void RefreshPhysicalTerminal()
        {
            refreshTerminalAt = Time.time + .22f;
            bool backup = OnBackup;
            if (backup)
            {
                if (terminalTab != SupplyTab) terminalOffset = 0;
                terminalTab = SupplyTab;
                terminalTyping = false;
            }
            else if (wasOnBackup91 && screen != ScreenAt.Computer)
            {
                terminalTab = terminalOffset = 0;
            }
            wasOnBackup91 = backup;
            terminalHeader.text = backup ? "EMERGENCY POWER" : "PHARMACY REGISTER";
            terminalHeader.color = backup ? (Color)new Color32(246,76,58,255) : CrtBright;
            terminalCanvas.color = backup ? new Color32(4,9,7,255) : new Color32(7,24,16,255);
            terminalBox.color = backup ? new Color32(11,28,21,255) : new Color32(20,54,33,255);
            for (int i=0; i<CrtTabs.Length; ++i)
            {
                bool show = !backup || i == SupplyTab;
                terminalTabs91[i].gameObject.SetActive(show);
                tabPanels[i].gameObject.SetActive(show);
            }
            terminalFuel.text = "FUEL " + shift.Supply.Gauge + "%   " + shift.NightDate;
            terminalFuel.color = shift.Supply.Gauge <= GeneratorSupply.WarningLevel ? CrtAlert : CrtBright;
            terminalQuota.text = shift.QuotaCents == 0 ? "QUOTA: NONE TONIGHT" :
                "QUOTA: " + Dollars(shift.QuotaCents) + (shift.QuotaMet ? "  /  MET" :
                    "  /  REMAINING: " + Dollars(shift.QuotaRemainingCents));
            terminalQuota.color = shift.QuotaMet ? CrtBright : CrtAlert;
            for (int i = 0; i < tabPanels.Length; i++)
                tabPanels[i].sharedMaterial = i == terminalTab ? terminalSelected : terminalBox;
            terminalField.gameObject.SetActive(terminalTab < 2);
            terminalQueryLabel.gameObject.SetActive(terminalTab < 2);
            for (int i = 0; i < crtRows.Length; i++) { crtRows[i].text = ""; crtRows[i].color = CrtBright; }
            terminalScrollLabel.text = "";
            RefreshSupplyControls();
            if (terminalTab == 0) DrawCrtMedicines();
            else if (terminalTab == 1) DrawCrtPrescription();
            else if (terminalTab == SupplyTab) DrawCrtSupplies();
            else DrawCrtRating();
        }

        private void DrawCrtMedicines()
        {
            terminalQueryLabel.text = terminalMedicineQuery.Length > 0 ? terminalMedicineQuery + "_" :
                (screen == ScreenAt.Computer ? "Type a symptom, name or shelf code" : "Click the monitor to use");
            terminalSubhead.text = "MEDICINE DIRECTORY    /    USE, PRESCRIPTION REQUIREMENT AND STOCK";
            terminalMatches.Clear();
            for (int i = 0; i < ApothecaryShift.Medicines.Length; i++)
            {
                Medicine med = ApothecaryShift.Medicines[i];
                string words = med.Name + " " + med.Code + " " + med.Symptom + " " + med.SearchTerms + " " + med.Mark + " " + med.ColorName;
                if (!string.IsNullOrWhiteSpace(terminalMedicineQuery) && !MatchesQuery(terminalMedicineQuery, words)) continue;
                terminalMatches.Add(i);
                if (i == 0 && screen == ScreenAt.Computer && !string.IsNullOrWhiteSpace(terminalMedicineQuery))
                    trainingSearched = true;
            }
            const int itemsPerPage = CrtRows / 2;
            terminalOffset = Mathf.Clamp(terminalOffset, 0, Mathf.Max(0, terminalMatches.Count - itemsPerPage));
            for (int row = 0; row < itemsPerPage && row + terminalOffset < terminalMatches.Count; row++)
            {
                int i = terminalMatches[row + terminalOffset];
                Medicine item = ApothecaryShift.Medicines[i];
                string shelf = (i < 6 ? "A" : "B") + (i % 6 + 1);
                int onShelf = shift.ShelfCount(i);
                int inReserve = shift.ReserveCount(i) + delivery[i];
                crtRows[row * 2].text = item.Code + "  " + item.Name + "    " + shelf + "   " +
                    onShelf + " shelf / " + inReserve + " reserve   " + Dollars(item.PriceCents);
                crtRows[row * 2 + 1].text = "    " + item.Symptom + "    /    " +
                    (item.Prescription ? "Prescription required" : "No prescription needed");
                crtRows[row * 2 + 1].color = CrtDim;
                if (onShelf == 0) crtRows[row * 2].color = CrtAlert;
            }
            if (terminalMatches.Count == 0) crtRows[0].text = "No matching medicines";
            if (terminalMatches.Count > itemsPerPage) terminalScrollLabel.text =
                "Scroll for more    " + (terminalOffset + 1) + "-" +
                    Mathf.Min(terminalOffset + itemsPerPage, terminalMatches.Count) + " of " + terminalMatches.Count;
        }

        private void DrawCrtPrescription()
        {
            terminalQueryLabel.text = terminalRxQuery.Length > 0 ? terminalRxQuery + "_" : "Type the prescription number";
            terminalSubhead.text = "PRESCRIPTION FILE";
            if (string.IsNullOrWhiteSpace(terminalRxQuery)) return;
            Prescription record = ApothecaryShift.Lookup(terminalRxQuery);
            if (record == null) { crtRows[0].text = "No prescription found"; crtRows[0].color = CrtAlert; return; }
            Medicine item = System.Array.Find(ApothecaryShift.Medicines, medicine => medicine.Code == record.Code);
            crtRows[0].text = record.Id + "    Date issued " + record.DateIssued;
            crtRows[1].text = "Patient     " + record.Patient + "    " + record.PatientId;
            crtRows[2].text = "Medication  " + item.Name + "    " + item.Code + "    " + record.Strength;
            crtRows[3].text = "Directions  " + record.Directions + "    " + record.Quantity;
            crtRows[4].text = "Prescriber  " + record.Prescriber + "    " + record.PrescriberId;
            crtRows[5].text = "Signature   " + record.Prescriber;
            crtRows[6].text = "Practice    " + record.Practice.Name;
        }

        private void DrawCrtRating()
        {
            terminalSubhead.text = "STORE RATING    " + RatingText(shift.Rating) + " / 5";
            terminalOffset = Mathf.Clamp(terminalOffset, 0, Mathf.Max(0, shift.Reviews.Count - 4));
            if (shift.Reviews.Count == 0) crtRows[0].text = "No reviews have arrived yet.";
            for (int row = 0; row < 4 && row + terminalOffset < shift.Reviews.Count; row++)
            {
                string review = shift.Reviews[shift.Reviews.Count - 1 - (row + terminalOffset)];
                int wrap = review.Length > 61 ? review.LastIndexOf(' ', 61) : -1;
                crtRows[row * 2].text = wrap < 0 ? review : review.Substring(0, wrap);
                if (wrap >= 0) crtRows[row * 2 + 1].text = review.Substring(wrap + 1);
            }
            terminalScrollLabel.text = powerNotice.Length > 0 ? powerNotice :
                shift.Reviews.Count > 4 ? "Scroll for older reviews" : "";
        }
    }
}
