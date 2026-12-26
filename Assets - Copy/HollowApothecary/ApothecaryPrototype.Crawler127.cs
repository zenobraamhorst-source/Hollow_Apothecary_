using System;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;

namespace HollowApothecary
{
    // One non-interactive monster, two mutually exclusive, live world encounters.
    // The existing shadow/tentacle schedules and the actual CRT remain intact.
    public sealed partial class ApothecaryPrototype
    {
        private const float CrawlerScale127 = 1.48f;
        private const float CrawlerRoof128 = 2.985f, CrawlerFront128 = 4.405f;
        private const float CrawlerLead128 = 1.00f, CrawlerTail128 = .86f;
        private const float CrawlerWidth128 = .675f;
        private enum CrawlerMode128 { None, Terminal, Stalk, Flee, Climb, Close }
        private CrawlerMode128 crawlerMode128;
        private GameObject crawler127;
        private Mesh crawlerMesh127;
        private Material crawlerSkin129;
        private Vector3[][] crawlerVerts127, crawlerNormals127;
        private Vector3[] crawlerWorkVerts127, crawlerWorkNormals127;
        
        private bool crawlerLoadFailed127, crawlerPlayed127, crawlerForced127;
        private bool crawlerBlackoutPlayed128, crawlerBlackoutPending128, crawlerBlackoutTest128;
        private bool crawlerCustomerVent128;
        private float crawlerElapsed127, crawlerPhase128, crawlerPendingAt128, crawlerSeen128;
        private Transform crawlerGrille128;
        private Vector3 CrawlerVent128 => crawlerCustomerVent128 ? CustomerVent : StaffVent;
        private bool CrawlerDarkActive128 => crawlerMode128 >= CrawlerMode128.Stalk;
        private bool CrawlerBusy128 => crawlerMode128 != CrawlerMode128.None || crawlerBlackoutPending128;
        private bool CrawlerGameValid128 => shift != null && !shift.Aborted &&
            shift.Mode != TurnMode.Finished && !OnTitle && !Falling111 && !Breach73 && !ShadowAttackActive;
        private bool CrawlerOtherHorror128 => bloodStarted >= 0f || tentacleActive ||
            creatureWarningAt >= 0f || creatureRetreatAt >= 0f || windowCopy != null ||
            (windowShade != null && windowShade.activeSelf) || (blackShape != null && blackShape.activeSelf);
        private bool CrawlerInRoom128
        {
            get
            {
                if (controller == null) return false;
                Vector3 p = controller.transform.position;
                return Mathf.Abs(p.x) < 4.34f && p.z > -4.40f && p.z < 4.38f;
            }
        }

        private void ResetCrawler127()
        {
            CancelCrawler128();
            crawlerPlayed127 = crawlerBlackoutPlayed128 = false;
            if (shift != null && shift.Stage >= 2 && room != null) EnsureCrawler127();
        }

        // Called by RestoreFromTerminal: hide the terminal encounter before the
        // normal camera is rendered. A separate blackout encounter isn't leaked.
        private void HideCrawler127()
        {
            if (crawlerMode128 == CrawlerMode128.Terminal)
            {
                if (crawler127 != null) crawler127.SetActive(false);
                crawlerMode128 = CrawlerMode128.None;
            }
            crawlerForced127 = false;
            crawlerElapsed127 = 0f;
        }

        private void CancelCrawler128()
        {
            if (crawler127 != null) crawler127.SetActive(false);
            if (crawlerGrille128 != null)
                crawlerGrille128.localRotation = Quaternion.identity;
            crawlerGrille128 = null;
            crawlerMode128 = CrawlerMode128.None;
            crawlerForced127 = crawlerBlackoutPending128 = crawlerBlackoutTest128 = false;
            crawlerElapsed127 = crawlerPhase128 = crawlerSeen128 = 0f;
            ResetCrawlerLocomotion129();
        }

        // This is invoked on a real generator power transition, not every frame.
        // Reserve one short event before the lethal shadow scheduler can place a
        // competing apparition. A player outside the shop never reserves it.
        private void OnCrawlerPowerChanged128(bool restored)
        {
            if (restored)
            {
                crawlerBlackoutPending128 = false;
                if (CrawlerDarkActive128 && crawlerMode128 == CrawlerMode128.Stalk)
                    BeginCrawlerFlee129();
                return;
            }
            if (!firstBlackoutSeen143 || !MainsOff || !shopSwitch || !CrawlerGameValid128 || shift.Stage < 2 ||
                shift.Mode == TurnMode.Arrival || CollectionActive || !CrawlerInRoom128 ||
                screen != ScreenAt.None || CrawlerBusy128 || crawlerBlackoutPlayed128 ||
                CrawlerOtherHorror128 || SafeScareInProgress || generatorSabotage ||
                UnityEngine.Random.value >= .42f) return;
            if (!EnsureCrawler127()) return;
            crawlerBlackoutPending128 = true;
            crawlerPendingAt128 = Time.time + UnityEngine.Random.Range(.8f, 1.7f);
        }

