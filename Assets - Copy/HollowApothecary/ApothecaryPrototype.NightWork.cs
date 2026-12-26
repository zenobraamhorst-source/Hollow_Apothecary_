using System;
using System.Collections.Generic;
using UnityEngine;

namespace HollowApothecary
{
    public sealed partial class ApothecaryPrototype
    {
        private static readonly Vector3 TablePack = new Vector3(-.84f, 1.194f, -.15f);
        private static readonly Vector3 PhoneSite = new Vector3(-2.14f, 1.16f, -.11f);
        private static readonly Vector3 BodyDropSite = new Vector3(11.85f, .079f, 17.74f);
        private readonly struct PhoneLine
        {
            public readonly float Start;
            public readonly string Text;
            public PhoneLine(float start, string text) { Start = start; Text = text; }
        }

        // Hotfix 113: English subtitle cues from the new ElevenLabs recordings.
        // Timestamps are aligned to speech pauses and scale to the imported clip.
        private static readonly float[] PhoneTimes = { 76.240f, 47.760f, 48.240f, 29.120f, 31.520f, 37.520f, 45.280f };
        private static readonly PhoneLine[][] NightWarnings =
        {
            new PhoneLine[]
            {
                new PhoneLine(0.000f, "Ah, you're here. Good."),
                new PhoneLine(2.540f, "Welcome to your first night. I'll keep this simple."),
                new PhoneLine(6.350f, "When a customer comes in, ask them what's wrong."),
                new PhoneLine(9.520f, "Check their prescription and identification, and make sure everything matches."),
                new PhoneLine(13.390f, "Use the computer if you're unsure which medication to give them."),
                new PhoneLine(16.930f, "You'll find the medication on the shelves behind you."),
                new PhoneLine(19.410f, "Hand it to the customer and charge them before they leave."),
                new PhoneLine(23.140f, "Now... there's something else you should know."),
                new PhoneLine(26.190f, "Some of our customers aren't exactly... customers."),
                new PhoneLine(30.050f, "Examine them carefully. Their eyes, their mouth, their breathing."),
                new PhoneLine(34.730f, "Sometimes they'll look perfectly normal, but something won't be quite right."),
                new PhoneLine(39.040f, "If you're certain you're dealing with an imitator, eliminate it."),
                new PhoneLine(42.400f, "Do not serve it."),
                new PhoneLine(44.100f, "The pharmacy runs on a generator."),
                new PhoneLine(46.100f, "You'll find it outside, in the alley."),
                new PhoneLine(48.280f, "Check the fuel level regularly and refill it when necessary."),
                new PhoneLine(51.670f, "Using the computer will drain the generator faster, so keep that in mind."),
                new PhoneLine(55.420f, "You really don't want to be working in the dark."),
                new PhoneLine(57.630f, "Since it's your first night, there's no sales quota tonight."),
                new PhoneLine(60.610f, "Take your time and familiarize yourself with the procedures."),
                new PhoneLine(63.700f, "Starting tomorrow, however, you'll be expected to meet a nightly sales quota."),
                new PhoneLine(67.990f, "We're running a business here, not a charity."),
                new PhoneLine(70.370f, "Right. That should be everything."),
                new PhoneLine(73.330f, "Let's see if you can make it through your first shift."),
                new PhoneLine(75.560f, "Good luck.")
            },
            new PhoneLine[]
            {
                new PhoneLine(0.000f, "Well, look at that. You came back."),
                new PhoneLine(3.220f, "I take it you've figured out how things work around here."),
                new PhoneLine(6.170f, "Starting tonight, you'll have a sales quota to meet."),
                new PhoneLine(8.900f, "You can check your required earnings on the computer."),
                new PhoneLine(11.700f, "If you fail to meet that quota, I'm afraid we'll have to terminate your employment."),
                new PhoneLine(15.840f, "Now, a little advice."),
                new PhoneLine(17.880f, "Don't rely entirely on the physical examinations."),
                new PhoneLine(21.080f, "A customer might pass every single test and still have something wrong with their paperwork."),
                new PhoneLine(25.800f, "Check the names, the dates, and especially the photograph."),
                new PhoneLine(29.500f, "These things are getting remarkably good at pretending to be human."),
                new PhoneLine(32.790f, "But don't get carried away."),
                new PhoneLine(34.330f, "Killing an innocent customer isn't exactly good for business."),
                new PhoneLine(37.750f, "Make sure you've got enough medication on the shelves, and don't forget about the generator."),
                new PhoneLine(42.010f, "I expect a profitable night."),
                new PhoneLine(44.580f, "And preferably an employee who's still breathing by morning.")
            },
            new PhoneLine[]
            {
                new PhoneLine(0.000f, "Evening."),
                new PhoneLine(2.030f, "We've got a problem with the generator."),
                new PhoneLine(3.990f, "Something has been damaging it during the night."),
                new PhoneLine(6.550f, "If you hear loud kicking coming from the alley, go outside and scare away whatever is causing it."),
                new PhoneLine(11.890f, "Don't ignore it. It won't stop on its own."),
                new PhoneLine(14.780f, "And take your flashlight with you."),
                new PhoneLine(16.970f, "There's something else."),
                new PhoneLine(19.100f, "We've had reports of people standing outside the pharmacy who look identical to the customers inside."),
                new PhoneLine(24.620f, "If that happens, don't immediately assume the customer in front of you is an imitator."),
                new PhoneLine(29.320f, "Seeing two identical people doesn't tell you which one is real."),
                new PhoneLine(32.900f, "Trust your examinations. Check their paperwork."),
                new PhoneLine(35.960f, "Don't let whatever is outside make that decision for you."),
                new PhoneLine(39.340f, "Your sales quota is available on the computer, as usual."),
                new PhoneLine(42.600f, "Keep the generator running, keep your eyes open, and stay out of the dark."),
                new PhoneLine(47.050f, "I'll speak to you tomorrow.")
            },
            new PhoneLine[]
            {
                new PhoneLine(0.000f, "Right. Another problem."),
                new PhoneLine(1.700f, "We've had reports of something moving through the ventilation system."),
                new PhoneLine(5.910f, "If you hear scratching coming from the vents, keep your revolver ready."),
                new PhoneLine(9.650f, "Whatever's in there seems particularly interested in the customers."),
                new PhoneLine(13.290f, "Dead customers don't pay."),
                new PhoneLine(15.440f, "The bat won't do much against it, so make sure you've got ammunition."),
                new PhoneLine(18.750f, "And before you ask, no, we're not closing the pharmacy."),
                new PhoneLine(22.270f, "That's not your decision to make."),
                new PhoneLine(24.170f, "Meet your quota and keep the place operational."),
                new PhoneLine(26.730f, "I'm not paying you to stand around looking frightened.")
            },
            new PhoneLine[]
            {
                new PhoneLine(0.000f, "Apparently, there's something else wandering around the property."),
                new PhoneLine(4.810f, "Tall. Dark. Difficult to see."),
                new PhoneLine(8.280f, "If you're going outside, take your flashlight and a weapon."),
                new PhoneLine(11.780f, "If you hear breathing nearby, don't stand there waiting to find out what it is."),
                new PhoneLine(16.130f, "Keep your supplies stocked. Fuel, medication, ammunition."),
                new PhoneLine(20.100f, "You know the procedure by now."),
                new PhoneLine(21.980f, "The previous employee made the mistake of ignoring these instructions."),
                new PhoneLine(25.560f, "I'm still dealing with the paperwork."),
                new PhoneLine(27.610f, "Your quota is on the computer."),
                new PhoneLine(29.220f, "Don't give me another problem to deal with tonight.")
            },
            new PhoneLine[]
            {
                new PhoneLine(0.000f, "Before you start, we need to establish something."),
                new PhoneLine(3.130f, "Your responsibilities are limited to operating the pharmacy."),
                new PhoneLine(6.770f, "If you happen to find old medical records, photographs, or documents that don't concern your work,"),
                new PhoneLine(11.200f, "leave them where they are."),
                new PhoneLine(13.580f, "You're an employee. Not an investigator."),
                new PhoneLine(18.040f, "Whatever you think you've discovered, I suggest you forget about it."),
                new PhoneLine(21.800f, "Make sure you've got sufficient ammunition and fuel."),
                new PhoneLine(24.440f, "The situation outside is becoming increasingly difficult to manage."),
                new PhoneLine(27.990f, "And no, that's not an excuse for failing to meet your quota."),
                new PhoneLine(31.710f, "Do your job."),
                new PhoneLine(32.900f, "Keep your nose out of things that don't concern you."),
                new PhoneLine(35.490f, "We shouldn't need to have this conversation again.")
            },
            new PhoneLine[]
            {
                new PhoneLine(0.000f, "Your seventh night."),
                new PhoneLine(1.880f, "I suppose congratulations are in order."),
                new PhoneLine(4.500f, "Very few employees make it this far."),
                new PhoneLine(7.110f, "Listen carefully, because I'm only going to say this once."),
                new PhoneLine(10.480f, "Whatever walks through that door tonight, follow the examination procedures."),
                new PhoneLine(15.150f, "Even if you recognize them."),
                new PhoneLine(16.940f, "Especially if you recognize them."),
                new PhoneLine(19.320f, "These things are capable of exploiting personal attachments."),
                new PhoneLine(22.890f, "What you remember. What you've lost."),
                new PhoneLine(25.240f, "What you desperately want back."),
                new PhoneLine(27.310f, "Your feelings are irrelevant."),
                new PhoneLine(29.080f, "Trust the evidence."),
                new PhoneLine(31.690f, "And if someone comes in claiming to know something about the pharmacy... or about me..."),
                new PhoneLine(36.460f, "Remember what you're dealing with."),
                new PhoneLine(38.290f, "Finish your shift. Lock the doors. Leave."),
                new PhoneLine(41.540f, "Your employment ends in the morning."),
                new PhoneLine(43.510f, "Don't contact this number again.")
            }
        };
        private static readonly float RemnantPhoneTime = 18.960f;
        private static readonly PhoneLine[] RemnantWarnings =
        {
                new PhoneLine(0.000f, "Oh, one more thing before I go."),
                new PhoneLine(2.380f, "The container needs emptying."),
                new PhoneLine(4.340f, "Take it down to the disposal site in the woods."),
                new PhoneLine(6.740f, "I left the key to the gate on the counter for you."),
                new PhoneLine(9.330f, "Just make sure you bring your weapons with you."),
                new PhoneLine(12.110f, "It's company policy."),
                new PhoneLine(13.830f, "Anyway, don't take too long out there."),
                new PhoneLine(16.840f, "I'm still expecting you to meet tonight's quota.")
        };

