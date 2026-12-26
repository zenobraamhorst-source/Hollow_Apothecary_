using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;

namespace HollowApothecary
{
    public sealed partial class ApothecaryPrototype
    {
        private const float CrawlerFloorY129 = .016f;
        private const float CrawlerCornerRadius129 = 1.04f, CrawlerVentBend129 = .72f;
        private const float CrawlerTrackStart129 = -1.24f;
        private const float CrawlerDuctDepth129 = 4.30f;
        private const float CrawlerCreepSpeed129 = .91f, CrawlerRushSpeed129 = 3.20f;
        private const float CrawlerCreepStride129 = .47f, CrawlerRushStride129 = .82f;
        private Vector3[][][] crawlerLocVerts129, crawlerLocNormals129;
        private readonly List<Vector3> crawlerRoute129 = new List<Vector3>();
        private readonly List<Vector3> crawlerGrid129 = new List<Vector3>();
        private readonly List<Renderer> crawlerDuctInteriors129 = new List<Renderer>();
        private readonly List<Renderer> crawlerDuctOutsideCaps129 = new List<Renderer>();
        private int crawlerRouteIndex129;
        private float[] crawlerHeadWeights130, crawlerRearWeights132;
        private Vector3[][][] crawlerClimbVerts132, crawlerClimbNormals132;
        private Vector3[] crawlerEntryVerts132, crawlerEntryNormals132;
        private float crawlerClimbStart132, crawlerClimbEndStaff132, crawlerClimbEndCustomer132;
        private float crawlerLookSide132;
        private bool crawlerEntryValid132;

        private readonly Collider[] crawlerOverlap130 = new Collider[96];
        private readonly RaycastHit[] crawlerCast130 = new RaycastHit[96];
        private readonly List<Vector3> crawlerEscape130 = new List<Vector3>();
        private readonly List<Vector3> crawlerTrail130 = new List<Vector3>();
        private float crawlerCaught130, crawlerGlanceAt130, crawlerLookYaw130, crawlerLookPitch130;
        private float crawlerStall130, crawlerRearYaw130, crawlerWanderAt130;
        private Vector3 crawlerWanderTarget130, crawlerLastStep130;
        private bool crawlerSaw130, crawlerGlance130;
        private bool crawlerDetour135;
        private const float CrawlerSpineHeight130 = .40f, CrawlerLowHeight130 = .235f;
        private float CrawlerShaftY130 => CrawlerVent128.y - .255f + CrawlerLowHeight130;
        private const float CrawlerSpineWall130 = -4.04f;
        private float crawlerSpeed129, crawlerRushBlend129, crawlerPlanAt129, crawlerTrack129;
        private float crawlerGrilleAngle129, crawlerCloseStart129;

        private float CrawlerArcEnd129 => CrawlerCornerRadius129 * Mathf.PI * .5f;
        private float CrawlerBendY129 => CrawlerShaftY130 - CrawlerVentBend129;
        private float CrawlerBendAt129 => CrawlerArcEnd129 + CrawlerBendY129 -
            (CrawlerFloorY129 + CrawlerSpineHeight130 + CrawlerCornerRadius129);
        private float CrawlerLipAt129 => CrawlerBendAt129 + CrawlerVentBend129 * Mathf.PI * .5f;
        private float CrawlerLaneOffset129 => crawlerCustomerVent128 ? -.19f : .19f;
        private Vector3 CrawlerStaging129 => new Vector3(CrawlerSpineWall130 + CrawlerCornerRadius129 -
            CrawlerTrackStart129, CrawlerFloorY129, CrawlerVent128.z + CrawlerLaneOffset129);

        private void LoadCrawlerLocomotion129(int vertices)
        {
            TextAsset clip = Resources.Load<TextAsset>("Crawler136/Locomotion");
            if (clip == null) throw new InvalidDataException("Missing crawler pursuit animation.");
            try
            {
                using (var stream = new MemoryStream(clip.bytes, false))
                using (var reader = new BinaryReader(stream))
                {
                    if (reader.ReadByte() != 76 || reader.ReadByte() != 79 ||
                        reader.ReadByte() != 67 || reader.ReadByte() != 49 ||
                        reader.ReadInt32() != vertices)
                        throw new InvalidDataException("Invalid crawler pursuit animation.");
                    int frames = reader.ReadInt32();
                    if (frames < 2 || frames > 96 || stream.Length != 12L + 48L * vertices * frames)
                        throw new InvalidDataException("Invalid crawler pursuit frame count.");
                    crawlerLocVerts129 = new Vector3[2][][];
                    crawlerLocNormals129 = new Vector3[2][][];
                    for (int c = 0; c < 2; c++)
                    {
                        crawlerLocVerts129[c] = new Vector3[frames][];
                        crawlerLocNormals129[c] = new Vector3[frames][];
                        for (int f = 0; f < frames; f++)
                        {
                            crawlerLocVerts129[c][f] = ReadCrawlerVectors127(reader, vertices);
                            crawlerLocNormals129[c][f] = ReadCrawlerVectors127(reader, vertices);
                        }
                    }
                }
            }
            finally { Resources.UnloadAsset(clip); }
        }

        private void LoadCrawlerRig132(int vertices)
        {
            TextAsset data = Resources.Load<TextAsset>("Crawler136/Rig");
            if (data == null) throw new InvalidDataException("Missing crawler rig weights.");
            try
            {
                using (var stream = new MemoryStream(data.bytes, false))
                using (var reader = new BinaryReader(stream))
                {
                    if (reader.ReadByte() != 82 || reader.ReadByte() != 71 || reader.ReadByte() != 49 ||
                        reader.ReadByte() != 51 || reader.ReadInt32() != vertices || stream.Length != 8L + 8L * vertices)
                        throw new InvalidDataException("Invalid crawler rig weights.");
                    crawlerHeadWeights130 = new float[vertices]; crawlerRearWeights132 = new float[vertices];
                    for (int i = 0; i < vertices; i++)
                    { crawlerHeadWeights130[i] = Mathf.Clamp01(reader.ReadSingle()); crawlerRearWeights132[i] = Mathf.Clamp01(reader.ReadSingle()); }
                }
            }
            finally { Resources.UnloadAsset(data); }
        }