        // LateUpdate runs even when the ordinary Update has an early exit.
        private void GuardCrawler127()
        {
            UpdateCrawlerVentView129();
            if (!CrawlerGameValid128)
            {
                if (CrawlerBusy128 || crawlerForced127) CancelCrawler128();
                return;
            }
            if (crawlerMode128 == CrawlerMode128.Terminal && !TerminalFocusActive119)
                HideCrawler127();
            if (crawlerForced127 && !TerminalFocusActive119) crawlerForced127 = false;

            if (crawlerBlackoutPending128)
            {
                if (!MainsOff || !shopSwitch || !CrawlerInRoom128 || screen != ScreenAt.None ||
                    CollectionActive || CrawlerOtherHorror128 || generatorSabotage)
                    crawlerBlackoutPending128 = false;
                else if (Time.time >= crawlerPendingAt128)
                {
                    crawlerBlackoutPending128 = false;
                    StartBlackoutCrawler128(controller.transform.position.z > .48f, false);
                }
            }

            if (!CrawlerDarkActive128) return;
            if (screen == ScreenAt.Pause || screen == ScreenAt.TestTools) return;
            if (screen != ScreenAt.None || !CrawlerInRoom128 || CollectionActive && !crawlerBlackoutTest128)
            {
                CancelCrawler128();
                return;
            }
            TickBlackoutCrawler128(Mathf.Min(.10f, Time.deltaTime));
        }

        private bool EnsureCrawler127()
        {
            if (crawler127 != null && crawlerMesh127 != null) return true;
            if (crawlerLoadFailed127 || room == null) return false;
            TextAsset clip = Resources.Load<TextAsset>("Crawler136/Crawl");
            Texture2D skin = Resources.Load<Texture2D>("Crawler136/Skin");
            if (clip == null || skin == null)
            {
                crawlerLoadFailed127 = true;
                Debug.LogWarning("Crawler127: missing mesh animation or skin. Scare skipped.");
                return false;
            }

            try
            {
                Vector2[] uv;
                int[] indices;
                using (var stream = new MemoryStream(clip.bytes, false))
                using (var reader = new BinaryReader(stream))
                {
                    if (reader.ReadByte() != 67 || reader.ReadByte() != 82 ||
                        reader.ReadByte() != 87 || reader.ReadByte() != 49)
                        throw new InvalidDataException("Invalid crawler header.");
                    int vertices = reader.ReadInt32(), indexCount = reader.ReadInt32(), frameCount = reader.ReadInt32();
                    if (vertices < 3 || vertices > 65000 || indexCount < 3 || indexCount > 300000 ||
                        indexCount % 3 != 0 || frameCount < 2 || frameCount > 128 ||
                        stream.Length != 16L + 8L * vertices + 4L * indexCount + 24L * vertices * frameCount)
                        throw new InvalidDataException("Invalid crawler mesh counts.");
                    uv = new Vector2[vertices];
                    indices = new int[indexCount];
                    for (int i = 0; i < vertices; i++)
                        uv[i] = new Vector2(reader.ReadSingle(), reader.ReadSingle());
                    for (int i = 0; i < indexCount; i++)
                    {
                        indices[i] = reader.ReadInt32();
                        if (indices[i] < 0 || indices[i] >= vertices)
                            throw new InvalidDataException("Invalid crawler index.");
                    }
                    crawlerVerts127 = new Vector3[frameCount][];
                    crawlerNormals127 = new Vector3[frameCount][];
                    for (int f = 0; f < frameCount; f++)
                    {
                        crawlerVerts127[f] = ReadCrawlerVectors127(reader, vertices);
                        crawlerNormals127[f] = ReadCrawlerVectors127(reader, vertices);
                    }
                    crawlerWorkVerts127 = new Vector3[vertices];
                    crawlerWorkNormals127 = new Vector3[vertices];
                }

                LoadCrawlerLocomotion129(crawlerWorkVerts127.Length);
                LoadCrawlerRig132(crawlerWorkVerts127.Length);
                LoadCrawlerClimb132(crawlerWorkVerts127.Length);
                crawlerMesh127 = new Mesh { name = "Crawler - animated source mesh" };
                runtimeAssets.Add(crawlerMesh127);
                crawlerMesh127.MarkDynamic();
                crawlerMesh127.vertices = crawlerVerts127[0];
                crawlerMesh127.normals = crawlerNormals127[0];
                crawlerMesh127.uv = uv;
                // One material and one submesh. No invalid Get/SetTriangles submesh access.
                crawlerMesh127.triangles = indices;
                crawlerMesh127.RecalculateTangents();
                crawlerMesh127.bounds = new Bounds(new Vector3(0f, .32f, 0f), new Vector3(1.05f, .96f, 2.10f));
                crawler127 = Node("Terminal background crawler", room.transform, Vector3.zero);
                crawler127.SetActive(false);
                crawler127.transform.localScale = Vector3.one * CrawlerScale127;
                crawler127.AddComponent<MeshFilter>().sharedMesh = crawlerMesh127;
                MeshRenderer renderer = crawler127.AddComponent<MeshRenderer>();
                crawlerSkin129 = MakeMaterial(new Color(.85f, .82f, .80f), .09f, skin);
                Texture2D normal = Resources.Load<Texture2D>("Crawler136/Normal");
                if (normal != null && crawlerSkin129.HasProperty("_BumpMap"))
                {
                    crawlerSkin129.SetTexture("_BumpMap", normal);
                    crawlerSkin129.SetFloat("_BumpScale", .65f);
                    crawlerSkin129.EnableKeyword("_NORMALMAP");
                }
                renderer.sharedMaterial = crawlerSkin129;
                // No telltale moving shadow on the clear side of the CRT, and
                // no emissive texture or spotlight that would reveal details.
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = true;
                return true;
            }
            catch (Exception ex)
            {
                crawlerLoadFailed127 = true;
                if (crawler127 != null) crawler127.SetActive(false);
                Debug.LogWarning("Crawler127: cannot load animation. Scare skipped. " + ex.Message);
                return false;
            }
            finally
            {
                Resources.UnloadAsset(clip);
            }
        }

