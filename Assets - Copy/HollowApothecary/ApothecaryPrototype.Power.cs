using System.Collections.Generic;
using UnityEngine;

namespace HollowApothecary
{
    public sealed partial class ApothecaryPrototype
    {
        private static readonly Vector3 GeneratorSite = new Vector3(6.52f, 0, -3.92f);
        private const float RefuelDuration = 4f, RepairDuration = 2.4f;
        private readonly Dictionary<Material, Color> mainsEmission = new Dictionary<Material, Color>();
        private readonly Queue<float> generatorImpacts = new Queue<float>();
        private readonly GameObject[] fuelCans = new GameObject[GeneratorSupply.ReserveCapacity];
        private Material MainsGlow, fuelCanPaint;
        private TextMesh generatorGauge;
        private AudioSource generatorAudio, generatorEffects;
        private AudioClip powerCut, motorStart, lowFuelTone, generatorCooldownClip;
        private AudioSource outageAudio;
        private float outageFlickerAt = -1f;
        private const float OutageFlickerDuration = 2.45f;
        private Light serviceLamp;
        private string powerNotice, stockNotice;
        private float workEndsAt, lastImpactDue;
        private int numberOfImpacts;
        private bool mainsOn, warnedLowFuel, repairingGenerator;

        private bool MainsOff => shift != null && !shift.Supply.HasPower;
        private bool carryingFuel;
        private bool NeedsFuelDelivery => MainsOff && shift.Supply.ReserveCans == 0 && !carryingFuel && !pockets[1-selectedSlot].Fuel && !HasLooseKind(LooseKind.Fuel);
        private bool GeneratorWorkActive => workEndsAt > 0;
        private bool AtGenerator => controller.transform.position.x > WorkroomWall + .19f &&
            Vector3.Distance(controller.transform.position, GeneratorSite) < 2.20f;

        private Material MainsMaterial(Color color, float gloss, float emission)
        {
            Material material = MakeMaterial(color, gloss, emission: emission);
            mainsEmission.Add(material, color * emission);
            return material;
        }

        private void BuildPowerQuest()
        {
            fuelCanPaint = MakeMaterial(new Color32(145, 44, 32, 255), .36f, floor.mainTexture, .13f);
            Transform canShelf = Node("Reserve room fuel shelf", room.transform, new Vector3(-1.32f, 0, -7.65f)).transform;
            Solid("Fuel shelf board", canShelf, new Vector3(0, .76f, 0), new Vector3(.43f, .055f, 1.12f), darkWood);
            Cube("Shelf bracket", canShelf, new Vector3(.12f, .61f, 0), new Vector3(.13f, .26f, .08f), iron);
            for (int i = 0; i < fuelCans.Length; i++)
                fuelCans[i] = FuelCan(canShelf, new Vector3(-.025f, .932f, (i - 1) * .348f), i);
            Sign(canShelf, new Vector3(.221f, .76f, 0), "FUEL", .049f, creamInk.color)
                .transform.localRotation = Quaternion.Euler(0, -90, 0);

            // Match the top of the service-alley pavement at y = -0.012.
            Transform generator = Node("Service alley generator", room.transform,
                GeneratorSite + Vector3.down * .012f).transform;
            BuildAlleyGeneratorModel(generator);
            HitArea("Refuel generator", generator, new Vector3(0, .443f, 0),
                new Vector3(.744f, .886f, 1.00f), ActionAt.Generator);
            generatorGauge = Sign(generator, new Vector3(-.3475f, .574f, -.046f), "",
                .040f, new Color32(232, 173, 94, 255));
            generatorGauge.transform.localRotation = Quaternion.Euler(0, 90, 0);
            foreach (Transform part in generator.GetComponentsInChildren<Transform>(true))
                part.gameObject.layer = ExteriorLayer;
        }

