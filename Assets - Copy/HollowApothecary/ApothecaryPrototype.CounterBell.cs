using UnityEngine;

namespace HollowApothecary
{
    public sealed partial class ApothecaryPrototype
    {
        private static readonly Vector3 CounterBellBase = new Vector3(-1.32f, 1.145f, .28f);
        private const float BellButtonHeight = .103f;
        private Transform counterBellButton;
        private AudioSource counterBellAudio;
        private AudioClip counterBellStrike;
        private float counterBellPressedAt, customerBellStarted;
        private bool customerBellRang;

        private void BuildCounterBell()
        {
            Transform bell = Node("Brass counter bell", room.transform, CounterBellBase).transform;
            Shape("Rubber bell foot", PrimitiveType.Cylinder, bell, Vector3.up * .007f,
                new Vector3(.149f, .007f, .149f), rubber);
            Shape("Brass bell rim", PrimitiveType.Cylinder, bell, Vector3.up * .020f,
                new Vector3(.145f, .006f, .145f), brass);
            Shape("Brass bell dome", PrimitiveType.Sphere, bell, Vector3.up * .030f,
                new Vector3(.135f, .122f, .135f), brass);
            Shape("Bell plunger stem", PrimitiveType.Cylinder, bell, Vector3.up * .092f,
                new Vector3(.016f, .009f, .016f), iron);
            counterBellButton = Shape("Bell button", PrimitiveType.Sphere, bell, Vector3.up * BellButtonHeight,
                new Vector3(.042f, .018f, .042f), brass).transform;
            HitArea("Ring the counter bell", bell, Vector3.up * .055f,
                new Vector3(.146f, .110f, .146f), ActionAt.CounterBell);
        }

        private void SetupCounterBellAudio()
        {
            counterBellAudio = AudioAt(room.transform, "Counter bell strike",
                CounterBellBase + Vector3.up * .07f, true);
            counterBellAudio.spatialBlend = 1f;
            counterBellAudio.minDistance = 1.80f;
            counterBellAudio.priority = 42;
            counterBellAudio.maxDistance = 11f;
            counterBellAudio.rolloffMode = AudioRolloffMode.Linear;
            counterBellStrike = Resources.Load<AudioClip>("Effects/ServiceBell") ?? MakeCounterBellStrike();
        }

        private void ResetCounterBell()
        {
            counterBellPressedAt = -10f;
            counterBellButton.localPosition = Vector3.up * BellButtonHeight;
            counterBellAudio.Stop();
            ResetCustomerBell();
        }

        private bool RingCounterBell()
        {
            if (Time.time - counterBellPressedAt < .22f) return false;
            counterBellPressedAt = Time.time;
            counterBellAudio.PlayOneShot(counterBellStrike, .76f);
            return true;
        }

        private void ResetCustomerBell()
        {
            customerBellStarted = -1f;
            customerBellRang = false;
        }

        private void UpdateCustomerBell(float now)
        {
            if (!coming || !visitorArrived)
            {
                customerBellStarted = -1f;
                return;
            }
            if (customerBellStarted < 0f)
            {
                if (customerBellRang) return;
                customerBellStarted = now;
            }
            const float contact = .42f, withdraw = .76f;
            if (customerBellRang && now >= customerBellStarted + withdraw) return;
            float elapsed = now - customerBellStarted;
            if (!customerBellRang && elapsed >= contact)
            {
                customerBellRang = RingCounterBell();
                if (!customerBellRang)
                {
                    customerBellStarted = now - contact;
                    elapsed = contact;
                }
            }
            float reach = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.08f, contact, elapsed)) *
                Mathf.SmoothStep(1f, 0f, Mathf.InverseLerp(contact + .05f, withdraw, elapsed));
            if (reach <= 0f) return;

            body.localPosition += new Vector3(-.042f, 0, -.046f) * reach;
            Transform hand = leftWrist;
            float arc = Mathf.Sin(reach * Mathf.PI) * .078f;
            Vector3 button = counterBellButton.position + Vector3.up * .009f;
            Vector3 fingertips = new Vector3(.0085f, -.1558f, -.002f) * visitor.transform.localScale.x;
            Vector3 wristTarget = Vector3.Lerp(hand.position, button - fingertips, reach);
            wristTarget.y += arc;
            Quaternion restingWrist = hand.rotation;
            float blend = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0f, .20f, reach));
            AimArm(leftArm, leftForearm, hand, body.InverseTransformPoint(wristTarget),
                new Vector3(-.58f, -.81f, .16f), blend);
            hand.rotation = Quaternion.Slerp(restingWrist, Quaternion.identity, reach);
        }

        private static void AimArm(Transform upperArm, Transform elbowJoint, Transform hand,
            Vector3 target, Vector3 elbowOut, float blend)
        {
            Vector3 upperBone = elbowJoint.localPosition, lowerBone = hand.localPosition;
            float upper = upperBone.magnitude, lower = lowerBone.magnitude;
            Vector3 shoulder = upperArm.localPosition;
            Vector3 offset = target - shoulder, direction = offset.normalized;
            float span = Mathf.Clamp(offset.magnitude, .08f, upper + lower - .002f);
            Vector3 elbowSide = Vector3.ProjectOnPlane(elbowOut, direction).normalized;
            float along = (span * span + upper * upper - lower * lower) / (2f * span);
            Vector3 elbow = shoulder + direction * along + elbowSide * Mathf.Sqrt(Mathf.Max(0, upper * upper - along * along));
            Quaternion posedArm = Quaternion.FromToRotation(upperBone, elbow - shoulder);
            Vector3 forearmAim = Quaternion.Inverse(posedArm) * (shoulder + direction * span - elbow);
            upperArm.localRotation = Quaternion.Slerp(upperArm.localRotation, posedArm, blend);
            elbowJoint.localRotation = Quaternion.Slerp(elbowJoint.localRotation,
                Quaternion.FromToRotation(lowerBone, forearmAim), blend);
        }

        private void AnimateCounterBell(float now)
        {
            float travel = Mathf.Clamp01((now - counterBellPressedAt) / .16f);
            float push = Mathf.Sin(Mathf.Pow(travel, .58f) * Mathf.PI);
            counterBellButton.localPosition = Vector3.up * (BellButtonHeight - .014f * push);
        }

        private AudioClip MakeCounterBellStrike()
        {
            const int rate = 24000;
            var samples = new float[rate];
            var noise = new System.Random(8125);
            for (int i = 0; i < samples.Length; i++)
            {
                float t = i / (float)rate;
                float attack = Mathf.Clamp01(t / .0018f);
                float phase = t * 2f * Mathf.PI;
                float rim = .49f * Mathf.Sin(1168f * phase) * Mathf.Exp(-8f * t);
                float ring = .19f * Mathf.Sin(1173f * phase) * Mathf.Exp(-6.3f * t);
                float clapper = .18f * Mathf.Sin(2261f * phase) * Mathf.Exp(-16f * t);
                float metal = .095f * Mathf.Sin(3178f * phase) * Mathf.Exp(-29f * t);
                float click = ((float)noise.NextDouble() * 2f - 1f) * .14f * Mathf.Exp(-370f * t);
                samples[i] = attack * (rim + ring + clapper + metal + click);
            }
            return MakeClip("Mechanical service bell", samples, rate);
        }
    }
}