        private AudioClip remnantPhoneCall;
        private PhoneLine[] activePhoneLines;
        private float phoneCaptionStartedAt, phoneCaptionScale = 1f;

        private sealed class BodyRecord
        {
            public GameObject Model, Blood;
            public Collider Target, StainTarget;
            public Transform Pose;
            public float FallAt;
            public CustomerFall74 Fall;
            public readonly List<UnityEngine.Object> Appearance = new List<UnityEngine.Object>();
            public bool Buried, ViaFrontDoor;
            public bool Special137;
            public float Height137;
            public Quaternion StartRotation137;
            public Actor137 FallActor143;
            public Pose137[] FallStart143;
        }

        private readonly List<BodyRecord> bodies = new List<BodyRecord>();
        private readonly List<int> reserveStack = new List<int>(4);
        private readonly List<GameObject> stackModels = new List<GameObject>(4);
        private readonly int[] orders = new int[ApothecaryShift.Medicines.Length];
        private readonly int[] delivery = new int[ApothecaryShift.Medicines.Length];
        private readonly int[] openingDelivery = new int[ApothecaryShift.Medicines.Length];

        private readonly AudioClip[] calls = new AudioClip[NightWarnings.Length];
        private IReadOnlyList<string> openingReviews;
        private TextMesh tillDisplay, quotaDisplay, faxStatus;
        private GameObject revolverStored, revolverInHand, faxPage;
        private Material detailedGunSteel, detailedGunWalnut;
        private Transform wallRocker;
        private AudioSource phoneAudio, roomReportAudio;
        private AudioClip phoneRing, reportPrint;
        private Material bloodMaterial;
        private Medicine stagedMedicine;
        private GameObject stagedBox;
        private int carriedBody = -1;
        private int ammo, openingAmmo = 3, wallet, orderFuel, orderAmmo;
        private float nextPhoneRing, callEndsAt, faxEndsAt, gunVisibleAt = -1f, nextShot;
        private bool shopSwitch, callAnswered, faxPrinted, gunHeld, earningsSettled;
        private bool HasNightItem => HoldingReserve || carriedBody >= 0;
        private bool AllBodiesBuried => bodies.TrueForAll(body => body.Buried);

