using UnityEngine;

namespace HollowApothecary
{
    public sealed partial class ApothecaryPrototype
    {
        private readonly struct Look
        {
            public readonly Vector3 Head;
            public readonly float Jaw, Cheeks, Nose, NoseWidth, Eyes, EyeHeight, EyeWidth, LipWidth;
            public readonly Color32 Skin, Hair, Iris, Coat;
            public readonly int Haircut;
            public readonly float Stubble, Age;

            public Look(Vector3 head, float jaw, float cheeks, float nose, float noseWidth, float eyes, float eyeHeight,
                float eyeWidth, float lipWidth, int haircut, float stubble, float age, Color32 skin, Color32 hair,
                Color32 iris, Color32 coat)
            {
                Head = head; Jaw = jaw; Cheeks = cheeks; Nose = nose; NoseWidth = noseWidth; Eyes = eyes;
                EyeHeight = eyeHeight; EyeWidth = eyeWidth; LipWidth = lipWidth;
                Haircut = haircut; Stubble = stubble; Age = age; Skin = skin; Hair = hair; Iris = iris; Coat = coat;
            }
        }

        private static Color32 Rgb(byte red, byte green, byte blue) => new Color32(red, green, blue, 255);

        private static readonly Look[] Looks =
        {
            new Look(new Vector3(.98f,.89f,1.02f), .79f,1.15f,.62f,1.14f,.032f,.031f,1.08f,.91f, 3,0,.15f,
                Rgb(204,157,133), Rgb(108,58,38), Rgb(109,118,77), Rgb(125,106,77)), // Noor
            new Look(new Vector3(.95f,1.05f,1f), .91f,.89f,1.16f,.82f,.030f,.033f,.94f,1.04f, 1,0,.64f,
                Rgb(178,132,110), Rgb(64,49,42), Rgb(79,95,104), Rgb(105,60,62)), // Mara
            new Look(new Vector3(1.08f,.97f,1.08f), 1.25f,1.05f,.93f,1.23f,.036f,.019f,.83f,1.13f, 5,.95f,.58f,
                Rgb(183,140,113), Rgb(75,62,52), Rgb(96,105,90), Rgb(73,84,72)), // Bas
            new Look(new Vector3(.92f,1.02f,1.04f), .72f,1.12f,.86f,.73f,.034f,.027f,1.12f,1.08f, 2,0,.82f,
                Rgb(205,167,138), Rgb(151,146,128), Rgb(114,143,137), Rgb(113,98,89)), // Ada
            new Look(new Vector3(1.06f,1.10f,.98f), .98f,.91f,1.39f,.94f,.029f,.023f,.90f,.93f, 4,.68f,.80f,
                Rgb(194,146,115), Rgb(92,84,72), Rgb(102,95,79), Rgb(70,78,93)), // Wim
            new Look(new Vector3(.98f,1.07f,1.04f), 1.11f,.98f,.79f,1.25f,.037f,.025f,.99f,1.17f, 0,.23f,.20f,
                Rgb(148,105,83), Rgb(48,39,33), Rgb(73,63,48), Rgb(80,76,67)), // Daan
            new Look(new Vector3(1.01f,.86f,1f), .85f,1.23f,.69f,1.26f,.038f,.033f,1.07f,1.10f, 1,0,.10f,
                Rgb(156,110,91), Rgb(41,35,34), Rgb(83,68,53), Rgb(111,72,54)), // Cato
            new Look(new Vector3(1.04f,1.03f,1.05f), 1.23f,.90f,1.20f,.87f,.034f,.025f,.86f,1.10f, 0,.82f,.52f,
                Rgb(205,154,122), Rgb(116,83,65), Rgb(108,96,79), Rgb(76,83,101)), // Ivo
            new Look(new Vector3(1.13f,.93f,.99f), 1.13f,1.20f,.82f,1.16f,.035f,.023f,1.12f,1.12f, 2,0,.90f,
                Rgb(183,145,127), Rgb(160,148,134), Rgb(109,104,68), Rgb(88,77,68)), // Ella
            new Look(new Vector3(.89f,1.13f,1.03f), .80f,.85f,1.16f,.76f,.026f,.028f,.89f,.91f, 4,.39f,.34f,
                Rgb(196,157,124), Rgb(48,42,37), Rgb(78,66,57), Rgb(65,87,77)), // Sef
            new Look(new Vector3(1.03f,.91f,1.02f), .94f,1.24f,.73f,.98f,.036f,.034f,1.19f,1.14f, 3,0,.38f,
                Rgb(215,175,146), Rgb(128,94,54), Rgb(101,124,116), Rgb(87,70,96)) // Fien
        };

