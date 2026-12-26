using UnityEngine;

namespace HollowApothecary
{
    public sealed partial class ApothecaryPrototype
    {
        private const float FlashlightRange = 16f;
        private float flashlightPower = 3.65f;
        private Light paperFill, shelfLight, stockroomLight;
        private readonly RaycastHit[] beamHits = new RaycastHit[18];
        private const int InkLightCount = 13;
        private readonly Vector4[] inkLights = new Vector4[InkLightCount];
        private readonly Vector4[] inkDirections = new Vector4[InkLightCount], inkFalloff = new Vector4[InkLightCount];

        private void BuildFlashlight(Transform eyes)
        {
            // The cone starts at the left-hand lens and meets the reticle at counter distance.
            Vector3 lens = new Vector3(0f, 0f, .035f);
            examinationLamp = Node("Handheld flashlight", eyes, lens).AddComponent<Light>();
            examinationLamp.transform.localRotation = Quaternion.identity;
            examinationLamp.type = LightType.Spot;
            examinationLamp.color = new Color32(244, 241, 225, 255);
            examinationLamp.range = FlashlightRange;
            examinationLamp.intensity = flashlightPower * brightness;
            examinationLamp.spotAngle = 63f;
            examinationLamp.innerSpotAngle = 29f;
            examinationLamp.renderMode = LightRenderMode.ForcePixel;
            SetContactShadows(examinationLamp, .062f);
            examinationLamp.shadowStrength = .94f;
            examinationLamp.shadowBias = .035f;
            examinationLamp.shadowNormalBias = .055f;
            examinationLamp.cullingMask &= ~((1 << HeldPaperLayer) | (1 << PortraitLayer));
            examinationLamp.cookie = FlashlightCookie();
            examinationLamp.enabled = false;
        }

        private Texture2D FlashlightCookie()
        {
            const int size = 128;
            var cookie = new Texture2D(size, size, TextureFormat.RGBA32, true, true)
            {
                name = "Flashlight reflector",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Trilinear
            };
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                Vector2 v = new Vector2((x + .5f) / size - .5f, (y + .5f) / size - .5f) * 2f;
                float r = v.magnitude;
                float hot = 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.07f, .64f, r));
                float spill = 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.36f, .98f, r));
                byte power = (byte)((hot * .40f + spill * .60f) * 255);
                pixels[y * size + x] = new Color32(power, power, power, power);
            }
            cookie.SetPixels32(pixels);
            cookie.Apply(true, true);
            runtimeAssets.Add(cookie);
            return cookie;
        }

        private void UpdateFlashlight()
        {
            bool switchedOn = lampOn && !examinationLamp.enabled;
            examinationLamp.enabled = lampOn;
            // Only the item being inspected receives this fill. It cannot reveal watermarks or light the room.
            paperFill.enabled = (mainsOn || lampOn) && (heldSheet != null || holdingCard);
            paperFill.intensity = (mainsOn ? 3.35f : 2.7f) * Mathf.Max(.94f, brightness);
            if (!lampOn) return;
            float distance = FlashlightRange;
            Transform aim = roomCamera.transform;
            Ray center = roomCamera.ViewportPointToRay(new Vector3(.5f,.5f,0));
            examinationLamp.transform.SetPositionAndRotation(aim.position + center.direction * .035f, Quaternion.LookRotation(center.direction, aim.up));
            int hitCount = Physics.RaycastNonAlloc(center.origin, center.direction, beamHits, FlashlightRange,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < hitCount; i++)
            {
                RaycastHit hit = beamHits[i];
                if (hit.distance >= distance) continue;
                Renderer surface = hit.collider.GetComponent<Renderer>();
                Material glazing = surface == null ? null : surface.sharedMaterial;
                if (glazing != null && (glazing == clearPane || glazing == rainPane || glazing == streetPane)) continue;
                distance = hit.distance;
            }
            float near = Mathf.SmoothStep(.26f, .78f, Mathf.InverseLerp(.25f, 1.50f, distance));
            float wanted = Mathf.SmoothStep(near, 3.9f, Mathf.InverseLerp(1.50f, 5.80f, distance));
            if (screen == ScreenAt.Dialogue)
            {
                float examPower = EyeCloseUp ? .84f : mouthRequested ? 1.54f : 1.23f;
                wanted = Mathf.Min(wanted, examPower);
            }
            else if (VisitorReachable)
            {
                Vector3 face = head.position - aim.position;
                if (face.sqrMagnitude < 7f && Vector3.Dot(face.normalized, aim.forward) > .91f)
                    wanted = Mathf.Min(wanted, 1.38f);
            }
            flashlightPower = switchedOn ? wanted : Mathf.Lerp(flashlightPower, wanted,
                Time.deltaTime * (wanted < flashlightPower ? 22f : 10f));
            examinationLamp.intensity = flashlightPower * brightness;
        }

        private void UpdateInkLighting()
        {
            WriteInkLight(0, examinationLamp);
            WriteInkLight(1, counterLamp);
            WriteInkLight(2, customerLight);
            WriteInkLight(3, shelfLight);
            WriteInkLight(4, stockroomLight);
            WriteInkLight(5, paperLight);
            WriteInkLight(6, paperFill);
            for (int i = 0; i < ceilingLights.Length; i++) WriteInkLight(7 + i, ceilingLights[i]);
            WriteInkLight(11, entryLight);
            WriteInkLight(12, stockBenchLamp);
            worldInk.SetVectorArray("_InkLights", inkLights);
            worldInk.SetVectorArray("_InkDirections", inkDirections);
            worldInk.SetVectorArray("_InkFalloff", inkFalloff);
        }

        private void WriteInkLight(int slot, Light source)
        {
            Vector3 at = source.transform.position, forward = source.transform.forward;
            bool point = source.type == LightType.Point;
            float outer = point ? -2f : Mathf.Cos(source.spotAngle * Mathf.Deg2Rad * .5f);
            float inner = point ? -1f : Mathf.Cos(source.innerSpotAngle * Mathf.Deg2Rad * .5f);
            float weight = source.enabled ? Mathf.Sqrt(source.intensity) : 0;
            inkLights[slot] = new Vector4(at.x, at.y, at.z, source.range);
            inkDirections[slot] = new Vector4(forward.x, forward.y, forward.z, outer);
            inkFalloff[slot] = new Vector4(inner, weight, 0, 0);
        }

        private bool TargetHasLight(ActionAt action)
        {
            if (lampOn || AtCounter() || action == ActionAt.Computer || action == ActionAt.Phone || action == ActionAt.LooseItem || action == ActionAt.ShopSwitch || action == ActionAt.Revolver || action == ActionAt.Bat || action == ActionAt.StockDoor || action == ActionAt.DisposalDoor || action == ActionAt.StaffDoor ||
                action == ActionAt.StaffBolt || action == ActionAt.StreetPanel || action == ActionAt.StreetLatch ||
                action == ActionAt.OutsideKey || action == ActionAt.Car || action == ActionAt.Generator && !MainsOff)
                return true;
            if (InStockroom || (mainsOn && (InDispensary(controller.transform.position) || InDisposalRoom(controller.transform.position)))) return true;
            return action == ActionAt.Box || action == ActionAt.StockSlot;
        }
    }
}