        private void BuildNightStations()
        {
            // Device-specific albedo maps already contain their base colour; avoid double tinting.
            Material bakelite = MakeMaterial(Color.white, .25f, SurfaceTexture("CreepyPhoneBakelite"));
            Material registerMetal = MakeMaterial(Color.white, .22f, SurfaceTexture("CreepyRegisterCast"), .04f);
            Material display = MakeMaterial(new Color32(28, 54, 43, 255), .4f);
            Material creamHousing = MakeMaterial(new Color32(151, 148, 129, 255), .30f);
            Material phoneKeys = MakeMaterial(Color.white, .19f, SurfaceTexture("CounterPhoneKeys42"));
            Material receiverFinish = MakeMaterial(Color.white, .29f, SurfaceTexture("CounterHandset42"));
            Material faxPlastic = MakeMaterial(Color.white, .18f, SurfaceTexture("CreepyOfficePlastic"));
            Material faxTrim = MakeMaterial(new Color32(77, 73, 62, 255), .14f);
            Material tillBrass = MakeMaterial(Color.white, .32f, SurfaceTexture("CounterTarnishedBrass42"), .27f);
            Material chargeKey = MakeMaterial(new Color32(99, 67, 45, 255), .19f);

            Transform phone = Node("Counter telephone", room.transform, PhoneSite).transform;
            DressCounterTelephone(phone, bakelite, phoneKeys);
            foreach (Renderer part in phone.GetComponentsInChildren<Renderer>(true))
                if (part.gameObject.name == "Curved separate Bakelite handset" || part.gameObject.name == "Molded earpiece grille")
                    part.sharedMaterial = receiverFinish;

            Vector3 register = new Vector3(-1.57f, 1.15f, -.14f);
            Transform till = Node("Old cash register", room.transform, register).transform;
            BeveledBlock("Oak base under the old cash register", till, Vector3.up * .025f,
                new Vector3(.451f, .050f, .325f), .012f, darkWood);
            BeveledBlock("Recessed cash drawer", till, new Vector3(0f, .067f, -.011f),
                new Vector3(.420f, .077f, .309f), .009f, registerMetal);
            BeveledBlock("Dark painted cast-metal register body", till, new Vector3(0f, .144f, .048f),
                new Vector3(.401f, .159f, .180f), .022f, registerMetal);
            BeveledBlock("Brass display surround", till, new Vector3(0f, .181f, -.044f),
                new Vector3(.316f, .105f, .016f), .006f, tillBrass);
            Cube("Smoked price display glass", till, new Vector3(0f, .181f, -.053f), new Vector3(.269f, .076f, .012f), display);
            FitDrawerPull(till, new Vector3(0, .065f, -.167f));
            for (int i = 0; i < 3; i++)
            for (int row = 0; row < 2; row++)
                Shape("Mechanical key cap", PrimitiveType.Cylinder, till, new Vector3(-.16f + .043f * i,
                    .112f + .014f * row, -.119f + .043f * row), new Vector3(.031f, .012f, .029f), tillBrass);
            tillDisplay = Sign(till, new Vector3(0, .181f, -.061f), "$0.00", .053f, Mint);
            Register(Cube("Charge button", till, new Vector3(.085f, .12f, -.112f),
                new Vector3(.139f, .039f, .072f), chargeKey), ActionAt.Charge);
            HitArea("Use cash register", till, new Vector3(0f, .14f, -.05f),
                new Vector3(.47f, .25f, .36f), ActionAt.Charge);
            Sign(till, new Vector3(.085f, .121f, -.15f), "CHARGE", .020f, Cream);

            Transform board = Node("Night quota board", room.transform, new Vector3(1.0f, 2.125f, .274f)).transform;
            Cube("Framed blackboard", board, Vector3.zero, new Vector3(.83f, .36f, .047f), darkWood);
            Cube("Writing surface", board, Vector3.back * .028f, new Vector3(.77f, .30f, .009f), painted);
            quotaDisplay = Sign(board, Vector3.back * .035f, "", .067f, Cream);

            Transform switchMount = Node("Wall light switch by the staff door", room.transform,
                new Vector3(4.442f, 1.34f, -.62f)).transform;
            switchMount.localRotation = Quaternion.Euler(0, 90f, 0);
            Cube("Ivory switch faceplate", switchMount, Vector3.zero, new Vector3(.091f, .124f, .019f), creamHousing);
            for (int side = -1; side <= 1; side += 2)
                Shape("Faceplate screw", PrimitiveType.Sphere, switchMount, new Vector3(0, side * .045f, -.011f),
                    new Vector3(.010f, .010f, .003f), iron);
            wallRocker = Cube("Bakelite light rocker", switchMount, new Vector3(0, 0, -.017f),
                new Vector3(.037f, .061f, .022f), faxTrim).transform;
            // A self-lit pin on the moving rocker, independent of mains emission.
            Material pilot91 = MakeMaterial(new Color32(245,126,42,255), .24f, emission: .63f);
            Cube("Amber locator",wallRocker,new Vector3(0,.27f,-.53f),new Vector3(.42f,.09f,.08f),pilot91);
            HitArea("Use wall light switch", switchMount, new Vector3(0f, 0f, -.024f),
                new Vector3(.129f, .160f, .061f), ActionAt.ShopSwitch);

            Transform fax = Node("End of shift fax", room.transform, new Vector3(2.46f, 1.15f, -.08f)).transform;
            BeveledBlock("Fax lower chassis", fax, new Vector3(0, .026f, 0), new Vector3(.57f, .052f, .34f), .009f, faxTrim);
            BeveledBlock("Yellowed ABS fax housing", fax, new Vector3(0, .105f, 0), new Vector3(.57f, .13f, .34f), .012f, faxPlastic);
            BeveledBlock("Fax paper feed surround", fax, new Vector3(-.033f, .169f, .055f), new Vector3(.35f, .018f, .105f), .005f, faxTrim);
            Cube("Recessed fax paper slot", fax, new Vector3(-.033f, .179f, .039f), new Vector3(.255f, .003f, .016f), rubber);
            for (int i = 0; i < 7; i++)
                Cube("Fax cooling vent", fax, new Vector3(-.24f + i * .027f, .1708f, .125f), new Vector3(.017f, .002f, .031f), faxTrim);
            faxPage = Cube("Printed end of shift fax", fax, new Vector3(-.033f, .184f, -.068f), new Vector3(.21f, .004f, .28f), paperStock);
            for (int i = 0; i < 8; i++)
                Cube("Printed line", faxPage.transform, new Vector3(0f, .53f, (i - 3.5f) * .085f),
                    new Vector3(.56f, .028f, .014f), paintLabel);
            faxStatus = Sign(fax, new Vector3(0f, .103f, -.176f), "END OF SHIFT FAX", .043f, Ink);
            Register(Cube("Printer button", fax, new Vector3(.212f, .169f, -.135f), new Vector3(.111f, .027f, .073f), faxTrim), ActionAt.Fax);
            HitArea("Use fax machine", fax, new Vector3(.12f, .10f, -.03f), new Vector3(.56f, .20f, .30f), ActionAt.Fax);

            var holster = Node("Holster below the worktop", room.transform, new Vector3(-1.43f, .82f, -.50f)).transform;
            // Two fixed metal nails support the revolver, rather than a floating shelf.
            revolverStored = BuildGameRevolver(holster, Vector3.zero);
            revolverStored.transform.localRotation = Quaternion.Euler(90f,0f,-6f);
            BuildWeaponNails(holster, revolverStored);
            BuildGeneratorWarningPoster();
            HitArea("Revolver under the counter", holster, Vector3.zero, new Vector3(.29f, .23f, .18f), ActionAt.Revolver);
            revolverInHand = BuildGameRevolver(roomCamera.transform, new Vector3(.21f, -.24f, .51f));
            revolverInHand.transform.localRotation = Quaternion.Euler(0, -89f, 6f);
            SetViewModelCasting(revolverInHand, false);
            revolverInHand.SetActive(false);
            BuildShotFeedback();
            BuildBat(holster);

            bloodMaterial = MakeMaterial(new Color32(69, 12, 17, 255), .44f, darkWood.mainTexture);
            BuildOrderCrates();
            BuildAmmoDelivery();
            BuildMop();
        }

