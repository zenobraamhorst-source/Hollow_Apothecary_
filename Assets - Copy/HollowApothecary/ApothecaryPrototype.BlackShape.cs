using UnityEngine;

namespace HollowApothecary
{
    public sealed partial class ApothecaryPrototype
    {
        private enum ShadowArea { None, Staff, Stockroom, Shop, Street, Alley, Disposal }
        private GameObject blackShape;
        private Transform shadowBody, shadowHead, shadowLeftArm, shadowRightArm, shadowLeftLeg, shadowRightLeg;
        private Transform shadowLeftShin, shadowRightShin;
        private Material[] shadowMaterialsForSkin;
        private Vector3 shadowCameraHome;
        private Quaternion shadowCameraAim, shadowThreatAim;
        private bool shadowImpactPlayed, shadowTestLeap, shadowStingPlayed;
        private const float ShadowContact = .43f, ShadowCut = .69f, ShadowWake = 1.08f;
        private const float ShadowLeapLength = 2.56f;
        private const float ShadowCooldown = 20f;
        private const int ShadowHitDamage = 10;
        private float shadowCooldownUntil;
        private bool ShadowAttackActive => shadowLeapAt >= 0f;
        private float shadowLeapAt = -1f;
        private Vector3 shadowLeapFrom;
        private Quaternion leapStartFacing;
        private Vector3[] attackStartPositions;
        private Quaternion[] attackStartRotations;
        private bool wokeOutside;
        private AudioSource shadowFootsteps, stockroomTheftAudio;
        private AudioClip shuffledCartons;
        private ShadowArea shadowArea;
        private float shadowAppearsAt, nextShadowHit, darkExposure;
        private bool theftAttempted;

        private Transform shadowLeftElbow, shadowRightElbow, shadowChest;
        private Transform[] shadowRig;
        private Vector3[] shadowRest;
        private readonly System.Collections.Generic.Dictionary<string, ShadowClip> shadowClips =
            new System.Collections.Generic.Dictionary<string, ShadowClip>();

        private sealed class ShadowClip
        {
            public float Duration;
            public Vector3[][] Positions;
            public Quaternion[][] Rotations;
        }
        private SkinnedMeshRenderer shadowSkin;
        private MaterialPropertyBlock shadowSkinLighting;
        private float shadowReveal;
        private Light shadowImpactLight;

        private void BuildBlackShape()
        {
            shadowSkinLighting = new MaterialPropertyBlock();
            shadowImpactLight = Node("Brief light on the attacking face", roomCamera.transform,
                new Vector3(.06f, .08f, .035f)).AddComponent<Light>();
            shadowImpactLight.type = LightType.Point;
            shadowImpactLight.color = new Color(1f, .86f, .70f);
            shadowImpactLight.range = 1.8f;
            shadowImpactLight.intensity = 0f;
            // A brief camera fill should reveal the expression without six moving point-shadow faces.
            shadowImpactLight.shadows = LightShadows.None;
            blackShape = Node("The Schim — new sculpt", room.transform, Vector3.zero);
            Shader shader = Resources.Load<Shader>("Surfaces/Schim134/Skin134");
            shadowMaterialsForSkin = new Material[1];
            for (int i = 0; i < shadowMaterialsForSkin.Length; i++)
            {
                var finish = new Material(shader);
                finish.SetFloat("_Surface", i);
                shadowMaterialsForSkin[i] = finish;
                runtimeAssets.Add(finish);
            }
            Texture2D albedo = Resources.Load<Texture2D>("Surfaces/Schim134/BaseColor");
            Texture2D normals = Resources.Load<Texture2D>("Surfaces/Schim134/Normal");
            Texture2D roughness = Resources.Load<Texture2D>("Surfaces/Schim134/Roughness");
            Texture2D ambient = Resources.Load<Texture2D>("Surfaces/Schim134/Occlusion");
            foreach (Material finish in shadowMaterialsForSkin)
            {
                finish.SetTexture("_MainTex", albedo);
                finish.SetTexture("_BumpMap", normals);
                finish.SetTexture("_RoughnessMap", roughness);
                finish.SetTexture("_OcclusionMap", ambient);
            }
            shadowSkin = blackShape.AddComponent<SkinnedMeshRenderer>();
            shadowSkin.sharedMesh = LoadBlackShapeMesh();
            shadowSkin.bones = shadowRig;
            shadowSkin.quality = SkinQuality.Bone4;
            shadowSkin.rootBone = shadowRig[0];
            shadowSkin.sharedMaterials = shadowMaterialsForSkin;
            shadowSkin.localBounds = new Bounds(Vector3.up * 1.10f, new Vector3(3.2f, 3.4f, 3.6f));
            shadowSkin.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            shadowBody = ShadowBone(shadowRig, "Root");
            shadowHead = ShadowBone(shadowRig, "Head");
            shadowChest = ShadowBone(shadowRig, "Chest");
            shadowLeftArm = ShadowBone(shadowRig, "UpperArm.L");
            shadowLeftElbow = ShadowBone(shadowRig, "Forearm.L");
            shadowRightArm = ShadowBone(shadowRig, "UpperArm.R");
            shadowRightElbow = ShadowBone(shadowRig, "Forearm.R");
            shadowLeftLeg = ShadowBone(shadowRig, "Thigh.L");
            shadowLeftShin = ShadowBone(shadowRig, "Shin.L");
            shadowRightLeg = ShadowBone(shadowRig, "Thigh.R");
            shadowRightShin = ShadowBone(shadowRig, "Shin.R");
            shadowAimIndex = System.Array.IndexOf(shadowRig, shadowHead);
            PoseShadowRig(shadowRig, "Idle", 0f);
            blackShape.SetActive(false);
        }