        private GameObject FuelCan(Transform parent, Vector3 position, int slot = -1)
        {
            GameObject can = Node("Red fuel can", parent, position);
            GameObject body = BeveledBlock("Pressed steel can", can.transform, Vector3.zero, new Vector3(.19f, .29f, .31f), .023f, fuelCanPaint);
            if (slot >= 0) body.AddComponent<BoxCollider>().size = new Vector3(.19f,.29f,.31f);
            Cube("Handle", can.transform, new Vector3(0, .205f, -.026f), new Vector3(.052f, .032f, .152f), fuelCanPaint);
            for (int side = -1; side <= 1; side += 2)
            {
                Cube("Handle mount", can.transform, new Vector3(0, .176f, -.026f + side * .06f),
                    new Vector3(.052f, .068f, .031f), fuelCanPaint);
                var ridge = Cube("Pressed cross-brace", can.transform, new Vector3(.098f, 0, 0),
                    new Vector3(.012f, .019f, .25f), fuelCanPaint);
                ridge.transform.localRotation = Quaternion.Euler(side * 40, 0, 0);
            }
            Shape("Cap", PrimitiveType.Cylinder, can.transform, new Vector3(0, .158f, .113f),
                new Vector3(.076f, .026f, .076f), brass);
            if (slot >= 0) Register(body, ActionAt.FuelCan, slot);
            return can;
        }

        private void SetupPowerAudio()
        {
            generatorAudio = AudioAt(room.transform, "Alley generator audio", GeneratorSite + Vector3.up * .39f, true);
            generatorAudio.rolloffMode = AudioRolloffMode.Linear;
            generatorAudio.maxDistance = 10f;
            generatorEffects = AudioAt(room.transform, "Generator impacts and starting", GeneratorSite + Vector3.up * .39f, true);
            generatorEffects.minDistance = 3.2f;
            generatorEffects.maxDistance = 24f;
            generatorEffects.rolloffMode = AudioRolloffMode.Linear;
            generatorEffects.priority = 38;
            outageAudio = AudioAt(roomCamera.transform, "Generator winding down on power failure", Vector3.zero, false);
            outageAudio.priority = 30;
            generatorCooldownClip = Resources.Load<AudioClip>("Effects/GeneratorCooldown");
            generatorKickClip = Resources.Load<AudioClip>("Effects/GeneratorSabotage") ?? Sound("Generator metal impact", 52, 740, .63f, 18f, true);
            lowFuelTone = Sound("Low fuel relay warning", 626, 910, .42f, 17f);
            powerCut = Sound("Relay goes dead", 61, 138, .42f, 14f);
            motorStart = Sound("Starter catches", 38, 89, .78f, 4f, true);
            const int rate = 22050;
            var samples = new float[rate];
            for (int i = 0; i < samples.Length; i++)
            {
                float phase = i * 2f * Mathf.PI / rate;
                samples[i] = (.14f * Mathf.Sin(37f * phase) + .087f * Mathf.Sin(74f * phase)
                    + .041f * Mathf.Sin(111f * phase)) * (.80f + .20f * Mathf.Cos(12f * phase));
            }
            generatorAudio.clip = MakeClip("Running generator", samples, rate);
            generatorAudio.loop = true;
            generatorAudio.volume = .35f;
        }

        private void ResetPowerQuest()
        {
            carryingFuel = false;
            workEndsAt = 0;
            numberOfImpacts = 0;
            generatorImpacts.Clear();
            generatorSabotage = false;
            scheduledSabotageAt = -1f;
            nightSabotageStarted = false;
            powerNotice = stockNotice = "";
            warnedLowFuel = false;
            generatorEffects.Stop();
            SetMains(shopSwitch && !MainsOff);
            RefreshFuelCans();
            RefreshGeneratorGauge();
        }

        private void SetMains(bool on)
        {
            // Cancel residual flicker and sound when the supply is reset or restored.
            outageFlickerAt = -1f;
            if (outageAudio != null) outageAudio.Stop();
            mainsOn = on;
            counterLamp.enabled = customerLight.enabled =
                shelfLight.enabled = stockroomLight.enabled = stockBenchLamp.enabled = entryLight.enabled = serviceLamp.enabled = on;
            if (disposalLight != null) disposalLight.enabled = on;
            for (int i = 0; i < ceilingLights.Length; i++)
                ceilingLights[i].enabled = ceilingWash[i].enabled = on;
            foreach (var glow in mainsEmission)
                glow.Key.SetColor("_EmissionColor", on ? glow.Value : Color.black);
            paperLight.enabled = on && deskLampOn;
            terminalDisplay.gameObject.SetActive(true);
            if (shift != null) RefreshPhysicalTerminal();
            if (litSheet != null) SetBacklight(litSheet, on);
            if (on)
            {
                if (!generatorAudio.isPlaying) generatorAudio.Play();
            }
            else generatorAudio.Stop();
        }

