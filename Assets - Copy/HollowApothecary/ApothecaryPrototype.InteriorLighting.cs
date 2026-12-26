using UnityEngine;

namespace HollowApothecary
{
    public sealed partial class ApothecaryPrototype
    {
        private const int ExteriorLayer = 11, CeilingLayer = 12;
        private const int InteriorLightMask = ~((1 << ExteriorLayer) | (1 << PortraitLayer));
        private readonly Light[] ceilingLights = new Light[4], ceilingWash = new Light[4];
        private Light entryLight;

        private void BuildExterior()
        {
            int first = room.transform.childCount;
            BuildStreet();
            BuildExteriorFinish144();
            for (int i = first; i < room.transform.childCount; i++)
                foreach (Transform part in room.transform.GetChild(i).GetComponentsInChildren<Transform>(true))
                    part.gameObject.layer = ExteriorLayer;
        }

        private void BuildInteriorLighting()
        {
            var opal = new Color32(246, 232, 199, 255);
            Material diffuser = MainsMaterial(opal, .25f, .55f);
            for (int i = 0; i < ceilingLights.Length; i++)
            {
                bool staffSide = i < 2;
                Vector3 at = new Vector3(i % 2 == 0 ? -2.05f : 2.05f, 2.825f, staffSide ? -2.13f : 2.13f);
                string title = staffSide ? "Staff ceiling fixture" : "Waiting room ceiling fixture";
                Transform fixture = Node(title, room.transform, at).transform;
                Cube("Mounted metal canopy", fixture, new Vector3(0, .154f, 0), new Vector3(1.19f, .09f, .33f), painted);
                Cube("Opal cover", fixture, new Vector3(0, .073f, 0), new Vector3(1.09f, .075f, .278f), diffuser);
                for (int side = -1; side <= 1; side += 2)
                    Cube("End cap", fixture, new Vector3(side * .56f, .098f, 0),
                        new Vector3(.057f, .108f, .303f), iron);
                // Omnidirectional diffuse light below the cover illuminates the
                // walls and room, not just a bright cone on the worktop.
                ceilingLights[i] = PutLight(title + " opal spill", LightType.Point,
                    at - Vector3.up * .19f, opal, staffSide ? 1.55f : 1.37f, 5.10f);
                ceilingLights[i].cullingMask = InteriorLightMask;
                ceilingLights[i].renderMode = LightRenderMode.ForcePixel;
                ceilingLights[i].shadows = LightShadows.None;
                // Keep softer directional contact shadows without six shadow
                // passes per point light. These two components share mains state.
                ceilingWash[i] = ShopSpot(title + " soft contact light", at - Vector3.up * .035f,
                    at + Vector3.down, opal, staffSide ? .95f : .90f, 5.0f, 146f, 115f);
                ceilingWash[i].shadowStrength = .65f;
            }

            var entry = new Vector3(-.90f, 2.403f, 4.41f);
            Cube("Door vestibule lamp housing", room.transform, entry + new Vector3(0, .094f, .093f),
                new Vector3(.48f, .16f, .143f), iron);
            Cube("Door vestibule lamp cover", room.transform, entry + new Vector3(0, .038f, .056f),
                new Vector3(.43f, .078f, .076f), diffuser);
            entryLight = ShopSpot("Door vestibule downlight", entry, new Vector3(-.90f, .88f, 3.55f), opal,
                2.60f, 3.55f, 93f, 64f);
        }

        private static void SetViewModelCasting(GameObject model, bool worldCaster)
        {
            foreach (Renderer part in model.GetComponentsInChildren<Renderer>(true))
                part.shadowCastingMode = worldCaster ? UnityEngine.Rendering.ShadowCastingMode.On :
                    UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        private static void SetContactShadows(Light light, float nearPlane)
        {
            light.shadows = LightShadows.Soft;
            light.shadowResolution = UnityEngine.Rendering.LightShadowResolution.High;
            light.shadowNearPlane = nearPlane;
            light.shadowBias = .024f;
            light.shadowNormalBias = .105f;
        }

        private Light ShopSpot(string title, Vector3 at, Vector3 aim, Color color,
            float intensity, float reach, float cone, float core)
        {
            Light lamp = PutLight(title, LightType.Spot, at, color, intensity, reach);
            lamp.transform.LookAt(aim, Vector3.forward);
            lamp.spotAngle = cone;
            lamp.innerSpotAngle = core;
            lamp.cullingMask = InteriorLightMask;
            lamp.renderMode = LightRenderMode.ForcePixel;
            SetContactShadows(lamp, .09f);
            lamp.shadowStrength = .81f;
            return lamp;
        }
    }
}
