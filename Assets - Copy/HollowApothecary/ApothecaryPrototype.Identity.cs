using UnityEngine;

namespace HollowApothecary
{
    public sealed partial class ApothecaryPrototype
    {
        private const int PortraitLayer = 10;
        private GameObject visitCard;
        private Collider visitCardTarget;
        private bool holdingCard;
        private float cardYaw, cardPitch;
        private Material cardStock, portraitInk;
        private Camera portraitCamera;
        private Light portraitLight, portraitFill;
        private RenderTexture portraitTarget;
        private Texture2D cardPicture;
        private Mesh portraitMesh;
        private static readonly Vector3 CardPosition = new Vector3(-.164f, 1.164f, -.211f);


        private void BuildIdentityMaterials()
        {
            cardStock = MakeMaterial(new Color32(193, 199, 171, 255), .15f);
            portraitInk = MakeMaterial(Color.white, .04f);
            portraitTarget = new RenderTexture(180, 216, 16, RenderTextureFormat.ARGB32);
            runtimeAssets.Add(portraitTarget);
            cardPicture = new Texture2D(180, 216, TextureFormat.RGB24, false);
            runtimeAssets.Add(cardPicture);
            portraitInk.mainTexture = cardPicture;
            portraitMesh = new Mesh
            {
                name = "ID portrait, front face",
                vertices = new[] { new Vector3(-.029f, -.035f, 0), new Vector3(.029f, -.035f, 0),
                    new Vector3(.029f, .035f, 0), new Vector3(-.029f, .035f, 0) },
                uv = new[] { Vector2.zero, Vector2.right, Vector2.one, Vector2.up },
                triangles = new[] { 0, 2, 1, 0, 3, 2 }
            };
            portraitMesh.RecalculateNormals();
            runtimeAssets.Add(portraitMesh);

            portraitCamera = Node("ID photo camera", room.transform, Vector3.zero).AddComponent<Camera>();
            portraitCamera.enabled = false;
            portraitCamera.targetTexture = portraitTarget;
            portraitCamera.cullingMask = 1 << PortraitLayer;
            portraitCamera.clearFlags = CameraClearFlags.SolidColor;
            portraitCamera.backgroundColor = new Color(.34f, .36f, .35f);
            portraitCamera.orthographic = true;
            portraitCamera.orthographicSize = .209f;
            portraitCamera.nearClipPlane = .04f;
            portraitCamera.farClipPlane = 1.2f;

            portraitLight = Node("Light for the ID photo", room.transform, Vector3.zero).AddComponent<Light>();
            portraitLight.enabled = false;
            portraitLight.type = LightType.Point;
            portraitLight.range = 1.3f;
            portraitLight.intensity = 1.82f;
            portraitLight.color = new Color(.97f, .94f, .83f);
            portraitLight.cullingMask = 1 << PortraitLayer;
            portraitFill = Node("Soft fill for neck and shoulders in the ID photo", room.transform, Vector3.zero).AddComponent<Light>();
            portraitFill.type = LightType.Point;
            portraitFill.range = .90f;
            portraitFill.intensity = .55f;
            portraitFill.color = new Color(.94f, .96f, 1f);
            portraitFill.cullingMask = 1 << PortraitLayer;
            portraitFill.enabled = false;
        }

        private void PresentVisitCard(Visit visit, bool unexpected = false)
        {
            if (visitCard != null) return;
            CaptureIdPhoto(visit.DocumentAppearance);
            visitCard = Node("Identity card of " + visit.DocumentName, room.transform, CardPosition);
            var card = visitCard.transform;
            Cube("Laminated card", card, Vector3.zero, new Vector3(.188f, .117f, .0026f), cardStock);
            AttachIdPhoto(card);

            Color ink = Color.black;
            Color labels = Color.black;
            Sign(card, new Vector3(0f, .042f, -.00151f), "IDENTITY CARD", .020f, ink);
            string[] headings = { "Full name", "ID number", "Date of birth" };
            string[] values = { visit.DocumentName, ApothecaryShift.PatientId(visit.DocumentName),
                ApothecaryShift.PatientBirth(visit.Appearance) };
            for (int i = 0; i < headings.Length; i++)
            {
                float y = .023f - i * .026f;
                TextMesh label = Sign(card, new Vector3(-.013f, y, -.00152f), headings[i], .011f, labels);
                TextMesh value = Sign(card, new Vector3(-.013f, y - .012f, -.00152f), values[i], .0162f, ink);
                label.anchor = value.anchor = TextAnchor.MiddleLeft;
                value.fontStyle = FontStyle.Bold;
            }
            visitCardTarget = HitArea("Pick up ID", card, Vector3.zero, new Vector3(.194f, .123f, .011f), ActionAt.IdentityCard);
            SetCardOnCounter();
            if (unexpected) return;
            atCounter.PlayOneShot(latch, .21f);
            SayCustomer("‘Here you are.’", 1.9f);
        }