        private void QueueGeneratorImpact()
        {
            if (shift.Stage < 2 || nightSabotageStarted) return;
            // Each supplied intruder schedules one strike. Space later hits so they have distinct audio cues.
            float due = Time.time + Random.Range(15f, 30f);
            if (generatorImpacts.Count > 0)
                due = Mathf.Max(due, lastImpactDue + 1.4f);
            lastImpactDue = due;
            generatorImpacts.Enqueue(due);
        }

        private void ApplyGeneratorImpact()
        {
            generatorImpacts.Dequeue();
            double lostFuel = shift.Supply.Impact(++numberOfImpacts == 2, Random.Range(25f, 35.01f));
            string amount = System.Math.Ceiling(lostFuel).ToString("0");
            powerNotice = "GENERATOR IMPACT · FUEL LOSS (-" + amount + "%)" +
                (shift.Supply.Leaking ? " · LEAK DETECTED" : "");
            shift.RecordIncident("Generator lost " + amount + "% fuel to sabotage." +
                (shift.Supply.Leaking ? " The fuel line is leaking." : ""));
            generatorEffects.PlayOneShot(hit, .94f);
            lightDipStarted = Time.time;
        }

        private void UpdatePowerQuest()
        {
            if (shift.Mode == TurnMode.Finished) return;
            if (shift.Mode != TurnMode.Arrival && shopSwitch)
                shift.Supply.Burn(Time.deltaTime * (screen == ScreenAt.Computer ? 2f : 1f));
            if (!CollectionActive) UpdateGeneratorSabotage();
            if (!CollectionActive && !generatorSabotage && generatorImpacts.Count > 0 && Time.time >= generatorImpacts.Peek())
            {
                if (shift.Stage >= 2 && !nightSabotageStarted)
                {
                    if (!ShadowAttackActive && !HorrorSceneInProgress && !SafeScareInProgress)
                    {
                        BeginGeneratorSabotage();
                        if (generatorSabotage) generatorImpacts.Dequeue();
                    }
                }
                else generatorImpacts.Dequeue();
            }

            UpdateGeneratorWork();

            UpdateMainsState();

            bool low = shift.Supply.Gauge <= GeneratorSupply.WarningLevel;
            if (low && !warnedLowFuel && !MainsOff)
            {
                effects.PlayOneShot(lowFuelTone, .40f);
                Say("Low fuel. Check the register or the generator.", 3.4f);
            }
            warnedLowFuel = low;
            RefreshGeneratorGauge();
        }

        private void UpdateMainsState()
        {
            bool hasPower = shopSwitch && !MainsOff;
            if (mainsOn == hasPower) return;
            SetMains(hasPower);
            OnCrawlerPowerChanged128(hasPower);
            if (hasPower)
            {
                if (!generatorSabotage && shadowRetaliationAt < 0f) StopBlackShape();
                return;
            }

            if (!generatorSabotage && shadowRetaliationAt < 0f) StopBlackShape();
            // A real loss of generator power gets its own sound, not the generic horror sting.
            outageFlickerAt = Time.time;
            outageAudio.mute = !sound;
            outageAudio.PlayOneShot(generatorCooldownClip != null ? generatorCooldownClip : powerCut, .95f);
            Say("Power out. Supply orders available on backup power.", 4f);
            shift.RecordIncident("Power failed at the dispensary.");
        }