        private Mesh LoadBlackShapeMesh()
        {
            TextAsset baked = Resources.Load<TextAsset>("Surfaces/Schim134/Sculpt");
            if (baked == null) throw new System.IO.InvalidDataException("Missing Schim134/Sculpt. Install the complete Hotfix 134 Assets folder.");
            using var stream = new System.IO.MemoryStream(baked.bytes);
            using var read = new System.IO.BinaryReader(stream);
            if (read.ReadUInt32() != 0x344F4448u)
                throw new System.IO.InvalidDataException("The Black Shape asset has an unexpected format.");

            int count = read.ReadInt32();
            int materials = read.ReadInt32();
            int boneCount = read.ReadInt32();
            int clipCount = read.ReadInt32();
            var faceCounts = new int[materials];
            for (int i = 0; i < materials; i++) faceCounts[i] = read.ReadInt32();

            shadowRig = new Transform[boneCount];
            shadowRest = new Vector3[boneCount];
            var parents = new int[boneCount];
            for (int i = 0; i < boneCount; i++)
            {
                string name = System.Text.Encoding.UTF8.GetString(read.ReadBytes(read.ReadByte()));
                parents[i] = read.ReadInt32();
                shadowRest[i] = ReadShadowVector(read);
                shadowRig[i] = Node(name, blackShape.transform, Vector3.zero).transform;
            }
            // Parent references can point forward in the serialized bone table.
            for (int i = 0; i < boneCount; i++)
            {
                shadowRig[i].SetParent(parents[i] < 0 ? blackShape.transform : shadowRig[parents[i]], false);
                shadowRig[i].localPosition = shadowRest[i];
            }

            var vertices = new Vector3[count];
            var normals = new Vector3[count];
            var uv = new Vector2[count];
            var weights = new BoneWeight[count];
            for (int i = 0; i < count; i++)
            {
                vertices[i] = ReadShadowVector(read);
                normals[i] = ReadShadowVector(read);
                uv[i] = new Vector2(read.ReadSingle(), read.ReadSingle());
                int a = read.ReadByte(), b = read.ReadByte(), c = read.ReadByte(), d = read.ReadByte();
                weights[i] = new BoneWeight
                {
                    boneIndex0 = a, boneIndex1 = b, boneIndex2 = c, boneIndex3 = d,
                    weight0 = read.ReadSingle(), weight1 = read.ReadSingle(),
                    weight2 = read.ReadSingle(), weight3 = read.ReadSingle()
                };
            }
            var poses = new Matrix4x4[boneCount];
            for (int i = 0; i < boneCount; i++)
                poses[i] = shadowRig[i].worldToLocalMatrix * blackShape.transform.localToWorldMatrix;

            var mesh = new Mesh
            {
                name = "Schim 134 — outward facing skin",
                indexFormat = count > 65535 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16,
                vertices = vertices, normals = normals, uv = uv,
                bindposes = poses, boneWeights = weights, subMeshCount = materials
            };
            for (int part = 0; part < materials; part++)
            {
                var triangles = new int[faceCounts[part] * 3];
                for (int i = 0; i < triangles.Length; i++) triangles[i] = read.ReadInt32();
                mesh.SetTriangles(triangles, part);
            }
            mesh.RecalculateTangents();

            for (int clipIndex = 0; clipIndex < clipCount; clipIndex++)
            {
                string name = System.Text.Encoding.UTF8.GetString(read.ReadBytes(read.ReadByte()));
                var clip = new ShadowClip { Duration = read.ReadSingle() };
                int samples = read.ReadInt32();
                clip.Positions = new Vector3[samples][];
                clip.Rotations = new Quaternion[samples][];
                for (int sample = 0; sample < samples; sample++)
                {
                    clip.Positions[sample] = new Vector3[boneCount];
                    clip.Rotations[sample] = new Quaternion[boneCount];
                    for (int bone = 0; bone < boneCount; bone++)
                    {
                        clip.Positions[sample][bone] = ReadShadowVector(read);
                        clip.Rotations[sample][bone] = new Quaternion(read.ReadSingle(), read.ReadSingle(), read.ReadSingle(), read.ReadSingle());
                    }
                }
                shadowClips.Add(name, clip);
            }
            if (stream.Position != stream.Length)
                throw new System.IO.InvalidDataException("The Black Shape asset contains unread data.");
            runtimeAssets.Add(mesh);
            return mesh;
        }