        private GameObject BuildGameRevolver(Transform parent, Vector3 position)
        {
            Transform gun = Node("Black steel revolver", parent, position).transform;
            if (detailedGunSteel == null)
            {
                detailedGunSteel = MakeMaterial(new Color32(30,34,37,255), .52f, null, .78f);
                detailedGunWalnut = MakeMaterial(new Color32(178,132,90,255), .26f, SurfaceTexture("ApothecaryOak"));
            }
            BuildWorkshopAsset("Revolver", gun, Vector3.zero, new[] { detailedGunSteel, detailedGunWalnut, brass, rubber });
            return gun.gameObject;
        }

        private void SetupNightAudio()
        {
            phoneAudio = AudioAt(room.transform, "Bakelite telephone receiver", PhoneSite, true);
            phoneAudio.minDistance = 1.7f;
            roomReportAudio = AudioAt(room.transform, "Fax and cash register", new Vector3(1.2f, 1.26f, -.09f), true);
            phoneRing = Resources.Load<AudioClip>("Effects/RecordedTelephoneRing") ?? Sound("Telephone bell", 612, 812, .82f, 6f, true);
            reportPrint = Sound("Dot matrix fax feed", 294, 493, .85f, 4f, true);
            SetupShotAudio();
            for (int i = 0; i < calls.Length; i++) calls[i] = Resources.Load<AudioClip>("Calls/Night" + (i + 1));
            remnantPhoneCall = Resources.Load<AudioClip>("Calls/Remnant113");
        }

        private void PrepareNightSupplies(bool advance, bool fresh)
        {
            if (fresh)
            {
                wallet = 0;
                openingAmmo = 3;
                openingDeliveredAmmo = 0;
                Array.Clear(openingDelivery, 0, openingDelivery.Length);
            }
            else if (advance)
            {
                openingAmmo = ammo;
                openingDeliveredAmmo = deliveredAmmo + orderAmmo;
                for (int i = 0; i < orders.Length; i++)
                    openingDelivery[i] = delivery[i] + orders[i];
            }

            Array.Clear(orders, 0, orders.Length);
            orderAmmo = 0;
            supplySpending = 0;
        }