        private readonly Texture2D[] complexionTextures = new Texture2D[Looks.Length];
        private readonly Transform[] ears = new Transform[2];
        private int currentLookIndex, identity101;
        private static readonly float[] ShoulderWidths = { .99f, .98f, 1.06f, 1.00f, 1.03f, 1.01f, .99f, 1.04f, 1.04f, .99f, 1.00f };
        private static readonly float[] CoatDepths = { 1.00f, 1.00f, 1.05f, 1.03f, 1.02f, 1.00f, .99f, 1.03f, 1.06f, .99f, 1.01f };
        private Look CurrentLook => Looks[currentLookIndex];

        // Atlas coordinates measured from the top of each 512 x 256 face.
        // Inner and outer distances from centre, arch height and tip drop.
        private static readonly Vector4[] LowerBrowBand = {
            new Vector4(8,59,92,6), new Vector4(8,53,89,6), new Vector4(12,57,102,6),
            new Vector4(6,63,94,6), new Vector4(6,50,98,7), new Vector4(12,65,99,5),
            new Vector4(11,68,90,6), new Vector4(12,55,96,7), new Vector4(8,65,95,8),
            new Vector4(4,47,94,6), new Vector4(8,67,88,7)
        };

        private Texture2D LoadSingleBrowFace(int index)
        {
            var original = Resources.Load<Texture2D>("Customers30/Complexion" + index.ToString("D2"));
            if (original == null || index >= LowerBrowBand.Length || original.width != original.height * 2)
                return original;

            // Read only once per look, including compressed textures without CPU read access.
            const int w = 512, h = 256;
            var previous = RenderTexture.active;
            bool oldWrite = GL.sRGBWrite;
            var buffer = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            var result = new Texture2D(w, h, TextureFormat.RGBA32, true, false)
            {
                name = original.name + " - single brow", wrapMode = original.wrapMode,
                filterMode = FilterMode.Trilinear, anisoLevel = original.anisoLevel
            };
            runtimeAssets.Add(result);
            try
            {
                GL.sRGBWrite = QualitySettings.activeColorSpace == ColorSpace.Linear;
                Graphics.Blit(original, buffer);
                RenderTexture.active = buffer;
                result.ReadPixels(new Rect(0, 0, w, h), 0, 0, false);
            }
            finally
            {
                RenderTexture.active = previous;
                GL.sRGBWrite = oldWrite;
                RenderTexture.ReleaseTemporary(buffer);
            }
            Color32[] pixels = result.GetPixels32();
            Vector4 band = LowerBrowBand[index];
            // Reconstruct just the fine second arc from the adjacent socket shading.
            // Keep the broader upper brow, bridge, eyelids and mouth in the same UVs.
            for (int x = 183; x < 329; ++x)
            {
                float dx = Mathf.Abs(x - 255.5f);
                float edge = Mathf.Min(dx - band.x, band.y - dx);
                if (edge < -3f) continue;
                float t = Mathf.InverseLerp(band.x, band.y, dx);
                float mid = band.z + 3f * Mathf.Pow(Mathf.Max(0f, 1f - t * 2.45f), 2f)
                    + band.w * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.48f, 1f, t));
                int upper = Mathf.FloorToInt(mid - 5.85f), lower = Mathf.CeilToInt(mid + 5.85f);
                Color a = pixels[(h - 1 - upper) * w + x];
                Color b = pixels[(h - 1 - lower) * w + x];
                float weight = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-3f, 1f, edge));
                for (int y = upper + 1; y < lower; ++y)
                {
                    int k = (h - 1 - y) * w + x;
                    float blend = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(6f, 4.65f, Mathf.Abs(y - mid)));
                    Color skinTone = Color.Lerp(a, b, (y - upper) / (float)(lower - upper));
                    pixels[k] = Color.Lerp(pixels[k], skinTone, weight * blend);
                }
            }
            result.SetPixels32(pixels);
            result.Apply(true, true);
            return result;
        }

        private void ApplyLook(int index)
        {
            identity101 = Mathf.Clamp(index,0,32); currentLookIndex=identity101%11;
            Look look = CurrentLook;
            body.localScale = new Vector3(ShoulderWidths[currentLookIndex], 1f, CoatDepths[currentLookIndex]);
            // Keep the head's own proportions independent of the body build.
            head.localScale = new Vector3(Mathf.Lerp(1f,look.Head.x,.74f) * .96f / body.localScale.x,
                Mathf.Lerp(1f,look.Head.y,.74f) * .91f, Mathf.Lerp(1f,look.Head.z,.74f) * .96f / body.localScale.z);
            coat.color = look.Coat;
            lining.color = Color.Lerp(look.Coat, Rgb(50, 44, 38), .61f);
            SelectBlenderModel(currentLookIndex);
            ApplyWardrobe(currentLookIndex);
            skin.color = look.Skin;
            UpdateCustomerNeck();
            hair.color = look.Hair;
            lockMaterial.color = Color.Lerp(look.Hair, Color.black, .16f);
            lips.color = Color.Lerp(look.Skin, Rgb(107, 50, 50), Mathf.Lerp(.39f, .57f, 1f - look.Age));
            palmCrease.color = Color.Lerp(look.Skin, Rgb(95, 58, 48), .25f);
            nailMaterial.color = Color.Lerp(look.Skin, Rgb(231, 192, 167), .33f);

            if (complexionTextures[currentLookIndex] == null)
                complexionTextures[currentLookIndex] = LoadSingleBrowFace(currentLookIndex);
            Texture2D complexion = complexionTextures[currentLookIndex];
            faceMaterial.color = complexion == null ? look.Skin : Color.white;
            faceMaterial.mainTexture = complexion == null ? skin.mainTexture : complexion;

            if (hairCuts[currentLookIndex] == null)
                hairCuts[currentLookIndex] = BuildCustomerHair(currentLookIndex);
            for (int i = 0; i < hairCuts.Length; i++)
                if (hairCuts[i] != null) hairCuts[i].SetActive(i == currentLookIndex);
            minerCap.SetActive(look.Haircut == 5);
            for (int i = 0; i < visitorEyes.Length; i++)
            {
                float sign = i == 0 ? -1 : 1;
                ShapeEye(i, 0, true);
                SetEye(i, 0, .004f, false);
                ears[i].localPosition = new Vector3(sign * (.078f + (look.Cheeks - 1f) * .018f), -.007f, .011f);
            }
            for (int row = 0; row < FaceHeight.Length; row++)
            for (int col = -SkullSides / 2; col < SkullSides / 2; col++)
                faceRest[SkullIndex(row, col)] = SkullPoint(row, col * 2f * Mathf.PI / SkullSides);

            lastMouthOpening = -1f;
            Outfit96(currentLookIndex);
        }

        private float SkullAngleAtX(int row,float x)
        {
            float lo=-Mathf.PI*.49f, hi=Mathf.PI*.49f;
            for(int i=0;i<12;i++)
            {
                float m=(lo+hi)*.5f;
                if(SkullPoint(row,m).x<x)lo=m;else hi=m;
            }
            return (lo+hi)*.5f;
        }

        private Vector3 FrontOfSkull(float x, float y)
        {
            int hi = 1;
            while (hi < FaceHeight.Length - 1 && y > FaceHeight[hi]) hi++;
            float blend = Mathf.InverseLerp(FaceHeight[hi - 1], FaceHeight[hi], y);
            float t1 = SkullAngleAtX(hi-1,x), t2=SkullAngleAtX(hi,x);
            float z = Mathf.Lerp(SkullPoint(hi - 1, t1).z, SkullPoint(hi, t2).z, blend);
            return new Vector3(x, y, z);
        }
    }
}