        private void LoadCrawlerClimb132(int vertices)
        {
            TextAsset data = Resources.Load<TextAsset>("Crawler136/Climb");
            if (data == null) throw new InvalidDataException("Missing crawler climb animation.");
            try
            {
                using (var stream = new MemoryStream(data.bytes, false))
                using (var reader = new BinaryReader(stream))
                {
                    if (reader.ReadByte() != 67 || reader.ReadByte() != 76 || reader.ReadByte() != 49 ||
                        reader.ReadByte() != 51 || reader.ReadInt32() != vertices)
                        throw new InvalidDataException("Invalid crawler climb animation.");
                    int count = reader.ReadInt32();
                    crawlerClimbStart132 = reader.ReadSingle(); crawlerClimbEndStaff132 = reader.ReadSingle(); crawlerClimbEndCustomer132 = reader.ReadSingle();
                    if (count < 2 || count > 256 || stream.Length != 24L + 48L * vertices * count ||
                        crawlerClimbEndStaff132 <= crawlerClimbStart132 || crawlerClimbEndCustomer132 <= crawlerClimbStart132)
                        throw new InvalidDataException("Invalid crawler climb frames.");
                    crawlerClimbVerts132 = new Vector3[2][][]; crawlerClimbNormals132 = new Vector3[2][][];
                    for (int c = 0; c < 2; c++)
                    {
                        crawlerClimbVerts132[c] = new Vector3[count][]; crawlerClimbNormals132[c] = new Vector3[count][];
                        for (int i = 0; i < count; i++)
                        {
                            crawlerClimbVerts132[c][i] = ReadCrawlerVectors127(reader, vertices);
                            crawlerClimbNormals132[c][i] = ReadCrawlerVectors127(reader, vertices);
                        }
                    }
                    crawlerEntryVerts132 = new Vector3[vertices]; crawlerEntryNormals132 = new Vector3[vertices];
                }
            }
            finally { Resources.UnloadAsset(data); }
        }

        private void ResetCrawlerLocomotion129()
        {
            crawlerRoute129.Clear();
            crawlerGrid129.Clear();
            crawlerRouteIndex129 = 0;
            crawlerSpeed129 = crawlerRushBlend129 = crawlerPlanAt129 = crawlerTrack129 = 0f;
            crawlerGrilleAngle129 = crawlerCloseStart129 = 0f;
            crawlerEscape130.Clear(); crawlerTrail130.Clear();
            crawlerSaw130 = crawlerGlance130 = crawlerDetour135 = false;
            crawlerCaught130 = crawlerGlanceAt130 = crawlerLookYaw130 = crawlerLookPitch130 = 0f;
            crawlerLookSide132 = 0f; crawlerEntryValid132 = false;
            crawlerStall130 = crawlerRearYaw130 = crawlerWanderAt130 = 0f;
        }

        private static Vector3 CrawlerFlat129(Vector3 point)
        {
            point.y = CrawlerFloorY129;
            return point;
        }

        // Real room obstacles are queried rather than relying on a baked line
        // through the shop. The long low box represents the creature's gait.
        private bool CrawlerBlocks130(Collider hit)
        {
            // A close player must not physically pin a non-damaging apparition.
            return hit != null && hit != controller &&
                (controller == null || !hit.transform.IsChildOf(controller.transform));
        }

        private bool CrawlerFloorClear129(Vector3 at, Quaternion heading)
        {
            int count = Physics.OverlapBoxNonAlloc(at + Vector3.up * .39f,
                new Vector3(.54f, .34f, .78f), crawlerOverlap130, heading,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++) if (CrawlerBlocks130(crawlerOverlap130[i])) return false;
            return count < crawlerOverlap130.Length;
        }

        private bool CrawlerEdgeClear129(Vector3 a, Vector3 b)
        {
            Vector3 delta = CrawlerFlat129(b) - CrawlerFlat129(a);
            float distance = delta.magnitude;
            if (distance < .025f) return true;
            Quaternion heading = Quaternion.LookRotation(delta / distance, Vector3.up);
            if (!CrawlerFloorClear129(b, heading)) return false;
            int count = Physics.BoxCastNonAlloc(a + Vector3.up * .39f, new Vector3(.54f, .34f, .78f),
                delta / distance, crawlerCast130, heading, distance,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++) if (CrawlerBlocks130(crawlerCast130[i].collider)) return false;
            return count < crawlerCast130.Length;
        }

        private void BuildCrawlerGrid129()
        {
            crawlerGrid129.Clear();
            float[] rows = crawlerCustomerVent128 ? new[] { 1.25f, 2.05f, 2.86f, 3.58f } :
                new[] { -3.58f, -2.80f, -2.02f, -1.24f };
            for (float x = -3.30f; x <= 3.36f; x += .83f)
                foreach (float z in rows)
                    crawlerGrid129.Add(new Vector3(x, CrawlerFloorY129, z));
            crawlerGrid129.Add(CrawlerStaging129);
        }

        // A small live waypoint search. Direct paths are used where clear;
        // otherwise only clear edges between nearby candidates are considered.
        // No physics collider is created for the monster itself.
        private bool PlanCrawlerRoute129(Vector3 from, Vector3 destination, bool exact)
        {
            crawlerRoute129.Clear();
            crawlerRouteIndex129 = 0;
            from = CrawlerFlat129(from);
            destination = CrawlerFlat129(destination);
            if ((from - destination).sqrMagnitude < .018f)
            {
                crawlerRoute129.Add(destination);
                return true;
            }
            if (CrawlerEdgeClear129(from, destination))
            {
                crawlerRoute129.Add(destination);
                return true;
            }

            var nodes = new List<Vector3>(crawlerGrid129.Count + 2) { from, destination };
            foreach (Vector3 point in crawlerGrid129)
                if ((point - from).sqrMagnitude > .025f && (point - destination).sqrMagnitude > .025f)
                    nodes.Add(point);
            int count = nodes.Count;
            var costs = new float[count];
            var previous = new int[count];
            var done = new bool[count];
            for (int i = 0; i < count; i++) { costs[i] = float.PositiveInfinity; previous[i] = -1; }
            costs[0] = 0f;
            int closest = 0;
            float closestDistance = Vector3.Distance(from, destination);
            for (int step = 0; step < count; step++)
            {
                int best = -1;
                float bestCost = float.PositiveInfinity;
                for (int i = 0; i < count; i++)
                    if (!done[i] && costs[i] < bestCost) { best = i; bestCost = costs[i]; }
                if (best < 0) break;
                done[best] = true;
                float near = Vector3.Distance(nodes[best], destination);
                if (near < closestDistance) { closestDistance = near; closest = best; }
                if (best == 1) { closest = 1; break; }
                for (int j = 1; j < count; j++)
                {
                    if (done[j] || j == best) continue;
                    float distance = Vector3.Distance(nodes[best], nodes[j]);
                    if (best != 0 && j != 1 && distance > 1.92f) continue;
                    float cost = bestCost + distance;
                    if (cost >= costs[j]) continue;
                    if (!CrawlerEdgeClear129(nodes[best], nodes[j])) continue;
                    costs[j] = cost;
                    previous[j] = best;
                }
            }
            if (closest == 0 || exact && closest != 1) return false;
            for (int i = closest, steps = 0; i > 0 && steps < count; i = previous[i], steps++)
            {
                if (previous[i] < 0) { crawlerRoute129.Clear(); return false; }
                crawlerRoute129.Add(nodes[i]);
            }
            crawlerRoute129.Reverse();
            return crawlerRoute129.Count > 0;
        }