        private void ResetNightWork()
        {
            shopSwitch = false;
            if (generatorWarningPoster != null) generatorWarningPoster.SetActive(shift.Stage >= 2);
            wallRocker.localRotation = Quaternion.Euler(-13f, 0, 0);
            callAnswered = false;
            nextPhoneRing = callEndsAt = faxEndsAt = -1f;
            activePhoneLines = null;
            faxPrinted = earningsSettled = false;
            nextShot = 0;
            shotAt = -10f;
            ammo = openingAmmo;
            deliveredAmmo = openingDeliveredAmmo;
            RefreshAmmoDelivery();
            phoneAudio.Stop();
            roomReportAudio.Stop();
            ClearStagedBox();
            StowRevolver();
            StowBat();
            for (int i = 0; i < bodies.Count; i++)
            {
                targets.Remove(bodies[i].Target);
                targets.Remove(bodies[i].StainTarget);
                foreach (var resource in bodies[i].Appearance) Destroy(resource);
                Destroy(bodies[i].Model);
                Destroy(bodies[i].Blood);
            }
            bodies.Clear();
            carriedBody = -1;
            bodyDropTarget.enabled = false;
            faxPage.SetActive(false);
            faxStatus.text = "END OF SHIFT FAX";
            tillDisplay.text = "$0.00";
            quotaDisplay.text = shift.QuotaCents == 0 ? "NIGHT 1\nNO QUOTA" :
                "NIGHT " + (shift.Stage + 1) + " QUOTA\n" + Dollars(shift.QuotaCents);
            Array.Copy(openingDelivery, delivery, delivery.Length);
            ClearDeliveryPlacement();
            ResetDeliveryCartons();
            ResetNightHorror();
        }

        private void UpdateNightWork()
        {
            float now = Time.time;
            AnimateShotFeedback(now);
            AnimateBat(now);
            if (!callAnswered && shift.Mode == TurnMode.Arrival && now >= nextPhoneRing)
            {
                nextPhoneRing = now + Mathf.Max(4.65f, phoneRing.length + 1.15f);
                phoneAudio.PlayOneShot(phoneRing, .95f);
            }
            if (callEndsAt > 0 && now >= callEndsAt && shift.Mode == TurnMode.Arrival)
            {
                FinishInstructions();
            }
            if (faxEndsAt > 0)
            {
                if (MainsOff || !shopSwitch)
                {
                    faxEndsAt = -1f;
                    faxStatus.text = "PRINT AGAIN";
                    Say("The power cut interrupted the fax.", 2.4f);
                }
                else if (now >= faxEndsAt)
                {
                    faxEndsAt = -1f;
                    shift.SettleIntruderPenalties();
                    faxPrinted = true;
                    faxStatus.text = "REPORT PRINTED";
                    faxPage.SetActive(true);
                    Say("The end of shift fax is ready.", 2.3f);
                }
            }
            if (ActiveGun && VisitorReachable && shift.Current!=null && shift.Current.Kind==VisitorKind.Human && !tentacleActive && creatureWarningAt < 0f && VisitorSeesHeldRevolver())
            {
                if (gunVisibleAt < 0f) gunVisibleAt = now;
                if (now - gunVisibleAt >= 3.4f) FinishCounterIncident(fled: true, creature: false);
            }
            else gunVisibleAt = -1f;
            if (!CollectionActive) UpdateNightHorror();
        }

        private void ToggleShopPower()
        {
            shopSwitch = !shopSwitch;
            wallRocker.localRotation = Quaternion.Euler(shopSwitch ? 13f : -13f, 0, 0);
            SetMains(shopSwitch && !MainsOff);
            effects.PlayOneShot(latch, .44f);
        }

        private void AnswerPhone()
        {
            if (callAnswered || shift.Mode != TurnMode.Arrival) return;
            callAnswered = true;
            phoneAudio.Stop();
            int night = shift.Stage;
            StartPhoneSpeech113(calls[night], NightWarnings[night], PhoneTimes[night]);
        }

        // A separate caption track prevents other interaction/status messages from
        // replacing the owner's words in the middle of a call.
        private void StartPhoneSpeech113(AudioClip clip, PhoneLine[] cues, float recordedDuration)
        {
            phoneAudio.Stop();
            float duration = clip != null ? clip.length : recordedDuration;
            activePhoneLines = cues;
            phoneCaptionStartedAt = Time.time;
            phoneCaptionScale = recordedDuration > 0f ? duration / recordedDuration : 1f;
            callEndsAt = Time.time + duration + .25f;
            subtitle = "";
            subtitleUntil = -1f;
            if (clip != null) phoneAudio.PlayOneShot(clip, .96f);
        }

        private string PhoneCaption113()
        {
            if (activePhoneLines == null || activePhoneLines.Length == 0 ||
                shift.Mode != TurnMode.Arrival || callEndsAt <= Time.time) return null;
            float elapsed = (Time.time - phoneCaptionStartedAt) / Mathf.Max(.01f, phoneCaptionScale);
            for (int i = activePhoneLines.Length - 1; i >= 0; i--)
            {
                if (elapsed >= activePhoneLines[i].Start) return activePhoneLines[i].Text;
            }
            return activePhoneLines[0].Text;
        }

        private void StageMedicine()
        {
            if (heldMedicine == null || !VisitorReachable || !AtCounter()) return;
            if (stagedMedicine != null)
            {
                Say("Pick up the other box first.", 2f);
                return;
            }
            stagedMedicine = heldMedicine;
            tillDisplay.text = Dollars(stagedMedicine.PriceCents);
            stagedBox = handItem;
            if (stagedBox != null)
            {
                stagedBox.transform.SetParent(room.transform, true);
                stagedBox.transform.SetPositionAndRotation(TablePack, Quaternion.Euler(83, 0, -12));
            }
            handItem = null;
            shelfInHand = -1;
            heldMedicine = null;
            RefreshStock();
            atCounter.PlayOneShot(latch, .23f);
        }

        private void PickStagedMedicine()
        {
            if (stagedMedicine == null || !AtCounter() || !EnsureInventorySpace()) return;
            heldMedicine = stagedMedicine;
            shelfInHand = Array.IndexOf(ApothecaryShift.Medicines, heldMedicine);
            handItem = stagedBox;
            stagedMedicine = null;
            stagedBox = null;
            tillDisplay.text = "$0.00";
            if (handItem != null)
            {
                handItem.transform.SetParent(roomCamera.transform, false);
                handItem.transform.localPosition = MedicineGrip;
                handItem.transform.localRotation = Quaternion.identity;
            }
            RefreshStock();
        }