        private static Vector3 ReadShadowVector(System.IO.BinaryReader read) =>
            new Vector3(read.ReadSingle(), read.ReadSingle(), read.ReadSingle());

        private static bool LoopShadowClip134(string animation) =>
            animation == "Idle" || animation == "Walk" || animation == "Peek" ||
            animation == "DoorWalk" || animation == "EscapeRun" || animation == "LowEscape";

        private static void FrameShadow134(ShadowClip clip, string animation, float time,
            out int first, out int next, out float fraction)
        {
            float position = LoopShadowClip134(animation) ? Mathf.Repeat(time, clip.Duration) :
                Mathf.Clamp(time, 0f, clip.Duration);
            float frame = position / clip.Duration * (clip.Positions.Length - 1);
            first = Mathf.Clamp(Mathf.FloorToInt(frame), 0, clip.Positions.Length - 1);
            next = Mathf.Min(first + 1, clip.Positions.Length - 1);
            fraction = frame - first;
        }

        private void PoseShadowRig(Transform[] skeleton, string animation, float time)
        {
            bool look = animation != "EscapeRun" && animation != "LowEscape" && animation != "Pounce" &&
                (skeleton != shadowRig || stalkState != StalkState.Escaping);
            BlendShadowRig134(skeleton, animation, time, animation, time, 0f, look);
        }

        // Blend authored local rotations, not world-space vertex positions or bone scales.
        private void BlendShadowRig134(Transform[] skeleton, string from, float fromTime,
            string to, float toTime, float blend, bool look)
        {
            ShadowClip a = shadowClips[from], b = shadowClips[to];
            FrameShadow134(a, from, fromTime, out int af, out int an, out float at);
            FrameShadow134(b, to, toTime, out int bf, out int bn, out float bt);
            for (int i = 0; i < skeleton.Length; i++)
            {
                Vector3 p = Vector3.Lerp(a.Positions[af][i], a.Positions[an][i], at);
                Quaternion r = Quaternion.Slerp(a.Rotations[af][i], a.Rotations[an][i], at);
                if (blend > 0f)
                {
                    p = Vector3.Lerp(p, Vector3.Lerp(b.Positions[bf][i], b.Positions[bn][i], bt), blend);
                    r = Quaternion.Slerp(r, Quaternion.Slerp(b.Rotations[bf][i], b.Rotations[bn][i], bt), blend);
                }
                skeleton[i].localPosition = shadowRest[i] + p;
                skeleton[i].localRotation = r;
            }
            if (look) LookTowardPlayer(skeleton[shadowAimIndex]);
        }

        private void LightBlackShape(float level)
        {
            shadowReveal = Mathf.MoveTowards(shadowReveal, level, Time.deltaTime * (level > shadowReveal ? 5f : 2.9f));
            shadowSkinLighting.SetFloat("_Reveal", shadowReveal);
            shadowSkin.SetPropertyBlock(shadowSkinLighting);
        }

        private void SetupBlackShapeAudio()
        {
            shadowFootsteps = AudioAt(room.transform, "Shadow footsteps", Vector3.zero, true);
            shadowFootsteps.minDistance = 1.3f;
            shadowFootsteps.maxDistance = 11f;
            stockroomTheftAudio = AudioAt(room.transform, "Cartons shifting in the dark", StockroomSound, true);
            stockroomTheftAudio.minDistance = 2.8f;
            shuffledCartons = Sound("Carton and shelf knock", 109, 371, .51f, 18f, true);
        }