        private bool CrawlerPointInView129(Vector3 point, bool requireLight)
        {
            Transform eye = roomCamera.transform;
            Vector3 delta = point - eye.position;
            if (delta.sqrMagnitude < .01f || delta.sqrMagnitude > 100f) return false;
            Vector3 view = roomCamera.WorldToViewportPoint(point);
            if (view.z <= .02f || view.x < -.015f || view.x > 1.015f ||
                view.y < -.015f || view.y > 1.015f) return false;
            // Sight is geometric: the player can see the silhouette in ambient
            // blackout lighting or at the edge of the flashlight cookie too.
            // Do not demand a tiny central beam or continuous lock-on.
            return ClearScareSight(eye.position + delta.normalized * .07f, point, true);
        }

        private bool CrawlerSpotted129()
        {
            Transform actor = crawler127.transform;
            Vector3 at = actor.position;
            for (int z = -1; z <= 1; z++)
                for (int x = -1; x <= 1; x++)
                {
                    Vector3 point = at + actor.forward * (.58f * z) + actor.right * (.36f * x) +
                        Vector3.up * (z == 0 ? .50f : .30f);
                    if (CrawlerPointInView129(point, false)) return true;
                }
            // Small movements at the edge of the screen must also count.
            if (CrawlerPointInView129(at + Vector3.up * .74f + actor.forward * .35f, false)) return true;
            if (crawlerWorkVerts127 != null)
                for (int i = 0; i < crawlerWorkVerts127.Length; i += 431)
                    if (CrawlerPointInView129(actor.TransformPoint(crawlerWorkVerts127[i]), false)) return true;
            return false;
        }

        private bool PickCrawlerWander130(Vector3 from, Vector3 player)
        {
            var choices = new List<Vector3>(crawlerGrid129);
            for (int i = choices.Count - 1; i > 0; i--)
            {
                int j = UnityEngine.Random.Range(0, i + 1);
                Vector3 temp = choices[i]; choices[i] = choices[j]; choices[j] = temp;
            }
            int tried = 0;
            foreach (Vector3 point in choices)
            {
                float d = Vector3.Distance(point, player), move = Vector3.Distance(point, from);
                if (d < 1.65f || d > 4.1f || move < .75f || move > 4.15f) continue;
                // Move generally into the player's vicinity, not a homing missile.
                if (Vector3.Distance(from, player) > 4.1f && d > Vector3.Distance(from, player) - .30f) continue;
                if (++tried > 15) break;
                if (!PlanCrawlerRoute129(point, CrawlerStaging129, true)) continue;
                if (!PlanCrawlerRoute129(from, point, true)) continue;
                crawlerWanderTarget130 = point;
                crawlerWanderAt130 = Time.time + UnityEngine.Random.Range(2.0f, 4.0f);
                return true;
            }
            crawlerWanderTarget130 = from;
            crawlerWanderAt130 = Time.time + .30f;
            crawlerRoute129.Clear(); crawlerRouteIndex129 = 0;
            return false;
        }

        private bool ChooseCrawlerSpawn129(out Vector3 spawn)
        {
            Vector3 player = CrawlerFlat129(controller.transform.position);
            spawn = Vector3.zero;
            if (!CrawlerFloorClear129(CrawlerStaging129, Quaternion.LookRotation(Vector3.left, Vector3.up)))
                return false;
            // Shuffle candidates every encounter. Prefer genuine blind spots,
            // not respawns immediately in the flashlight or near a player's feet.
            var choices = new List<Vector3>(crawlerGrid129);
            for (int i = choices.Count - 1; i > 0; i--)
            {
                int j = UnityEngine.Random.Range(0, i + 1);
                Vector3 change = choices[i]; choices[i] = choices[j]; choices[j] = change;
            }
            int checkedPaths = 0;
            for (int pass = 0; pass < 2; pass++)
            {
                foreach (Vector3 point in choices)
                {
                    float d = Vector3.Distance(point, player);
                    if (d < 2.0f || d > 7.6f || Vector3.Distance(point, CrawlerStaging129) < .20f) continue;
                    Quaternion face = Quaternion.LookRotation(player - point, Vector3.up);
                    if (!CrawlerFloorClear129(point, face)) continue;
                    if (pass == 0 && CrawlerPointInView129(point + Vector3.up * .56f, false)) continue;
                    // If the player can already see it, always prefer a new
                    // blind spot. The fallback is only for the test preview.
                    if (pass == 1 && !crawlerBlackoutTest128) continue;
                    if (++checkedPaths > 12) break;
                    if (!PlanCrawlerRoute129(point, CrawlerStaging129, true)) continue;
                    crawlerEscape130.Clear(); crawlerEscape130.AddRange(crawlerRoute129);
                    if (!PickCrawlerWander130(point, player)) continue;
                    spawn = point;
                    return true;
                }
            }
            return false;
        }