        private void ClearStagedBox()
        {
            if (stagedBox != null) Destroy(stagedBox);
            stagedBox = null;
            stagedMedicine = null;
        }

        private void ChargeCustomer()
        {
            if (!VisitorReachable || !AtCounter() || stagedMedicine == null)
            {
                Say("Put the customer's medicine on the table first.", 2.3f);
                return;
            }
            Medicine medicine = stagedMedicine;
            tillDisplay.text = Dollars(medicine.PriceCents);
            roomReportAudio.PlayOneShot(latch, .44f);
            SendCustomer(medicine);
        }

        private void UseFax()
        {
            if (faxPrinted) { SetScreen(ScreenAt.Fax); return; }
            if (shift.Mode != TurnMode.Closing) { Say("Print the fax after the last customer.", 2.5f); return; }
            if (MainsOff || !shopSwitch) { Say("The fax has no power.", 2.5f); return; }
            if (faxEndsAt > 0) return;
            // Resolve any remaining strikes before committing the report and checking the printer's power.
            while (generatorImpacts.Count > 0) ApplyGeneratorImpact();
            UpdateMainsState();
            if (MainsOff) { Say("The generator just went out. Restore power to print the fax.", 3f); return; }
            faxStatus.text = "PRINTING";
            faxEndsAt = Time.time + 2.1f;
            roomReportAudio.PlayOneShot(reportPrint, .65f);
        }

        private void EquipRevolver()
        {
            if (gunHeld) { StowRevolver(); return; }
            if (carriedBody >= 0)
            {
                Say("Set the body down first.", 2.1f);
                return;
            }
            if (HasLooseKind(LooseKind.Revolver)) return;
            if (!EnsureInventorySpace()) return;
            gunHeld = true;
            revolverSlot = selectedSlot;
            revolverStored.SetActive(false);
            revolverInHand.SetActive(true);
        }

        private bool VisitorSeesHeldRevolver()
        {
            // The visitor faces local -Z. Transparent counter glass permits sight.
            Vector3 eyes = head.TransformPoint(new Vector3(0f, CurrentLook.EyeHeight, -.084f));
            Vector3 weapon = revolverInHand.transform.position;
            Vector3 offset = weapon - eyes;
            return offset.sqrMagnitude < 6f * 6f &&
                Vector3.Dot(-visitor.transform.forward, offset.normalized) > .20f &&
                ClearScareSight(eyes, weapon, true);
        }

        private void StowRevolver()
        {
            gunHeld = false;
            revolverSlot = -1;
            ShowUtilityModels(true);
            gunVisibleAt = -1f;
            revolverStored.SetActive(!HasLooseKind(LooseKind.Revolver));
            revolverInHand.SetActive(false);
            muzzleLight.enabled = false;
        }

        private void FireGameRevolver()
        {
            if (Time.time < nextShot) return;
            nextShot = Time.time + .48f;
            if (ammo == 0)
            {
                shotAudio.PlayOneShot(emptyCylinder, .68f);
                Say("Empty.", 1.5f);
                return;
            }
            ammo--;
            PlayShot(Time.time);
            if (screen == ScreenAt.None && !examRunning && dialogueView <= .02f) reactionGraceUntil = Time.time;
            const float reach = 14f;
            if (HitRemnant(reach,false)) return;
            if(HitClosingRunner137(reach))return;
            if (tentacleActive && CreatureInShot(reach))
            {
                RepelTentacle();
                gunVisibleAt = Time.time;
                return;
            }
            if (PlayerCanReact && blackShape.activeSelf && (InShot(shadowChest.position + Vector3.up * .08f, .43f, reach) ||
                InShot(ShadowFacePoint(shadowHead), .24f, reach)))
            {
                if (!CanStrikeBlackShapeFromHere120()) { Say("Go outside to drive it away.", 2.2f); return; }
                if(DismissFirstBlackout143())return;
                if (generatorSabotage) RepelGeneratorSabotage();
                else StartShadowRetaliation();
                return;
            }
            if (PlayerCanReact && windowPresence.activeSelf && InShot(ShadowFacePoint(presenceHead), .34f, reach))
            {
                CopyPouncePose(windowPresence, presenceSkin.bones);
                eyeCue = false;
                windowPresence.SetActive(false);
                BeginShadowLeap(Time.time, isTest: false);
                return;
            }
            if (PlayerCanReact && windowShade.activeSelf && InShot(ShadowFacePoint(windowMonsterHead), .34f, reach))
            {
                CopyPouncePose(windowShade, windowShadowSkin.bones);
                windowShade.SetActive(false);
                BeginShadowLeap(Time.time, isTest: false);
                return;
            }
            if (PlayerCanReact && counterShade.activeSelf && InShot(ShadowFacePoint(counterMonsterHead), .34f, reach))
            {
                CopyPouncePose(counterShade, counterShadeSkin.bones);
                ResetConversationScare();
                BeginShadowLeap(Time.time, isTest: false);
                return;
            }
            if (VisitorReachable && (SpecialHit137(reach) || InShot(head.position + Vector3.down * .26f, .40f, reach)))
            {
                FinishCounterIncident(fled: false, creature: false);
                return;
            }
            // Check the glass after actual targets, so a pane behind a customer or
            // indoor monster cannot absorb a legitimate hit on that nearer target.
            HitBoardWindow(reach);
        }

        private static bool InsidePharmacyCombat120(Vector3 feet)
        {
            // Use the physical building envelope (hotfix 118), not the camera:
            // a view leaning through an open doorway does not count as going out.
            if (feet.x >= -4.67f && feet.x <= 4.688f &&
                feet.z >= StockroomFront-.085f && feet.z <= FrontWallZ+FrontWallDepth*.5f)
                return true;
            if (feet.x >= StockroomLeft-.12f && feet.x <= StockroomRight+.12f &&
                feet.z >= StockroomBack-.10f && feet.z <= StockroomFront+.10f)
                return true;
            // The west processing annex is also indoors, even though its X
            // coordinate is outside the original rectangular shop.
            return feet.x >= DisposalWallX + DisposalBack - StockroomFront - .10f &&
                feet.x <= DisposalWallX + .10f &&
                feet.z >= DisposalDoorZ-(DisposalRight-DisposalDraftCenter)-.10f &&
                feet.z <= DisposalDoorZ+(DisposalDraftCenter-DisposalLeft)+.10f;
        }