        // Keep the actual supply off. Residual electrical flashes are visual only:
        // the generator motor stays off and the terminal stays in backup mode.
        private void UpdateOutageFlicker()
        {
            if (outageFlickerAt < 0f || shift == null) return;
            if (mainsOn || !shopSwitch || OnTitle || shift.Mode == TurnMode.Finished)
            {
                SetOutageLights(0f);
                outageFlickerAt = -1f;
                if (outageAudio != null) outageAudio.Stop();
                // SetMains normally cancels the effect before this branch is reached.
                if (mainsOn) SetMains(true);
                return;
            }
            float t = Time.time - outageFlickerAt;
            if (t >= OutageFlickerDuration)
            {
                SetOutageLights(0f);
                outageFlickerAt = -1f;
                return;
            }
            float level = 0f;
            if (t >= .12f && t < .29f) level = .78f;
            else if (t >= .39f && t < .46f) level = .46f;
            else if (t >= .61f && t < .84f) level = .55f;
            else if (t >= 1.02f && t < 1.10f) level = .30f;
            else if (t >= 1.31f && t < 1.51f) level = .29f;
            else if (t >= 1.79f && t < 1.89f) level = .15f;
            else if (t >= 2.16f && t < 2.29f) level = .08f;
            SetOutageLights(level);
        }

        private void SetOutageLights(float level)
        {
            bool flash = level > 0f;
            // Ceiling fixtures keep their original intensities for the next powered shift.
            // Their final pulses become shorter, while the two counter lights also dim.
            for (int i = 0; i < ceilingLights.Length; i++)
                ceilingLights[i].enabled = ceilingWash[i].enabled = flash;
            counterLamp.enabled = customerLight.enabled = entryLight.enabled = flash;
            shelfLight.enabled = stockroomLight.enabled = stockBenchLamp.enabled = serviceLamp.enabled = flash;
            if (disposalLight != null) disposalLight.enabled = flash;
            paperLight.enabled = flash && deskLampOn;
            counterLamp.intensity = 1.70f * brightness * level;
            customerLight.intensity = CustomerLightIntensity * brightness * level;
            foreach (var glow in mainsEmission)
                glow.Key.SetColor("_EmissionColor", glow.Value * level);
            customerDiffuser.SetColor("_EmissionColor", customerDiffuser.color * (.46f * level));
            hatchBulbMaterial.SetColor("_EmissionColor", hatchBulbMaterial.color * (.8f * level));
        }

        private void RefreshGeneratorGauge()
        {
            string reading = shift.Supply.Gauge + "%" + (shift.Supply.Leaking ? " · LEAK" : "");
            if (generatorGauge.text == reading) return;
            generatorGauge.text = reading;
            // Keep the longer leak message inside the same physical display window.
            var bounds = generatorGauge.GetComponent<MeshRenderer>().localBounds;
            if (bounds.size.x > 0f && bounds.size.y > 0f)
            {
                float scale = Mathf.Min(.136f / bounds.size.x, .047f / bounds.size.y);
                generatorGauge.transform.localScale = Vector3.one * scale;
            }
        }

        private void RefreshFuelCans()
        {
            int count = 0;
            foreach (var can in fuelCans) if (can.activeSelf) count++;
            for (int i = fuelCans.Length - 1; count > shift.Supply.ReserveCans && i >= 0; i--)
                if (fuelCans[i].activeSelf) { fuelCans[i].SetActive(false); count--; }
            for (int i = 0; count < shift.Supply.ReserveCans && i < fuelCans.Length; i++)
                if (!fuelCans[i].activeSelf) { fuelCans[i].SetActive(true); count++; }
        }

        private void TakeFuelCan(int slot)
        {
            if (!InStockroom || !fuelCans[slot].activeSelf) return;
            if (!EnsureInventorySpace()) return;
            if (!shift.Supply.TakeCan()) return;
            fuelCans[slot].SetActive(false);
            HoldFuelCan();
        }

        private void HoldFuelCan(GameObject recovered = null)
        {
            carryingFuel = true;
            handItem = recovered ?? FuelCan(roomCamera.transform, new Vector3(.24f, -.31f, .53f));
            handItem.transform.SetParent(roomCamera.transform, false);
            handItem.transform.SetLocalPositionAndRotation(new Vector3(.24f, -.31f, .53f), Quaternion.identity);
            SetViewModelCasting(handItem, false);
            handItem.transform.localScale = Vector3.one * .72f;
            handItem.transform.localRotation = Quaternion.Euler(0, 27, 8);
            RefreshFuelCans();
            effects.PlayOneShot(latch, .28f);
        }