        private void AttachIdPhoto(Transform parent)
        {
            // The card's printing faces local -Z. Match its +Y to the top of the captured frame.
            Transform photo = Node("Upright ID portrait", parent, new Vector3(-.054f, -.004f, -.0019f)).transform;
            photo.gameObject.AddComponent<MeshFilter>().sharedMesh = portraitMesh;
            photo.gameObject.AddComponent<MeshRenderer>().sharedMaterial = portraitInk;
        }

        private void CaptureIdPhoto(int appearance)
        {
            bool specialPortrait137 = SuspendSpecial137();
            Vector3 forward = visitor.transform.forward;
            Vector3 center = head.position - Vector3.up * .040f;
            portraitCamera.transform.SetPositionAndRotation(center - forward * .50f, Quaternion.LookRotation(forward, Vector3.up));
            portraitLight.transform.position = center - forward * .40f + Vector3.up * .19f -
                visitor.transform.right * .13f;
            portraitFill.transform.position = center - forward * .32f - Vector3.up * .06f +
                visitor.transform.right * .11f;

            int previousLook = identity101;
            if (appearance != previousLook) ApplyLook(appearance);
            Transform[] parts = body.GetComponentsInChildren<Transform>(true);
            var previousLayers = new int[parts.Length];
            RenderTexture previousTarget = RenderTexture.active;
            Quaternion previousPose = head.localRotation;
            head.localRotation = Quaternion.identity;
            AnimateMouth(0, 0, false);
            for (int i = 0; i < parts.Length; i++)
            {
                previousLayers[i] = parts[i].gameObject.layer;
                parts[i].gameObject.layer = PortraitLayer;
            }

            try
            {
                for (int i = 0; i < visitorEyes.Length; i++)
                {
                    ShapeEye(i, 0);
                    SetEye(i, 0, .004f, false);
                }
                portraitLight.enabled = portraitFill.enabled = true;
                portraitCamera.Render();
                RenderTexture.active = portraitTarget;
                cardPicture.ReadPixels(new Rect(0, 0, portraitTarget.width, portraitTarget.height), 0, 0, false);
                cardPicture.Apply(false, false);
            }
            finally
            {
                RenderTexture.active = previousTarget;
                portraitLight.enabled = portraitFill.enabled = false;
                for (int i = 0; i < parts.Length; i++) parts[i].gameObject.layer = previousLayers[i];
                head.localRotation = previousPose;
                if (appearance != previousLook) ApplyLook(previousLook);
                AnimateMouth(opening, 0, false);
                if (specialPortrait137) ResumeSpecial137();
            }
        }

        private void PickVisitCard()
        {
            if (visitCard == null || (!CanExamine && !IsOnFloor(visitCard))) return;
            if (holdingCard || pockets[1-selectedSlot].Card == visitCard) return;
            if (!EnsureInventorySpace()) return;
            StopItemPhysics(visitCard);
            holdingCard = true;
            cardYaw = cardPitch = 0f;
            visitCard.transform.SetParent(roomCamera.transform, false);
            visitCard.transform.localPosition = new Vector3(-.048f, -.038f, .259f);
            visitCard.transform.localRotation = Quaternion.identity;
            visitCardTarget.enabled = false;
            SetCardLayer(HeldPaperLayer);
        }

        private void UpdateHeldCard()
        {
            if (!holdingCard || !Input.GetMouseButton(1)) return;
            cardYaw = Mathf.Clamp(cardYaw + Input.GetAxisRaw("Mouse X") * 3.8f, -68, 68);
            cardPitch = Mathf.Clamp(cardPitch - Input.GetAxisRaw("Mouse Y") * 3.8f, -65, 65);
            visitCard.transform.localRotation = Quaternion.Euler(cardPitch, cardYaw, 0);
        }

        private void SetCardOnCounter()
        {
            if (visitCard == null || IsOnFloor(visitCard)) return;
            holdingCard = false;
            visitCard.transform.SetParent(room.transform, false);
            visitCard.transform.localPosition = UnaskedCardForCurrentVisit
                ? new Vector3(-.164f, 1.164f, -.314f) : CardPosition;
            visitCard.transform.localRotation = Quaternion.Euler(90, UnaskedCardForCurrentVisit ? 14f : -4f, 0);
            visitCardTarget.enabled = true;
            SetCardLayer(0);
        }

        private void SetCardLayer(int layer)
        {
            foreach (Transform part in visitCard.GetComponentsInChildren<Transform>())
                part.gameObject.layer = layer;
        }

        private void ClearVisitCard()
        {
            holdingCard = false;
            if (visitCard == null) return;
            foreach (var pocket in pockets)
                if (pocket.Card == visitCard) pocket.Card = null;
            targets.Remove(visitCardTarget);
            visitCard.SetActive(false);
            Destroy(visitCard);
            visitCard = null;
            visitCardTarget = null;
        }
    }
}