        private void StartBlackoutCrawler128(bool customer, bool forced)
        {
            if (!EnsureCrawler127()) return;
            crawlerCustomerVent128 = customer;
            crawlerGrille128 = customer ? customerGrille : staffGrille;
            if (crawlerGrille128 == null) { CancelCrawler128(); return; }
            ResetCrawlerLocomotion129();
            crawlerBlackoutTest128 = forced;
            crawlerBlackoutPending128 = false;
            BuildCrawlerGrid129();
            if (!ChooseCrawlerSpawn129(out Vector3 spawn))
            {
                // Do not place an invalid actor on a piece of furniture.
                CancelCrawler128();
                if (forced) Say("No clear crawler route here. Try F8 from another spot.", 3f);
                return;
            }
            crawlerBlackoutPlayed128 = true;
            crawlerMode128 = CrawlerMode128.Stalk;
            crawlerSkin129.color = new Color(.55f, .53f, .51f);
            crawlerSkin129.SetFloat("_Glossiness", .045f);
            crawlerElapsed127 = crawlerSeen128 = crawlerPhase128 = 0f;
            Vector3 direction = crawlerRoute129.Count > 0 ? crawlerRoute129[0] - spawn : CrawlerStaging129 - spawn;
            crawlerTrail130.Add(spawn); crawlerLastStep130 = spawn;
            crawlerGlanceAt130 = Time.time + UnityEngine.Random.Range(.35f, .75f);
            Quaternion heading = Quaternion.LookRotation(direction.normalized, Vector3.up);
            SetCrawlerFloorPose129(spawn, heading);
            crawler127.SetActive(true);
            crawlerPlanAt129 = Time.time + .30f;
        }

        private void BeginCrawlerFlee129()
        {
            if (crawlerMode128 != CrawlerMode128.Stalk) return;
            crawlerMode128 = CrawlerMode128.Flee;
            crawlerDetour135 = true;
            crawlerElapsed127 = crawlerSeen128 = 0f;
            crawlerPlanAt129 = 0f;
            crawlerRoute129.Clear();
            crawlerRouteIndex129 = 0;
            crawlerStall130 = 0f;
        }

        private void TickBlackoutCrawler128(float dt)
        {
            if (dt <= 0f) return;
            crawlerElapsed127 += dt;
            if (crawlerMode128 == CrawlerMode128.Stalk)
            {
                bool roomChanged = (controller.transform.position.z > .48f) != crawlerCustomerVent128;
                // Latch the FIRST sighting. A brief glance or light flicker
                // cannot reset the response. A tiny startled glance, then flee.
                if (!crawlerSaw130 && CrawlerSpotted129()) { crawlerSaw130 = true; crawlerCaught130 = 0f; }
                if (crawlerSaw130) crawlerCaught130 += dt;
                if ((crawlerSaw130 && crawlerCaught130 >= .65f) ||
                    roomChanged || (!MainsOff && !crawlerBlackoutTest128) || crawlerElapsed127 >= 24f)
                {
                    BeginCrawlerFlee129();
                }
                else
                {
                    TickCrawlerGround129(dt, false);
                    return;
                }
            }
            if (crawlerMode128 == CrawlerMode128.Flee)
            {
                TickCrawlerGround129(dt, true);
                return;
            }
            if (crawlerMode128 == CrawlerMode128.Climb)
            {
                TickCrawlerTrack129(dt);
                return;
            }
            if (crawlerMode128 == CrawlerMode128.Close)
            {
                float u = Mathf.Clamp01(crawlerElapsed127 / .30f);
                // Finish crawling into the dark shaft while the flap drops;
                // don't switch off the visible feet before the grille closes.
                crawlerTrack129 += dt * .60f;
                crawlerPhase128 += dt * 1.5f;
                SetCrawlerTrackPose129(0f);
                // Small spring rebound followed by a hard, complete closure.
                float angle = Mathf.Max(0f, crawlerCloseStart129 * (1f - u) * (1f - u) +
                    4.5f * Mathf.Sin(u * Mathf.PI * 2f) * (1f - u));
                SetCrawlerGrille129(angle);
                if (u >= 1f) CancelCrawler128();
            }
        }

        private void UpdateCrawlerLook130(float dt, Quaternion heading, Vector3 at, bool fleeing)
        {
            if (Time.time >= crawlerGlanceAt130 && !crawlerSaw130)
            {
                crawlerGlance130 = !crawlerGlance130;
                crawlerGlanceAt130 = Time.time + (crawlerGlance130 ?
                    UnityEngine.Random.Range(.85f, 1.55f) : UnityEngine.Random.Range(.40f, 1.0f));
            }
            Vector3 look = Quaternion.Inverse(heading) * (roomCamera.transform.position - (at + Vector3.up * .72f));
            float direct = Mathf.Atan2(look.x, look.z) * Mathf.Rad2Deg;
            // Look over the shoulder as the body turns and runs. Keep the
            // same shoulder when the player is exactly behind; no sudden
            // 260-degree snap across the face. Only release the gaze while
            // orienting to climb through the final half-metre.
            if (Mathf.Abs(direct) < 112f || crawlerLookSide132 == 0f)
                crawlerLookSide132 = direct < 0f ? -1f : 1f;
            if (Mathf.Abs(direct) > 112f) direct = crawlerLookSide132 * Mathf.Abs(direct);
            float retreatGaze = fleeing ? Mathf.SmoothStep(0f, 1f,
                Mathf.InverseLerp(.20f, .82f, Vector3.Distance(at, CrawlerStaging129))) : 1f;
            bool gaze = crawlerGlance130 || crawlerSaw130 || fleeing;
            float yaw = gaze ? Mathf.Clamp(direct, -76f, 76f) * retreatGaze : Mathf.Sin(crawlerPhase128 * 2.1f) * 9f;
            // The original sculpt looks down. Lift its skull to reveal the
            // face and aim its eyes up at the standing player, with a tilt.
            float pitch = gaze ? -Mathf.Clamp(17f + Mathf.Atan2(look.y, new Vector2(look.x, look.z).magnitude) * Mathf.Rad2Deg,
                12f, 43f) * retreatGaze : -5f;
            crawlerLookYaw130 = Mathf.MoveTowards(crawlerLookYaw130, yaw, dt * (crawlerSaw130 || fleeing ? 460f : 160f));
            crawlerLookPitch130 = Mathf.MoveTowards(crawlerLookPitch130, pitch, dt * 220f);
        }