        private static Vector3[] ReadCrawlerVectors127(BinaryReader reader, int count)
        {
            var result = new Vector3[count];
            for (int i = 0; i < count; i++)
                result[i] = new Vector3(reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle());
            return result;
        }

        private void TickCrawler127()
        {
            if (!TerminalFocusActive119 || !CrawlerGameValid128)
            {
                HideCrawler127();
                return;
            }
            if (CrawlerDarkActive128 || crawlerBlackoutPending128) CancelCrawler128();
            if (crawlerMode128 != CrawlerMode128.Terminal)
            {
                if (!crawlerForced127 && (shift.Stage < 2 || crawlerPlayed127 || MainsOff ||
                    CollectionActive || CrawlerOtherHorror128 || SafeScareInProgress)) return;
                // No artificial wait. Use the fraction-of-a-second physical
                // camera focus pull so the monster is never shown unblurred.
                if (!TerminalBackgroundScareReady119) return;
                if (!EnsureCrawler127()) { crawlerPlayed127 = true; crawlerForced127 = false; return; }
                // Spawn at the left edge as the real camera reaches the CRT.
                crawlerMode128 = CrawlerMode128.Terminal;
                crawlerSkin129.color = new Color(.85f, .82f, .80f);
                crawlerSkin129.SetFloat("_Glossiness", .09f);
                crawlerElapsed127 = crawlerPhase128 = 0f;
                crawlerPlayed127 = true;
                PoseComputerCrawler128(0f);
                crawler127.SetActive(true);
                return;
            }
            float dt = Mathf.Min(.10f, Time.deltaTime);
            crawlerElapsed127 += dt;
            crawlerPhase128 += dt / .66f;
            if (crawlerElapsed127 >= 6.45f) { HideCrawler127(); return; }
            PoseComputerCrawler128(crawlerElapsed127);
        }