        private void StopBlackShape()
        {
            outdoorStalkerPreview = false;
            generatorSabotage = false;
            shadowRetaliationAt = -1f;
            if (ShadowAttackActive) RestoreShadowCamera();
            blackShape.SetActive(false);
            shadowArea = ShadowArea.None;
            shadowReveal = 0f;
            shadowSkinLighting.SetFloat("_Reveal", 0f);
            shadowSkin.SetPropertyBlock(shadowSkinLighting);
            shadowTestLeap = theftAttempted = false;
            darkExposure = 0;
            shadowLeapAt = -1f;
            ResetStalker();
            shadowAppearsAt = Time.time + 3.4f;
            nextShadowHit = shadowAppearsAt + 5.2f;
            shadowFootsteps.Stop();
            stockroomTheftAudio.Stop();
            StopShadowApproachLoop();
        }

        private void BeginShadowLeap(float now, bool isTest, bool retaliation = false)
        {
            if (testMode && outdoorStalkerPreview) isTest = true;
            if (ShadowAttackActive || (!isTest && !retaliation && !PlayerCanReact)) return;
            if (!isTest && now < shadowCooldownUntil)
            {
                if (retaliation) StopBlackShape();
                return;
            }
            shadowRetaliationAt = retaliation ? now : -1f;
            if (tentacleActive || creatureWarningAt >= 0f) RepelTentacle();
            Transform camera = roomCamera.transform;
            // Blend from the actual stalking/escape pose, including when a fleeing actor is shot.
            if (attackStartPositions == null)
            {
                attackStartPositions = new Vector3[shadowRig.Length];
                attackStartRotations = new Quaternion[shadowRig.Length];
            }
            for (int i = 0; i < shadowRig.Length; i++)
            {
                attackStartPositions[i] = shadowRig[i].localPosition;
                attackStartRotations[i] = shadowRig[i].localRotation;
            }
            leapStartFacing = blackShape.transform.rotation;
            wokeOutside = false;
            shadowCameraHome = camera.localPosition;
            shadowCameraAim = camera.localRotation;
            shadowLeapFrom = blackShape.transform.position;
            Vector3 towardFace = camera.parent.InverseTransformDirection(
                ShadowFacePoint(shadowHead) - camera.position);
            shadowThreatAim = Quaternion.LookRotation(towardFace, Vector3.up);
            shadowLeapAt = now;
            shadowImpactPlayed = shadowStingPlayed = false;
            shadowTestLeap = isTest;
            darkExposure = 0f;
            blackShape.SetActive(true);
            shadowFootsteps.Stop();
            StopShadowApproachLoop();
        }

        private void AnimateShadowLeap(float now)
        {
            Transform camera = roomCamera.transform;
            float age = now - shadowLeapAt;
            if (!shadowStingPlayed && age >= .125f)
            {
                shadowStingPlayed = true;
                PlayShadowSting();
            }
            shadowImpactLight.intensity = .43f * Mathf.SmoothStep(0f, 1f,
                Mathf.InverseLerp(.25f, ShadowContact, age)) *
                (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(ShadowCut - .05f, ShadowCut, age)));
            if (!shadowImpactPlayed && age >= ShadowContact)
            {
                shadowImpactPlayed = true;
                effects.PlayOneShot(hit, .52f);
                if (!shadowTestLeap)
                {
                    shadowCooldownUntil = now + ShadowCooldown;
                    ApplyClerkDamage(ShadowHitDamage, "The Black Shape", "The Black Shape caught you.");
                    if (clerkHP == 0)
                    {
                        StopBlackShape();
                        RefreshMode();
                        return;
                    }
                    if (shadowRetaliationAt < 0f) shift.RecordShadowCatch();
                }
            }
            if (age >= ShadowCut && !wokeOutside)
            {
                // Relocate while both lids cover the screen. ArrivalFeet is the normal exterior spawn.
                wokeOutside = true;
                controller.enabled = false;
                controller.transform.position = safeFeet = ArrivalFeet;
                yaw = ArrivalYaw;
                pitch = 3f;
                fallingSpeed = 0f;
                controller.transform.rotation = Quaternion.Euler(0, yaw, 0);
                controller.enabled = true;
                shadowCameraAim = shadowThreatAim = Quaternion.Euler(pitch, 0, 0);
                blackShape.SetActive(false);
            }
            if (age >= ShadowLeapLength)
            {
                RestoreShadowCamera();
                shadowLeapAt = -1f;
                shadowArea = ShadowArea.None;
                outdoorStalkerPreview = false;
                if (!shadowTestLeap) shadowCooldownUntil = now + ShadowCooldown;
                shadowAppearsAt = Mathf.Max(shadowCooldownUntil, now + (shadowRetaliationAt >= 0f ? 25f : Random.Range(12f, 16f)));
                shadowRetaliationAt = -1f;
                nextShadowHit = shadowAppearsAt + 5.2f;
                ResetStalker();
                if (!shadowTestLeap) Say("You come to on the pavement outside the pharmacy.   -" + ShadowHitDamage + " HP", 3f);
                return;
            }