        private static bool CanStrikeShadow120(Vector3 playerFeet, Vector3 shadowFeet, bool sabotaging)
        {
            if (!InsidePharmacyCombat120(playerFeet)) return true;
            return !sabotaging && InsidePharmacyCombat120(shadowFeet);
        }

        private bool CanStrikeBlackShapeFromHere120() =>
            CanStrikeShadow120(controller.transform.position, blackShape.transform.position, generatorSabotage);

        private bool InShot(Vector3 center, float radius, float reach)
        {
            Transform eye = roomCamera.transform;
            Vector3 offset = center - eye.position;
            float along = Vector3.Dot(offset, eye.forward);
            return along > 0f && along <= reach && (offset - eye.forward * along).sqrMagnitude <= radius * radius &&
                ClearScareSight(eye.position, center, false);
        }

        private void FinishCounterIncident(bool fled, bool creature)
        {
            Visit visit = shift.Current;
            if (visit == null || !shift.ResolveIncidentAtCounter(fled, creature)) return;
            OnVisitorResolved(visit);
            if (!fled) PlaceBody();
            visitor.SetActive(fled);
            ClearVisitCard();
            ClearVisitSheet();
            RefreshMode();
            RefreshStock();
        }

        // A corpse or window double keeps this visitor's active face, hair and outfit,
        // even while the live actor is refitted for an ID photograph or the next visit.
        private static void FreezeCustomerAppearance(GameObject pose, List<UnityEngine.Object> owned, bool keepPassengerRig143 = false)
        {
            var meshes = new Dictionary<Mesh, Mesh>();
            var materials = new Dictionary<Material, Material>();
            // Capture posed Blender geometry while the copy still has its armature.
            // Keep the baked filter so the snapshot stays independent of future visitors.
            foreach (SkinnedMeshRenderer skinRenderer in pose.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                if (!skinRenderer.enabled || skinRenderer.gameObject.name == "MPFB customer 96" ||
                    (keepPassengerRig143 && skinRenderer.gameObject.name == "Passenger animated rig 137")) continue;
                var baked = new Mesh { name = skinRenderer.sharedMesh.name + " frozen" };
                skinRenderer.BakeMesh(baked);
                var part = Node("Frozen customer mesh", skinRenderer.transform, Vector3.zero);
                part.AddComponent<MeshFilter>().sharedMesh = baked;
                part.AddComponent<MeshRenderer>().sharedMaterials = skinRenderer.sharedMaterials;
                owned.Add(baked);
                meshes.Add(baked, baked);
                skinRenderer.enabled = false;
            }
            foreach (MeshFilter filter in pose.GetComponentsInChildren<MeshFilter>())
            {
                Mesh original = filter.sharedMesh;
                if (original == null) continue;
                if (!meshes.TryGetValue(original, out Mesh copy))
                {
                    copy = Instantiate(original);
                    meshes.Add(original, copy);
                    owned.Add(copy);
                }
                filter.sharedMesh = copy;
            }
            foreach (Renderer part in pose.GetComponentsInChildren<Renderer>())
            {
                Material[] copies = part.sharedMaterials;
                for (int i = 0; i < copies.Length; i++)
                {
                    Material original = copies[i];
                    if (original == null) continue;
                    if (!materials.TryGetValue(original, out Material copy))
                    {
                        copy = new Material(original);
                        materials.Add(original, copy);
                        owned.Add(copy);
                    }
                    copies[i] = copy;
                }
                part.sharedMaterials = copies;
            }
        }

        private void PlaceBody()
        {
            int index = bodies.Count;
            Vector3 feet = visitor.transform.position;
            GameObject model = Node("Fallen customer", room.transform, feet);
            GameObject pose = Instantiate(visitor, model.transform);
            pose.name = "Customer appearance at the moment of death";
            pose.transform.SetLocalPositionAndRotation(Vector3.zero, visitor.transform.rotation);
            pose.transform.localScale = visitor.transform.localScale;
            foreach (Collider collision in pose.GetComponentsInChildren<Collider>(true)) collision.enabled = false;
            BodyRecord record = new BodyRecord
            {
                Model = model, Pose = pose.transform,
                FallAt = Time.time, Special137 = specialActor137 != null && specialActor137.Root.activeSelf,
                Height137 = specialActor137 == null ? 1.8f : specialActor137.Asset.Height,
                StartRotation137 = pose.transform.localRotation
            };
            bool authoredFall=record.Special137 && specialActor137.Asset.Clips.Length>2;
            if(authoredFall)
            {
                Transform root=pose.transform.Find(specialActor137.Root.name);
                if(root!=null)
                {
                    var skinCopy=root.GetComponent<SkinnedMeshRenderer>();
                    if(skinCopy!=null && skinCopy.bones.Length==specialActor137.Joints.Length)
                    {
                        record.FallActor143=new Actor137 { Root=root.gameObject, Asset=specialActor137.Asset,
                            Joints=skinCopy.bones, Skin=skinCopy };
                        record.FallStart143=new Pose137[skinCopy.bones.Length];
                        for(int j=0;j<skinCopy.bones.Length;j++)
                            record.FallStart143[j]=new Pose137(skinCopy.bones[j].localPosition,skinCopy.bones[j].localRotation);
                        record.FallActor143.Speak(0f);
                    }
                }
            }
            FreezeCustomerAppearance(pose, record.Appearance, record.FallActor143!=null);
            if (!record.Special137) PrepareCustomerFall74(record);

            GameObject stain = Node("Dark blood on the floor", room.transform, model.transform.TransformPoint(Vector3.forward * 1.17f * pose.transform.localScale.y));
            for (int i = 0; i < 9; i++)
                Shape("Uneven edge of blood", PrimitiveType.Sphere, stain.transform,
                    new Vector3(Mathf.Sin(i * 5.2f) * .31f, .012f + i * .0008f, Mathf.Cos(i * 8.3f) * .34f),
                    new Vector3(.29f + i * .022f, .007f, .31f + i * .017f), bloodMaterial);
            record.Target = HitArea("Pick up the body", model.transform, new Vector3(0f, .19f, record.Special137 ? record.Height137*.48f : .84f),
                new Vector3(.80f, .55f, record.Special137 ? record.Height137+.25f : 1.83f), ActionAt.Body, index);
            if(record.FallActor143!=null)
            {
                // In the supplied animation she falls to her right. Follow that
                // actual landing position instead of the old forward rigid-body box.
                record.Target.transform.localPosition=record.StartRotation137*new Vector3(1.40f,.25f,-.05f);
                record.Target.transform.localRotation=record.StartRotation137;
                ((BoxCollider)record.Target).size=new Vector3(2.35f,.62f,1.15f);
                stain.transform.position=feet+record.StartRotation137*new Vector3(2.02f,.012f,0f);
            }
            record.StainTarget = HitArea("Mop the floor here", stain.transform, Vector3.up * .035f,
                new Vector3(.91f, .06f, .93f), ActionAt.BloodStain, index);
            record.Blood = stain;
            record.Target.enabled = record.StainTarget.enabled = false;
            stain.transform.localScale = new Vector3(.10f, 1f, .10f);
            stain.SetActive(false);
            bodies.Add(record);
        }