        private bool PlanCrawlerEscape130(Vector3 at)
        {
            if (crawlerDetour135)
            {
                crawlerDetour135 = false;
                Vector3 goal = CrawlerStaging129;
                Vector3 player = CrawlerFlat129(controller.transform.position);
                float direct = Vector3.Distance(at, goal);
                Vector3 detour = Vector3.zero;
                float bestDetour = float.NegativeInfinity;
                foreach (Vector3 point in crawlerGrid129)
                {
                    float first = Vector3.Distance(at, point), second = Vector3.Distance(point, goal);
                    if (first < .80f || first > 3.0f || second < .6f || first + second > direct + 2.4f ||
                        first + second < direct + .32f || Vector3.Distance(point,player) < 1.15f) continue;
                    if (!CrawlerEdgeClear129(at,point) || !CrawlerEdgeClear129(point,goal)) continue;
                    float score = UnityEngine.Random.value + .16f * Vector3.Distance(point, player);
                    if (score > bestDetour) { bestDetour=score;detour=point; }
                }
                if (bestDetour > float.NegativeInfinity)
                {
                    crawlerRoute129.Clear();crawlerRouteIndex129=0;
                    crawlerRoute129.Add(detour);crawlerRoute129.Add(goal);return true;
                }
            }
            if (PlanCrawlerRoute129(at, CrawlerStaging129, true)) return true;
            // A changed obstacle or awkward angle: retrace the verified route
            // rather than stopping at the player's side. The original safe
            // route is retained, independently of the wandering plan.
            for (int i = crawlerTrail130.Count - 1; i >= 0; i--)
            {
                Vector3 safe = crawlerTrail130[i];
                if ((safe - at).sqrMagnitude < .04f || !CrawlerEdgeClear129(at, safe)) continue;
                if (PlanCrawlerRoute129(safe, CrawlerStaging129, true))
                { crawlerRoute129.Insert(0, safe); return true; }
            }
            if (crawlerTrail130.Count > 0 && CrawlerEdgeClear129(at, crawlerTrail130[0]))
            {
                crawlerRoute129.Clear(); crawlerRoute129.Add(crawlerTrail130[0]);
                crawlerRoute129.AddRange(crawlerEscape130); crawlerRouteIndex129 = 0; return true;
            }
            // Keep fleeing through free space even if a newly moved item
            // makes the original goal momentarily unreachable. Every escape
            // waypoint is re-checked against the room, never a camera snap.
            float best = float.PositiveInfinity; Vector3 alternate = at;
            foreach (Vector3 point in crawlerGrid129)
            {
                float move = Vector3.Distance(at, point);
                if (move < .50f || move > 3.1f || !CrawlerEdgeClear129(at, point)) continue;
                float score = Vector3.Distance(point, CrawlerStaging129) -
                    .38f * Vector3.Distance(point, CrawlerFlat129(controller.transform.position));
                if (score < best) { best = score; alternate = point; }
            }
            if (best < float.PositiveInfinity)
            { crawlerRoute129.Clear(); crawlerRoute129.Add(alternate); crawlerRouteIndex129 = 0; return true; }
            return false;
        }