            float recoil = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(ShadowContact, ShadowContact + .13f, age));
            float fall = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(ShadowCut - .015f, ShadowWake + .20f, age));
            float recover = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(1.61f, ShadowLeapLength, age));
            float down = fall * (1f - recover);
            camera.localPosition = shadowCameraHome + new Vector3(.10f * down, -1.32f * down + .055f * recoil * (1f - fall), -.08f * down);
            float turn = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0f, .27f, age)) * (1f - recover);
            camera.localRotation = Quaternion.Slerp(shadowCameraAim, shadowThreatAim, turn) *
                Quaternion.Euler(-14f * recoil * (1f - fall) + 32f * down, 13f * down, 47f * down);
            roomCamera.fieldOfView = 62f - recoil * (1f - fall) * 5f;

            Transform actor = blackShape.transform;
            if (!wokeOutside)
            {
                float crouch = Mathf.Sin(Mathf.PI * Mathf.InverseLerp(0f, .18f, age));
                float flight = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.125f, ShadowContact, age));
                float close = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.30f, ShadowContact, age));
                actor.rotation = Quaternion.Slerp(leapStartFacing,
                    Quaternion.LookRotation(Vector3.ProjectOnPlane(camera.forward, Vector3.up), Vector3.up),
                    Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0f, .20f, age)));
                actor.position = shadowLeapFrom + Vector3.up * (-.025f * crouch + Mathf.Sin(flight * Mathf.PI) * .18f);
                PoseShadowRig(shadowRig, "Pounce", age);
                float intoLeap = Mathf.SmoothStep(0f, 1f, age / .16f);
                if (intoLeap < 1f)
                    for (int i = 0; i < shadowRig.Length; i++)
                    {
                        shadowRig[i].localPosition = Vector3.Lerp(attackStartPositions[i], shadowRig[i].localPosition, intoLeap);
                        shadowRig[i].localRotation = Quaternion.Slerp(attackStartRotations[i], shadowRig[i].localRotation, intoLeap);
                    }

                Vector3 face = camera.TransformPoint(new Vector3(.012f, .012f, .60f + recoil * .035f));
                Vector3 offset = face - ShadowFacePoint(shadowHead);
                actor.position += new Vector3(offset.x * flight, offset.y * close, offset.z * flight);
                LightBlackShape(Mathf.Lerp(lampOn ? .62f : .32f, 1f, close));

            }
            else blackShape.SetActive(false);


        }

        private void RestoreShadowCamera()
        {
            if (shadowImpactLight != null) shadowImpactLight.intensity = 0f;
            blackShape.SetActive(false);
            if (wokeOutside || screen == ScreenAt.None)
            {
                // The leap can roll the camera; free movement must never inherit that roll or offset.
                dialogueView = 0f;
                roomCamera.transform.localPosition = Vector3.up * 1.66f;
                roomCamera.transform.localRotation = Quaternion.Euler(pitch, 0f, 0f);
            }
            else
            {
                roomCamera.transform.localPosition = shadowCameraHome;
                roomCamera.transform.localRotation = shadowCameraAim;
            }
            roomCamera.fieldOfView = 62f;
        }

        private void DrawShadowAttack()
        {
            float age = Time.time - shadowLeapAt;
            float closure = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(ShadowCut - .075f, ShadowCut, age));
            closure *= 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(ShadowWake, ShadowWake + .48f, age));
            // One involuntary second blink before the player stands up.
            closure = Mathf.Max(closure, Mathf.SmoothStep(0f, .86f, Mathf.InverseLerp(1.59f, 1.73f, age)) *
                (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(1.75f, 2.04f, age))));
            if (closure <= 0f) return;
            float lid = Mathf.Ceil(Screen.height * .5f * closure);
            Fill(new Rect(0, 0, Screen.width, lid), Color.black);
            Fill(new Rect(0, Screen.height - lid, Screen.width, lid), Color.black);
        }
    }
}