        private void ClearHeldFuel()
        {
            if (!carryingFuel) return;
            carryingFuel = false;
            if (!repairingGenerator) workEndsAt = 0;
            RefreshFuelCans();

        }

        private void UseGenerator()
        {
            if (!AtGenerator || GeneratorWorkActive) return;
            if (generatorSabotage) { Say("Something is attacking the generator. Drive it away first.", 2.5f); return; }
            if (carryingFuel && shift.Supply.Fuel < GeneratorSupply.FullTank)
            {
                repairingGenerator = false;
                workEndsAt = Time.time + RefuelDuration;
                generatorEffects.PlayOneShot(latch, .55f);
            }
            else if (shift.Supply.Leaking)
            {
                repairingGenerator = true;
                workEndsAt = Time.time + RepairDuration;
                generatorEffects.PlayOneShot(latch, .55f);
            }
            else if (carryingFuel) Say("The tank is full.", 2.6f);
            else Say("Fuel " + shift.Supply.Gauge + "%. " + (powerNotice.Length > 0 ? powerNotice :
                    "The reserve cans are in the service alley."), 3.2f);
        }

        private void UpdateGeneratorWork()
        {
            if (!GeneratorWorkActive) return;
            if (generatorSabotage || !AtGenerator || !repairingGenerator && !carryingFuel)
            {
                workEndsAt = 0;
                Say("Generator work interrupted.", 2f);
                return;
            }
            if (Time.time < workEndsAt) return;
            workEndsAt = 0;
            if (repairingGenerator)
            {
                shift.Supply.SealLeak();
                shift.RecordIncident("Fuel line repaired.");
                powerNotice = "";
                Say("Fuel line repaired.", 2.7f);
                return;
            }
            bool fromBlackout = MainsOff;
            if (!shift.Supply.RefillFromHand()) return;
            ArmForestRefillScream();
            carryingFuel = false;
            ClearHand();
            RefreshFuelCans();
            shift.RecordIncident("Generator refuelled to " + shift.Supply.Gauge + "%.");
            if (fromBlackout)
            {
                generatorEffects.PlayOneShot(motorStart, .80f);
                StopBlackShape();
            }
            powerNotice = shift.Supply.Leaking ? "FUEL LINE LEAKING" : "";
            Say(!shopSwitch ? "Refuelled. Turn on the switch by the staff door." : fromBlackout ? "Power restored." : "Generator refuelled.", 3f);
        }

        private string GeneratorPrompt()
        {
            if (GeneratorWorkActive) return "Generator · " + shift.Supply.Gauge + "%";
            if (!AtGenerator) return "Step closer to the generator";
            if (carryingFuel && shift.Supply.Fuel < GeneratorSupply.FullTank)
                return "[E] Refuel generator · " + shift.Supply.Gauge + "%";
            if (shift.Supply.Leaking) return "[E] Repair fuel line";
            return "[E] Check generator · " + shift.Supply.Gauge + "%";
        }

        private string PowerQuestGoal()
        {
            if (GeneratorWorkActive)
                return (repairingGenerator ? "Repairing fuel line" : "Refuelling generator") +
                    " · " + Mathf.CeilToInt(workEndsAt - Time.time) + " s · Step away to cancel";
            if (shift.Mode == TurnMode.Arrival || shift.Mode == TurnMode.Finished) return null;
            if (NeedsFuelDelivery) return "Power out · Order emergency fuel on the computer.";
            if (carryingFuel)
                return controller.transform.position.x > 4.76f ? "Refuel the generator at the end of the alley." :
                    "Take the can through the front door and turn right into the service alley.";
            if (MainsOff && pockets[1-selectedSlot].Fuel) return "Switch to the hand holding your fuel can.";
            if (MainsOff && shift.Supply.ReserveCans == 0) return "Power out · Recover your dropped fuel can.";
            if (MainsOff) return lampOn ? "Power out · Take the reserve can from the stockroom." :
                "Power out · Switch on your flashlight [F]. Fuel is in the stockroom.";
            if (!shopSwitch) return "Turn on the amber switch by the staff door.";
            return shift.Supply.Gauge <= GeneratorSupply.WarningLevel && shift.Mode != TurnMode.Closing
                ? "Low fuel · The reserve can is in the stockroom." : null;
        }
    }
}