        private void AnimateFallenCustomers()
        {
            for (int i = 0; i < bodies.Count; i++)
            {
                BodyRecord item = bodies[i];
                if (item.FallAt < 0f) continue;
                float duration=item.FallActor143!=null ? item.FallActor143.Asset.Durations[2] :
                    item.Special137 ? .72f : item.Fall.Duration;
                float age=Time.time-item.FallAt;
                float t = Mathf.Clamp01(age/duration);
                if(item.FallActor143!=null)
                {
                    Actor137 actor=item.FallActor143;
                    Pose137[][] frames=actor.Asset.Clips[2];
                    float frame=t*(frames.Length-1);
                    int a=Mathf.Min((int)frame,frames.Length-1), b=Mathf.Min(a+1,frames.Length-1);
                    float blend=Mathf.SmoothStep(0f,1f,Mathf.Clamp01(age/.20f));
                    for(int j=0;j<actor.Joints.Length;j++)
                    {
                        Pose137 target=Pose137.Mix(frames[a][j],frames[b][j],frame-a);
                        Pose137 joint=Pose137.Mix(item.FallStart143[j],target,blend);
                        actor.Joints[j].SetLocalPositionAndRotation(joint.P,joint.Q);
                    }
                }
                else if (item.Special137)
                {
                    float fall=Mathf.SmoothStep(0f,1f,t);
                    item.Pose.localRotation=item.StartRotation137*Quaternion.Euler(90f*fall,0,0);
                    item.Pose.localPosition=Vector3.up*(.11f*fall);
                }
                else PoseCustomerFall74(item,t);
                float pool=PourEase(.63f,1f,t);
                if(pool>0f)
                {
                    if(!item.Blood.activeSelf) item.Blood.SetActive(true);
                    item.Blood.transform.localScale=new Vector3(pool,1f,pool);
                }
                if(t<1f) continue;
                if (!item.Special137) SettleCustomer74(item);
                item.FallAt = -1f;
                item.Target.enabled = true;
                item.StainTarget.enabled = mopHeld;
            }
            AnimateMop();
        }

        private void LiftBody(int index)
        {
            if (carriedBody >= 0 || ActiveGun || mopHeld || index >= bodies.Count || bodies[index].Buried || bodies[index].FallAt >= 0f) return;
            if (HasItem) { Say("Free your left hand first.", 2f); return; }
            carriedBody = index;
            bodyDropTarget.enabled = true;
            BodyRecord body = bodies[index];
            body.Target.enabled = false;
            body.Model.transform.SetParent(roomCamera.transform, false);
            body.Model.transform.localPosition = new Vector3(.04f, -.65f, .48f);
            body.Model.transform.localRotation = Quaternion.Euler(0, 87, 0);
        }

        private void SetBodyDown()
        {
            if (carriedBody < 0) return;
            BodyRecord body = bodies[carriedBody];
            body.Model.transform.SetParent(room.transform, true);
            Vector3 feet = controller.transform.position;
            Vector3 direction = controller.transform.forward;
            Vector3 point = feet + direction * .68f;
            if (Physics.Raycast(feet + Vector3.up * .32f, direction, .81f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                point = feet;
            if (Physics.Raycast(point + Vector3.up * .41f, Vector3.down, out RaycastHit floorHit,
                .79f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) point.y = floorHit.point.y;
            body.Model.transform.SetPositionAndRotation(point,
                Quaternion.Euler(0f, yaw + 80f, 0f));
            body.Target.enabled = true;
            carriedBody = -1;
            bodyDropTarget.enabled = false;
        }

        private void TrackBodyRoute(Vector3 previous)
        {
            Vector3 at = controller.transform.position;
            if (carriedBody >= 0 && previous.z <= 4.66f && at.z > 4.66f &&
                Mathf.Abs(at.x - Entrance.x) < .66f && frontDoor.OpenForPassage)
                bodies[carriedBody].ViaFrontDoor = true;
        }

        private void BuryBody()
        {
            if (carriedBody < 0) return;
            BodyRecord body = bodies[carriedBody];
            if (TankLocked || !InDisposalRoom(controller.transform.position)) return;
            if (!shopSwitch || MainsOff) { Say("The processor has no power.", 2f); return; }
            if (grinderBody != null) { Say("The processor is busy.", 1.8f); return; }
            body.Target.enabled = false;
            carriedBody = -1;
            bodyDropTarget.enabled = false;
            StartBodyGrinding(body);
        }
    }
}