        private void PoseComputerCrawler128(float t)
        {
            // Left-high -> left-low -> behind monitor -> right-high -> ceiling.
            // Use the real far window/plaster plane, not a 2D screen overlay.
            Vector3 at, forward, normal;
            float z = CrawlerFront128;
            if (t < .88f)
            {
                float u = Mathf.Clamp01(t / .88f);
                float y = Mathf.Lerp(2.12f, 1.86f, Mathf.SmoothStep(0f, 1f, u));
                at = new Vector3(Mathf.Lerp(-3.38f, -2.54f, u), y, z);
                forward = new Vector3(1f, -.34f * Mathf.Sin(u * Mathf.PI), 0f).normalized;
                normal = Vector3.back;
            }
            else if (t < 3.70f)
            {
                float u = (t - .88f) / 2.82f;
                at = new Vector3(Mathf.Lerp(-2.54f, 2.65f, u),
                    Mathf.Lerp(1.86f, 1.98f, Mathf.SmoothStep(0f, 1f, u)), z);
                forward = Vector3.right;
                normal = Vector3.back;
            }
            else if (t < 4.14f)
            {
                float u = Mathf.SmoothStep(0f, 1f, (t - 3.70f) / .44f);
                float a = u * Mathf.PI * .5f;
                float c = Mathf.Cos(a), s = Mathf.Sin(a);
                float y = Mathf.Min(Mathf.Lerp(1.98f, CrawlerRoof128 - CrawlerLead128, u),
                    CrawlerRoof128 - CrawlerLead128 * s - CrawlerWidth128 * c);
                at = new Vector3(Mathf.Lerp(2.65f, 2.86f, u), y, z);
                forward = new Vector3(c, s, 0f);
                normal = Vector3.back;
            }
            else if (t < 4.84f)
            {
                float u = Mathf.SmoothStep(0f, 1f, (t - 4.14f) / .70f);
                float a = u * Mathf.PI * .5f;
                float c = Mathf.Cos(a), s = Mathf.Sin(a);
                at = new Vector3(Mathf.Lerp(2.86f, 3.08f, u),
                    CrawlerRoof128 - CrawlerLead128 * c, z - CrawlerTail128 * s);
                forward = new Vector3(0f, c, -s);
                normal = new Vector3(0f, -s, -c);
            }
            else if (t < 5.26f)
            {
                float u = Mathf.SmoothStep(0f, 1f, (t - 4.84f) / .42f);
                at = new Vector3(Mathf.Lerp(3.08f, 3.40f, u), CrawlerRoof128,
                    Mathf.Lerp(z - CrawlerTail128, 3.32f, u));
                forward = Vector3.back;
                normal = Vector3.down;
            }
            else
            {
                float u = (t - 5.26f) / 1.19f;
                at = new Vector3(Mathf.Lerp(3.40f, 3.72f, Mathf.SmoothStep(0f, 1f, u)),
                    CrawlerRoof128, Mathf.Lerp(3.32f, 1.36f, u));
                forward = Vector3.back;
                normal = Vector3.down;
            }
            SetCrawlerPose128(at, Quaternion.LookRotation(forward, normal), 0f, false);
        }

        private void SetCrawlerPose128(Vector3 at, Quaternion rotation, float tuck, bool intake)
        {
            Transform actor = crawler127.transform;
            actor.localPosition = at;
            actor.localRotation = rotation;
            float frame = Mathf.Repeat(crawlerPhase128, 1f) * crawlerVerts127.Length;
            int a = Mathf.FloorToInt(frame), b = (a + 1) % crawlerVerts127.Length;
            float f = frame - a;
            for (int i = 0; i < crawlerWorkVerts127.Length; i++)
            {
                Vector3 p = Vector3.LerpUnclamped(crawlerVerts127[a][i], crawlerVerts127[b][i], f);
                Vector3 n = Vector3.LerpUnclamped(crawlerNormals127[a][i], crawlerNormals127[b][i], f);
                crawlerWorkVerts127[i] = p;
                crawlerWorkNormals127[i] = n.normalized;
            }
            crawlerMesh127.vertices = crawlerWorkVerts127;
            crawlerMesh127.normals = crawlerWorkNormals127;
            crawlerMesh127.bounds = new Bounds(new Vector3(0f, .32f, 0f), new Vector3(1.05f, .96f, 2.10f));
        }

        private void TestCrawler127()
        {
            ResumeTestWorld();
            if (terminalDisplay == null || !EnsureCrawler127()) return;
            Vector3 feet = terminalDisplay.position - terminalDisplay.forward * .9f;
            feet.y = 0f;
            LookFromTestSpot(feet, terminalDisplay.position);
            OpenPhysicalTerminal();
            crawlerPlayed127 = false;
            crawlerForced127 = true;
        }

        private void TestBlackoutCrawler128()
        {
            TestPower(full: false);
            CancelCrawler128();
            StopBlackShape();
            shadowAppearsAt = Time.time + 25f;
            // Keep the existing room and current view when possible; the
            // randomized spawn is deliberately behind or beside the player.
            if (!CrawlerInRoom128)
                LookFromTestSpot(new Vector3(.20f, 0f, -2.08f), new Vector3(.20f, 1.3f, .32f));
            lampOn = true;
            StartBlackoutCrawler128(controller.transform.position.z > .48f, true);
            // The test may have been opened while standing in a tight corner.
            // Only if that spot has no valid randomized approach, retry from
            // the central workroom so the tester can still see the behavior.
            if (!CrawlerDarkActive128)
            {
                LookFromTestSpot(new Vector3(.20f, 0f, -2.08f), new Vector3(.20f, 1.3f, .32f));
                StartBlackoutCrawler128(false, true);
            }
        }
    }
}