        private void TickCrawlerGround129(float dt, bool fleeing)
        {
            Vector3 at = crawler127.transform.localPosition;
            Quaternion oldHeading = crawler127.transform.localRotation;
            Vector3 player = CrawlerFlat129(controller.transform.position);
            Vector3 target = fleeing ? CrawlerStaging129 : crawlerWanderTarget130;
            float finalDistance = Vector3.Distance(at, target);
            if (fleeing && (crawlerRouteIndex129 >= crawlerRoute129.Count || crawlerStall130 > .13f) && Time.time >= crawlerPlanAt129)
            {
                crawlerPlanAt129 = Time.time + .14f;
                PlanCrawlerEscape130(at);
            }
            if (!fleeing && !crawlerSaw130 && (Time.time >= crawlerWanderAt130 || (crawlerRouteIndex129 < crawlerRoute129.Count && finalDistance < .10f)))
            {
                PickCrawlerWander130(at, player); target = crawlerWanderTarget130;
            }
            // Advance waypoint only when actually reached. Never replace the
            // escape route every few frames during a fast turn.
            while (crawlerRouteIndex129 < crawlerRoute129.Count &&
                Vector3.Distance(at, crawlerRoute129[crawlerRouteIndex129]) <= .055f) crawlerRouteIndex129++;
            if (crawlerRouteIndex129+1 < crawlerRoute129.Count &&
                Vector3.Distance(at,crawlerRoute129[crawlerRouteIndex129]) < .16f &&
                CrawlerEdgeClear129(at,crawlerRoute129[crawlerRouteIndex129+1]))
                crawlerRouteIndex129++;
            bool havePath = crawlerRouteIndex129 < crawlerRoute129.Count;
            finalDistance = Vector3.Distance(at, target);
            Vector3 nextPoint = havePath ? crawlerRoute129[crawlerRouteIndex129] : at;
            if (fleeing && finalDistance < .10f) nextPoint = CrawlerStaging129;
            Vector3 wanted = nextPoint - at; wanted.y = 0f;
            if (fleeing && finalDistance < .055f) wanted = Vector3.left;
            // Deliberate, readable eye contact at the first floor sighting:
            // turn the shoulders toward the camera before sprinting away.
            if (!fleeing && crawlerSaw130)
            {
                Vector3 regard = player-at;regard.y=0f;
                if(regard.sqrMagnitude>.015f) wanted=regard;
            }
            Quaternion desired = wanted.sqrMagnitude > .0001f ? Quaternion.LookRotation(wanted.normalized, Vector3.up) : oldHeading;
            Quaternion heading = Quaternion.RotateTowards(oldHeading, desired, (fleeing ? 420f : crawlerSaw130 ? 340f : 170f) * dt);
            float deltaYaw = Mathf.DeltaAngle(oldHeading.eulerAngles.y, heading.eulerAngles.y);
            crawlerRearYaw130 = Mathf.Clamp((crawlerRearYaw130 - deltaYaw) * Mathf.Exp(-dt * (fleeing ? 6.4f : 4.5f)), -11f, 11f);
            float align = Vector3.Dot(heading * Vector3.forward, desired * Vector3.forward);
            float desiredSpeed = (havePath || fleeing && finalDistance < .10f) && finalDistance > .025f ?
                (fleeing ? CrawlerRushSpeed129 : CrawlerCreepSpeed129) * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.10f, .92f, align)) : 0f;
            if (!fleeing && crawlerSaw130) desiredSpeed = 0f;
            if (fleeing && finalDistance < .36f) desiredSpeed = Mathf.Min(desiredSpeed, Mathf.Max(.85f, finalDistance * 9f));
            crawlerSpeed129 = Mathf.MoveTowards(crawlerSpeed129, desiredSpeed, dt * (desiredSpeed < crawlerSpeed129 ? 31f : fleeing ? 21f : 5.2f));
            Vector3 next = havePath || fleeing && finalDistance < .10f ? Vector3.MoveTowards(at, nextPoint, Mathf.Min(crawlerSpeed129, desiredSpeed + .32f) * dt) : at;
            // Query the actual motion direction, not a turning body bounding
            // box intersecting the player. A partial rotation does not pin it.
            if (Vector3.Distance(at, next) > .001f && !CrawlerEdgeClear129(at, next)) { next = at; crawlerSpeed129 = 0f; }
            float moved = Vector3.Distance(at, next);
            crawlerStall130 = fleeing && moved < .002f && finalDistance > .08f && (align > .45f || !havePath) ? crawlerStall130 + dt : 0f;
            if (!fleeing && Vector3.Distance(next, crawlerLastStep130) > .35f)
            {
                crawlerTrail130.Add(next); crawlerLastStep130 = next;
                if (crawlerTrail130.Count > 64) crawlerTrail130.RemoveAt(1);
            }
            if (fleeing && crawlerStall130 > .32f)
            {
                // Try a short step in another direction if a prop blocks the
                // cached edge. This breaks a deadlock between path and heading.
                Vector3 routeDirection = (CrawlerStaging129 - at).normalized;
                for (int j = 0; j < 8; j++)
                {
                    Vector3 direction = Quaternion.Euler(0f, (j % 2 == 0 ? 1f : -1f) * (j / 2 + 1) * 40f, 0f) * routeDirection;
                    Vector3 escape = at + direction * .48f;
                    if (!CrawlerEdgeClear129(at, escape)) continue;
                    crawlerRoute129.Clear(); crawlerRoute129.Add(escape); crawlerRouteIndex129 = 0;
                    crawlerPlanAt129 = Time.time + .22f; crawlerStall130 = 0f; break;
                }
            }
            if (fleeing && crawlerStall130 > .85f && !CrawlerSpotted129())
            {
                // Last resort after a physically blocked retreat: only end
                // out of sight, never teleport or wait visibly indefinitely.
                CancelCrawler128(); return;
            }
            if (fleeing && Vector3.Distance(next, CrawlerStaging129) <= .045f &&
                Quaternion.Angle(heading, Quaternion.LookRotation(Vector3.left, Vector3.up)) < 12f)
            {
                CaptureCrawlerEntry132(next);
                crawlerMode128 = CrawlerMode128.Climb; crawlerTrack129 = crawlerClimbStart132;
                crawlerElapsed127 = 0f; crawlerSpeed129 = Mathf.Clamp(crawlerSpeed129, 1.25f, 2.75f);
                crawlerLookYaw130 = crawlerLookPitch130 = 0f; crawlerRearYaw130 = 0f;
                SetCrawlerTrackPose129(0f); return;
            }
            crawlerRushBlend129 = Mathf.MoveTowards(crawlerRushBlend129, fleeing ? 1f : 0f, dt * 5.5f);
            float stride = Mathf.Lerp(CrawlerCreepStride129, CrawlerRushStride129, crawlerRushBlend129);
            crawlerPhase128 += moved / stride;
            // Feet do not run on the spot if forward progress is blocked.
            // A small turn-step follows body yaw; a stationary body breathes.
            crawlerPhase128 += Mathf.Abs(deltaYaw) / 360f * (moved < .02f ? .70f : .19f);
            if (moved < .002f && Mathf.Abs(deltaYaw) < .35f) crawlerPhase128 += dt * .065f;
            UpdateCrawlerLook130(dt, heading, next, fleeing);
            SetCrawlerFloorPose129(next, heading);
        }

        private void SampleCrawlerLoc129(int i, int a, int b, float blend, out Vector3 p, out Vector3 n)
        {
            Vector3 slow = Vector3.LerpUnclamped(crawlerLocVerts129[0][a][i], crawlerLocVerts129[0][b][i], blend);
            Vector3 fast = Vector3.LerpUnclamped(crawlerLocVerts129[1][a][i], crawlerLocVerts129[1][b][i], blend);
            Vector3 ns = Vector3.LerpUnclamped(crawlerLocNormals129[0][a][i], crawlerLocNormals129[0][b][i], blend);
            Vector3 nf = Vector3.LerpUnclamped(crawlerLocNormals129[1][a][i], crawlerLocNormals129[1][b][i], blend);
            p = Vector3.LerpUnclamped(slow, fast, crawlerRushBlend129);
            n = Vector3.LerpUnclamped(ns, nf, crawlerRushBlend129);
        }

        private void CrawlerFrame129(out int a, out int b, out float fraction)
        {
            int count = crawlerLocVerts129[0].Length;
            float f = Mathf.Repeat(crawlerPhase128, 1f) * count;
            a = Mathf.FloorToInt(f); b = (a + 1) % count; fraction = f - a;
        }

        private void SetCrawlerFloorPose129(Vector3 at, Quaternion heading)
        {
            crawler127.transform.localPosition = at; crawler127.transform.localRotation = heading;
            CrawlerFrame129(out int a, out int b, out float mix);
            // The source skeleton drives all four limbs and the pelvis.
            // Only the imported head/neck weights receive the live gaze.
            Vector3 neck = new Vector3(-.022f, .420f, .205f);
            Quaternion headTurn = Quaternion.Euler(crawlerLookPitch130, crawlerLookYaw130,
                Mathf.Clamp(crawlerLookYaw130 * -.055f, -8f, 8f));
            for (int i = 0; i < crawlerWorkVerts127.Length; i++)
            {
                SampleCrawlerLoc129(i, a, b, mix, out Vector3 p, out Vector3 n);
                Quaternion gaze = Quaternion.Slerp(Quaternion.identity, headTurn, crawlerHeadWeights130[i]);
                p = neck + gaze * (p - neck); n = gaze * n;
                crawlerWorkVerts127[i] = p;
                crawlerWorkNormals127[i] = n.normalized;
            }
            crawlerMesh127.vertices = crawlerWorkVerts127; crawlerMesh127.normals = crawlerWorkNormals127;
            crawlerMesh127.bounds = new Bounds(new Vector3(0f, .32f, 0f), new Vector3(2.30f, 1.45f, 2.50f));
        }

        private void CaptureCrawlerEntry132(Vector3 staging)
        {
            Vector3 offset = staging - crawler127.transform.localPosition;
            Vector3 pos = crawler127.transform.localPosition + offset;
            Quaternion rotation = crawler127.transform.localRotation;
            for (int i = 0; i < crawlerWorkVerts127.Length; i++)
            {
                crawlerEntryVerts132[i] = (pos + rotation * (crawlerWorkVerts127[i] * CrawlerScale127) - CrawlerVent128) / CrawlerScale127;
                crawlerEntryNormals132[i] = rotation * crawlerWorkNormals127[i];
            }
            crawlerEntryValid132 = true;
        }

        private void TickCrawlerTrack129(float dt)
        {
            float lip = CrawlerLipAt129;
            float jam = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(lip - 1.0f, lip - .55f, crawlerTrack129)) *
                (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(lip + 1.10f, lip + 1.78f, crawlerTrack129)));
            // Reach, brace, pull, catch breath, push with hind legs. Root
            // advances in muscular pulses, not at a vacuum-like constant rate.
            float effort = .5f - .5f * Mathf.Cos(crawlerPhase128 * Mathf.PI * 2f);
            // A quick but readable climb. A softer pull rhythm replaces the
            // previous abrupt acceleration / stop at the ventilation lip.
            float climb = Mathf.Lerp(3.10f, 2.45f, Mathf.SmoothStep(0f, 1f,
                Mathf.InverseLerp(-.45f, .50f, crawlerTrack129)));
            float wanted = Mathf.Lerp(climb, .78f + 1.02f * effort, jam);
            crawlerSpeed129 = Mathf.MoveTowards(crawlerSpeed129, wanted, dt * 12f);
            float moved = crawlerSpeed129 * dt;
            crawlerTrack129 += moved;
            crawlerRushBlend129 = Mathf.MoveTowards(crawlerRushBlend129, 1f, dt * 9f);
            crawlerPhase128 += Mathf.Lerp(moved / CrawlerRushStride129, dt * 1.43f, jam);
            SetCrawlerTrackPose129(dt);
            if (crawlerTrack129 >= (crawlerCustomerVent128 ? crawlerClimbEndCustomer132 : crawlerClimbEndStaff132))
            {
                crawlerMode128 = CrawlerMode128.Close;
                crawlerElapsed127 = 0f; crawlerCloseStart129 = crawlerGrilleAngle129;
            }
        }

        private void SetCrawlerTrackPose129(float dt)
        {
            int c = crawlerCustomerVent128 ? 1 : 0;
            float end = crawlerCustomerVent128 ? crawlerClimbEndCustomer132 : crawlerClimbEndStaff132;
            int count = crawlerClimbVerts132[c].Length;
            float f = Mathf.InverseLerp(crawlerClimbStart132, end, crawlerTrack129) * (count - 1);
            int a = Mathf.FloorToInt(f), b = Mathf.Min(a + 1, count - 1); float u = f - a;
            float distance = Mathf.Max(0f, crawlerTrack129 - crawlerClimbStart132);
            float enter = crawlerEntryValid132 ? Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0f, .44f, distance)) : 1f;
            Vector3 mouth = CrawlerVent128, hinge = mouth + new Vector3(.059f, .334f, 0f);
            crawler127.transform.localPosition = mouth; crawler127.transform.localRotation = Quaternion.identity;
            float requiredAngle = 0f;
            for (int i = 0; i < crawlerWorkVerts127.Length; i++)
            {
                Vector3 v = Vector3.LerpUnclamped(crawlerClimbVerts132[c][a][i], crawlerClimbVerts132[c][b][i], u);
                Vector3 n = Vector3.LerpUnclamped(crawlerClimbNormals132[c][a][i], crawlerClimbNormals132[c][b][i], u);
                if (enter < 1f)
                {
                    v = Vector3.Lerp(crawlerEntryVerts132[i] + Vector3.left * (distance / CrawlerScale127), v, enter);
                    n = Vector3.Lerp(crawlerEntryNormals132[i], n, enter);
                }
                crawlerWorkVerts127[i] = v; crawlerWorkNormals127[i] = n.normalized;
                Vector3 world = mouth + v * CrawlerScale127;
                float outward = world.x - hinge.x, down = hinge.y - world.y;
                if (Mathf.Abs(world.z - hinge.z) < .465f && outward >= -.02f && down >= -.04f &&
                    outward * outward + down * down <= .68f * .68f)
                {
                    float angle = Mathf.Atan2(Mathf.Max(0f, outward + .021f), Mathf.Max(.012f, down - .021f)) * Mathf.Rad2Deg + 3f;
                    requiredAngle = Mathf.Max(requiredAngle, Mathf.Min(89f, angle));
                }
            }
            crawlerMesh127.vertices = crawlerWorkVerts127; crawlerMesh127.normals = crawlerWorkNormals127;
            // Mesh is now baked relative to the vent instead of a moving spine
            // root; this bound covers the full approach and tunnel.
            crawlerMesh127.bounds = new Bounds(Vector3.zero, new Vector3(6.5f, 5.2f, 2.8f));
            float lip = CrawlerLipAt129;
            float opening = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(lip - 2.0f, lip - 1.18f, crawlerTrack129));
            float lowering = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(lip - .82f, lip + 1.48f, crawlerTrack129));
            float wanted = Mathf.Max(requiredAngle, opening * (79f * (1f - lowering)));
            float speed = wanted > crawlerGrilleAngle129 ? 580f : 110f;
            crawlerGrilleAngle129 = Mathf.Max(requiredAngle, Mathf.MoveTowards(crawlerGrilleAngle129, wanted, speed * dt));
            SetCrawlerGrille129(crawlerGrilleAngle129);
        }

        private void SetCrawlerGrille129(float degrees)
        {
            if (crawlerGrille128 != null)
                crawlerGrille128.localRotation = Quaternion.Euler(degrees, 0f, 0f);
        }

        // Keep the deeper visual tube inside the main dispensary's view.
        // It must not project into the playable processing room or exterior.
        private void UpdateCrawlerVentView129()
        {
            bool inside = roomCamera != null && !OnTitle;
            if (inside)
            {
                Vector3 eye = roomCamera.transform.position;
                inside = Mathf.Abs(eye.x) < 4.46f && eye.z > -4.69f && eye.z < 4.60f;
            }
            foreach (Renderer part in crawlerDuctInteriors129)
                if (part != null && part.enabled != inside) part.enabled = inside;
            foreach (Renderer part in crawlerDuctOutsideCaps129)
                if (part != null && part.enabled == inside) part.enabled = !inside;
        }

        private void BuildCrawlerDeepDuct129(Transform duct)
        {
            // Interior-facing quads with tiled metal, a recessed dark end, and
            // narrow seams. No invisible deep physical wall blocks the player.
            const float w = .445f, h = .330f, start = .12f;
            float end = CrawlerDuctDepth129;
            Material lining = MakeMaterial(new Color32(68, 70, 67, 255), .28f,
                iron.mainTexture, .27f);
            Material seam = MakeMaterial(new Color32(39, 43, 42, 255), .22f, iron.mainTexture, .25f);
            var vertices = new List<Vector3>();
            var normals = new List<Vector3>();
            var uv = new List<Vector2>();
            var triangles = new List<int>();
            AddCrawlerDuctQuad129(vertices,normals,uv,triangles,
                new Vector3(-w,-h,start),new Vector3(-w,h,start),new Vector3(-w,h,end),new Vector3(-w,-h,end),6f);
            AddCrawlerDuctQuad129(vertices,normals,uv,triangles,
                new Vector3(w,-h,end),new Vector3(w,h,end),new Vector3(w,h,start),new Vector3(w,-h,start),6f);
            AddCrawlerDuctQuad129(vertices,normals,uv,triangles,
                new Vector3(-w,-h,start),new Vector3(-w,-h,end),new Vector3(w,-h,end),new Vector3(w,-h,start),6f);
            AddCrawlerDuctQuad129(vertices,normals,uv,triangles,
                new Vector3(w,h,start),new Vector3(w,h,end),new Vector3(-w,h,end),new Vector3(-w,h,start),6f);
            AddCrawlerDuctMesh129("Recessed galvanized ventilation tunnel",duct,vertices,normals,uv,triangles,lining);
            for (float z = .58f; z < end - .10f; z += .58f)
            {
                // Shallow seam bands stay outside the folded, full-volume body.
                vertices.Clear(); normals.Clear(); uv.Clear(); triangles.Clear();
                float d = .019f, k = .0015f;
                AddCrawlerDuctQuad129(vertices,normals,uv,triangles,new Vector3(-w+k,-h,z-d),new Vector3(-w+k,h,z-d),new Vector3(-w+k,h,z+d),new Vector3(-w+k,-h,z+d),1f);
                AddCrawlerDuctQuad129(vertices,normals,uv,triangles,new Vector3(w-k,-h,z+d),new Vector3(w-k,h,z+d),new Vector3(w-k,h,z-d),new Vector3(w-k,-h,z-d),1f);
                AddCrawlerDuctQuad129(vertices,normals,uv,triangles,new Vector3(-w,-h+k,z-d),new Vector3(-w,-h+k,z+d),new Vector3(w,-h+k,z+d),new Vector3(w,-h+k,z-d),1f);
                AddCrawlerDuctQuad129(vertices,normals,uv,triangles,new Vector3(w,h-k,z-d),new Vector3(w,h-k,z+d),new Vector3(-w,h-k,z+d),new Vector3(-w,h-k,z-d),1f);
                AddCrawlerDuctMesh129("Folded duct seam",duct,vertices,normals,uv,triangles,seam);
            }
            vertices.Clear();normals.Clear();uv.Clear();triangles.Clear();
            AddCrawlerDuctQuad129(vertices,normals,uv,triangles,
                new Vector3(-w,-h,end),new Vector3(-w,h,end),new Vector3(w,h,end),new Vector3(w,-h,end),1f);
            AddCrawlerDuctMesh129("Dark recess at the end of the deep shaft",duct,vertices,normals,uv,triangles,rubber);
            GameObject cap = Cube("External view dark ventilation backing",duct,new Vector3(0,0,.37f),new Vector3(.90f,.67f,.018f),rubber);
            Renderer capRenderer = cap.GetComponent<Renderer>();
            crawlerDuctOutsideCaps129.Add(capRenderer);
            Collider box = cap.GetComponent<Collider>();
            if (box != null) box.enabled = false;
        }

        private static void AddCrawlerDuctQuad129(List<Vector3> vertices,List<Vector3> normals,List<Vector2> uv,
            List<int> triangles, Vector3 a,Vector3 b,Vector3 c,Vector3 d,float repeat)
        {
            int i = vertices.Count;
            vertices.Add(a); vertices.Add(b); vertices.Add(c); vertices.Add(d);
            Vector3 n = Vector3.Cross(b-a,c-a).normalized;
            for (int q=0;q<4;q++) normals.Add(n);
            uv.Add(Vector2.zero);uv.Add(new Vector2(0,1));uv.Add(new Vector2(repeat,1));uv.Add(new Vector2(repeat,0));
            triangles.Add(i);triangles.Add(i+1);triangles.Add(i+2);
            triangles.Add(i);triangles.Add(i+2);triangles.Add(i+3);
        }

        private void AddCrawlerDuctMesh129(string name,Transform duct,List<Vector3> vertices,List<Vector3> normals,
            List<Vector2> uv,List<int> triangles,Material material)
        {
            var mesh = new Mesh { name = name };
            runtimeAssets.Add(mesh);
            mesh.SetVertices(vertices);mesh.SetNormals(normals);mesh.SetUVs(0,uv);
            mesh.SetTriangles(triangles,0);mesh.RecalculateBounds();
            GameObject obj = Node(name,duct,Vector3.zero);
            obj.AddComponent<MeshFilter>().sharedMesh = mesh;
            MeshRenderer renderer = obj.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = true;
            crawlerDuctInteriors129.Add(renderer);
        }
    }
}
