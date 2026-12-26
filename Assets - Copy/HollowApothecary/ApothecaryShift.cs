using System;
using System.Collections.Generic;

namespace HollowApothecary
{
    internal enum TurnMode { Arrival, Customer, AfterCustomer, Closing, Finished }
    internal enum VisitorKind { Human, Double, Demon }
    internal enum Exam { Throat, Scrape, Hand, Light, Cough, Breath, Hearing, None, Cheek }
    internal enum Signal { Typical, Delayed, Asymmetric, Reversed }
    internal enum Paper { Dry, Damp, WrongStock, PrintedMark }
    internal enum PaperStock { Cotton, BlueFibre, Flax }
    internal enum PrescriptionFault { None, MisspelledName, WrongRecord, MissingRecord }
    internal enum DecisionReaction { None, RefusedHuman, WrongMedicine, InvalidPrescription, SuppliedIntruder }


    internal sealed class Medicine
    {
        public readonly string Code, Name, Symptom, Mark, ColorName, SearchTerms;
        public readonly bool Prescription;
        public readonly int PriceCents;

        public Medicine(string code, string name, string symptom, string mark, string colorName,
            bool prescription, int priceCents, string searchTerms)
        {
            Code = code;
            Name = name;
            Symptom = symptom;
            Mark = mark;
            ColorName = colorName;
            Prescription = prescription;
            PriceCents = priceCents;
            SearchTerms = searchTerms;
        }
    }

    internal sealed class Visit
    {
        public readonly string Name, Request, Rx, MedicineCode;
        internal int Special137 => Name == "Mara Veenstra" ? 1 : Name == "Els Koster" ? 2 : 0;
        public readonly VisitorKind Kind;
        public readonly int Appearance, DocumentAppearance;
        public readonly Exam Examination;
        public readonly Signal Response;
        public readonly Paper Sheet;
        public readonly bool Nervous, SoreThroat;
        // Patient's side, chosen once at scheduling and preserved on reload.
        public readonly bool AnomalyLeft;
        public bool HasWetInhale => Examination == Exam.Breath && Kind == VisitorKind.Demon;
        // These are visit facts. Never roll a clue while opening the mouth or the ID.
        public bool IsThroatCase => MedicineCode == "F-04";
        public bool HasDemonEyes => IsThroatCase && Kind != VisitorKind.Human &&
            DocumentAppearance == Appearance;
        public readonly string DocumentName;
        public readonly bool ForgedDate;
        public readonly PrescriptionFault RxFault;
        public string PrintedName
        {
            get
            {
                if (RxFault != PrescriptionFault.MisspelledName || Name.Length < 2) return Name;
                int end = Name.Length - 1;
                return Name.Substring(0, end - 1) + (Name[end] == Name[end - 1]
                    ? Name[end - 1].ToString() + (Name[end] == 'e' ? 'a' : 'e')
                    : Name[end].ToString() + Name[end - 1]);
            }
        }
        public bool PrescriptionRequired => Array.Exists(ApothecaryShift.Medicines,
            medicine => medicine.Code == MedicineCode && medicine.Prescription);

        public Visit(string name, string request, string code, int appearance, Exam examination,
            VisitorKind kind = VisitorKind.Human, Signal response = Signal.Typical, bool nervous = false,
            bool soreThroat = false, string rx = null, Paper sheet = Paper.Dry,
            string documentName = null, int documentAppearance = -1, bool forgedDate = false, bool forgotPrescription = false,
            PrescriptionFault prescriptionFault = PrescriptionFault.None, bool anomalyLeft = false)
        {
            Name = name;
            Request = request;
            MedicineCode = code;
            Appearance = appearance;
            // An old preview or saved exam override cannot turn F-04 into a cough.
            Examination = IsThroatCase ? Exam.Throat : examination;
            Kind = kind;
            Response = response;
            Nervous = nervous;
            AnomalyLeft = anomalyLeft;
            // The existing save field "sore" stores the visible white patches.
            SoreThroat = soreThroat || (IsThroatCase && kind == VisitorKind.Human);
            string number = forgotPrescription ? null : rx ?? (PrescriptionRequired ? ApothecaryShift.FindPrescription(name, code)?.Id : null);
            Prescription original = ApothecaryShift.FindPrescription(name, code);
            RxFault = number != null && original != null ? prescriptionFault : PrescriptionFault.None;
            if (RxFault == PrescriptionFault.WrongRecord)
            {
                Prescription other = Array.Find(ApothecaryShift.Prescriptions,
                    entry => entry.Patient != name && entry.Code != code);
                if (other != null) number = other.Id;
            }
            else if (RxFault == PrescriptionFault.MissingRecord)
            {
                // The paper is still issued, but this number does not exist in the database.
                number = "RX-9" + original.Id.Substring(3);
                while (ApothecaryShift.Lookup(number) != null) number += "9";
            }
            Rx = number;
            Sheet = sheet;
            DocumentName = documentName ?? name;
            ForgedDate = forgedDate;
            DocumentAppearance = documentAppearance < 0 ? appearance : documentAppearance;
        }
    }

    internal sealed class Practice
    {
        public readonly string Name, PaperName, Mark;
        public readonly PaperStock Stock;

        public Practice(string name, string paperName, string mark, PaperStock stock)
        {
            Name = name;
            PaperName = paperName;
            Mark = mark;
            Stock = stock;
        }
    }

    internal sealed class Prescription
    {
        public readonly string Id, Patient, Code;
        public string DateIssued => "11/19/1998";
        public string PatientId => ApothecaryShift.PatientId(Patient);
        public string PrescriberId => "PR-0" + (416 + Array.IndexOf(ApothecaryShift.Practices, Practice));
        public string Prescriber => Array.IndexOf(ApothecaryShift.Practices, Practice) == 1 ? "Dr. E. Vale" :
            Array.IndexOf(ApothecaryShift.Practices, Practice) == 2 ? "Dr. J. Linden" : "Dr. H. Van Dijk";
        public string Strength => Code == "F-04" || Code == "F-40" ? "5 mg / 5 mL" :
            Code.StartsWith("R-", StringComparison.Ordinal) ? "2% topical" : "10 mg";
        public string Directions => Code.StartsWith("R-", StringComparison.Ordinal) ? "Apply once nightly" :
            Code == "F-04" || Code == "F-40" ? "5 mL at bedtime" : "One at bedtime";
        public string Quantity => "1 pack";
        public readonly Practice Practice;

        public Prescription(string id, string patient, string code, Practice practice)
        {
            Id = id;
            Patient = patient;
            Code = code;
            Practice = practice;
        }
    }

    internal sealed class ApothecaryShift
    {
        public static readonly Medicine[] Medicines =
        {
            new Medicine("F-04", "Fanal", "Sore, burning throat", "Moon", "Green", false, 800, "sore throat dry hoarse burning swallowing painful red"),
            new Medicine("S-13", "Somnex", "Nightmares", "Eye", "Burgundy", true, 2500, "sleep dream dreams nightmare"),
            new Medicine("R-08", "Rietzalf", "Grazed skin", "Drop", "Rust", false, 1500, "wound abrasion grazed graze hand skin bicycle bike scrape fall"),
            new Medicine("V-11", "Hushbell", "Ringing in the ear", "Diamond", "Blue", true, 2500, "ear ears ringing tinnitus hearing pitch tone vesper"),
            new Medicine("K-02", "Koperblad", "Cold, numb fingers", "Branch", "Ochre", false, 1500, "cold numb fingers hands"),
            new Medicine("N-06", "Nachtglas", "Light sensitivity", "Star", "Purple", true, 3500, "eyes pupils photophobia light sensitivity bright painful"),
            new Medicine("F-40", "Fanil", "Heavy cough", "Dotted moon", "Green", false, 800, "cough heavy severe persistent coughing"),
            new Medicine("D-12", "Stillstep", "Vertigo", "Double diamond", "Blue", true, 3500, "dizzy dizziness vertigo spinning balance drm drempel"),
            new Medicine("M-07", "Mistkruid", "Heavy breathing with a cold", "Wave", "Slate", false, 1500, "breathing breath cold chest heavy"),
            new Medicine("R-80", "Rietbalsem", "Cracked skin", "Double drop", "Rust", false, 1500, "hands cracks skin knuckles dry split"),
            new Medicine("S-31", "Somnax", "Trouble falling asleep", "Barred eye", "Burgundy", true, 3500, "sleep insomnia awake falling asleep"),
            new Medicine("L-05", "Luw", "Dry, watery eyes", "Feather", "Ochre", false, 800, "eye eyes watering watery wind tears dry gritty red irritated")
        };

        public static readonly Practice[] Practices =
        {
            new Practice("De Brink Clinic", "Ivory cotton paper", "Ring", PaperStock.Cotton),
            new Practice("Kreek Practice", "Blue-grey stock, blue fibres", "Diamond", PaperStock.BlueFibre),
            new Practice("Linde Surgery", "Cream flax, brown fibres", "Branch", PaperStock.Flax)
        };

        static readonly string[] Names101 = { "Noor Brak", "Mara Veld", "Bas Riet", "Ada Reep", "Wim Duin", "Daan Pol", "Cato Riet",
                "Ivo Kreek", "Ella Mos", "Sef Lee", "Fien Vos" , "Lena Beek", "Roos Smit", "Otto Maas", "Els Post", "Hugo Kist", "Pim Berg", "Floris Vos", "Dirk Dam", "Iris Wiel", "Koen Hout", "Tess Laan", "Vera Bos", "Lotte Zand", "Jens Kok", "Olga Krol", "Jan Zwart", "Erik Vink", "Mats Mees", "Bram Prins", "Rosa Blom", "Nils Dek", "Sanne Wit" };
        public static readonly Prescription[] Prescriptions = Build101();
        static Prescription[] Build101()
        {
            var records=new List<Prescription>
        {
            new Prescription("RX-241", "Mara Veld", "S-13", Practices[0]),
            new Prescription("RX-516", "Ivo Kreek", "V-11", Practices[1]),
            new Prescription("RX-082", "Ada Reep", "N-06", Practices[2]),
            new Prescription("RX-374", "Daan Pol", "D-12", Practices[1]),
            new Prescription("RX-419", "Ella Mos", "S-31", Practices[0]),
            new Prescription("RX-1428", "Noor Brak", "F-04", Practices[0]),
            new Prescription("RX-468", "Wim Duin", "M-07", Practices[2]),
            new Prescription("RX-139", "Bas Riet", "K-02", Practices[0]),
            new Prescription("RX-379", "Cato Riet", "R-08", Practices[2]),
            new Prescription("RX-712", "Cato Riet", "R-80", Practices[2]),
            new Prescription("RX-851", "Sef Lee", "F-40", Practices[1]),
            new Prescription("RX-573", "Fien Vos", "L-05", Practices[1])
            };
            for(int i=0;i<Names101.Length;i++)
            for(int j=0;j<Medicines.Length;j++){
                string name=Names101[i],code=Medicines[j].Code;
                if(!records.Exists(p=>p.Patient==name && p.Code==code))
                    records.Add(new Prescription("RX-"+(3000+i*12+j),name,code,Practices[i%3]));
            }
            return records.ToArray();
        }

        private readonly List<string> audit = new List<string>();
        private readonly List<string> incidents = new List<string>();
        private readonly List<Visit> visits;
        private static readonly int[] Quotas = { 0, 17500, 20000, 22500, 25000, 27500, 30000 };
        public int QuotaCents => Quotas[Math.Min(Stage, Quotas.Length - 1)];
        public string NightDate => new DateTime(1998, 11, 19).AddDays(Stage).ToString("MM/dd/yyyy",
            System.Globalization.CultureInfo.InvariantCulture);
        public int OpeningRating { get; }
        public int Rating { get; private set; }
        private readonly List<string> reviews;
        public IReadOnlyList<string> Reviews => reviews;
        public int SalesCents { get; private set; }
        public int RegisterCents { get; private set; }
        public int BonusCents { get; private set; }
        public int PenaltyCents { get; private set; }
        internal const int IntruderSalePenaltyCents = 4000;
        private int pendingIntruderPenaltyCents;
        public int IntruderPenaltyTotalCents { get; private set; }
        // Opening surplus and supply spending are a single pool: no dollar can be used twice.
        public int QuotaCarryInCents { get; private set; }
        public int QuotaSpendingCents { get; private set; }
        public int QuotaFundsCents => QuotaCarryInCents + TakingsCents - QuotaSpendingCents;
        public int QuotaRemainingCents => Math.Max(0, QuotaCents - QuotaFundsCents);
        public bool QuotaMet => Stage == 0 || QuotaFundsCents >= QuotaCents;
        // Emergency fuel is repaid out of surplus only. Protect the current quota.
        internal int FuelAccount, OpeningFuelAccount, EmergencyCans;
        internal int FuelPaid => Math.Min(FuelAccount, Math.Max(0, QuotaFundsCents - QuotaCents));
        public int QuotaCarryOutCents => Math.Max(0, QuotaFundsCents - QuotaCents) - FuelPaid;
        internal void SetQuotaFunds(int openingCredit, int spending)
        {
            QuotaCarryInCents = Math.Max(0, openingCredit);
            QuotaSpendingCents = Math.Max(0, spending);
        }
        public bool Fired => !Aborted && Mode == TurnMode.Finished && !QuotaMet;
        public bool FinalNight => Stage >= Quotas.Length - 1;
        public bool CampaignComplete => FinalNight && Passed;

        public const int ShelfCapacity = 2, ReserveCapacity = 5;
        internal sealed class StockLevels
        {
            public readonly int[] Shelf, Reserve;

            public StockLevels()
            {
                Shelf = new int[Medicines.Length];
                Reserve = new int[Medicines.Length];
                Array.Fill(Shelf, ShelfCapacity);
                Array.Fill(Reserve, ReserveCapacity);
            }

            public StockLevels(StockLevels previous)
            {
                Shelf = (int[])previous.Shelf.Clone();
                Reserve = (int[])previous.Reserve.Clone();
            }
        }

        public readonly StockLevels OpeningStock, CurrentStock;
        public int OpeningTillCents { get; }
        public int TakingsCents { get; private set; }
        public int TillBalanceCents => OpeningTillCents + TakingsCents;
        public int Stage { get; }
        public bool IsGuidedVisit => Stage == 0 && Completed < 3;
        public readonly GeneratorSupply OpeningSupply, Supply;
        public bool Aborted { get; private set; }
        public int SecurityGaps { get; private set; }
        public int Pressure { get; private set; }
        public DecisionReaction Reaction { get; private set; }
        public bool Passed => Mode == TurnMode.Finished && !Aborted && !Fired;
        public int Completed { get; private set; }
        public int Damage { get; private set; }
        public int Served { get; private set; }
        public int CorrectRefusals { get; private set; }
        public int IntrudersSupplied { get; private set; }
        internal Visit ClosingImitator137 { get; private set; }
        internal bool ClosingChaseCleared137 { get; private set; }
        internal void CompleteClosingChase137() { ClosingChaseCleared137 = true; }
        internal void ArmTestClosingChase137() { ClosingImitator137 = SpecialVisit137(1); ClosingChaseCleared137 = false; }
        internal static Visit SpecialVisit137(int kind) => kind == 1
            ? new Visit("Mara Veenstra", "My neck is so stiff. I must have slept wrong. My fingers feel cold and numb.", "K-02", 1, Exam.None, VisitorKind.Double)
            : new Visit("Els Koster", "My eyes are dry. I haven't been able to stop smiling all evening.", "L-05", 3, Exam.None, VisitorKind.Demon);
        public int PaperErrors { get; private set; }
        public int AccurateMarks { get; private set; }
        public int Misidentified { get; private set; }
        public bool Suspicious { get; private set; }
        public TurnMode Mode { get; private set; } = TurnMode.Customer;
        public Visit Current => Mode == TurnMode.Customer ? visits[Completed] : null;
        public int Total => visits.Count;
        public IReadOnlyList<string> Audit => audit;
        public IReadOnlyList<string> Incidents => incidents;
        public string Feedback { get; private set; } = "";

        public ApothecaryShift(int session, int seed, StockLevels previousStock = null, int openingTillCents = 0,
            GeneratorSupply openingSupply = null, bool startOutside = false, int rating = 40, IEnumerable<string> priorReviews = null, int[] deliveredStock = null)
        {
            Stage = session;
            OpeningRating = Rating = rating;
            reviews = priorReviews == null ? new List<string>() : new List<string>(priorReviews);
            OpeningTillCents = openingTillCents;
            OpeningSupply = openingSupply == null ? new GeneratorSupply() : new GeneratorSupply(openingSupply);
            Supply = new GeneratorSupply(OpeningSupply);
            if (startOutside) Mode = TurnMode.Arrival;
            OpeningStock = previousStock == null ? new StockLevels() : new StockLevels(previousStock);
            CurrentStock = new StockLevels(OpeningStock);
            visits = new List<Visit>();
            if (session == 0)
            {
                visits.Add(new Visit("Noor Brak", "My throat burns. I've had a sore throat all evening.", "F-04",
                    0, Exam.Throat, nervous: true, soreThroat: true));
                visits.Add(new Visit("Ivo Kreek", "There is a ring in my left ear. I brought my prescription.", "V-11",
                    7, Exam.Hearing, response: Signal.Asymmetric, rx: "RX-516"));
                visits.Add(new Visit("Ada Reep", "Could you turn that light away? My eyes are sensitive tonight.",
                    "N-06", 3, Exam.Light, VisitorKind.Double, Signal.Reversed, rx: "RX-082"));
            }
            VaryVisits(new Random(seed), deliveredStock);

        }

        internal static Visit[] StandardVisitors()
        {
            return new Visit[]
            {
                new Visit("Noor Brak", "My throat burns when I swallow.", "F-04", 0, Exam.Throat, soreThroat: true),
                new Visit("Mara Veld", "The dreams are waking me up again.", "S-13", 1, Exam.None, rx: "RX-241"),
                new Visit("Bas Riet", "My fingers have gone cold and numb.", "K-02", 2, Exam.Hand, nervous: true),
                new Visit("Ada Reep", "The streetlight made my eyes hurt.", "N-06", 3, Exam.Light, rx: "RX-082"),
                new Visit("Wim Duin", "It feels heavy when I breathe.", "M-07", 4, Exam.Breath),
                new Visit("Daan Pol", "The room spins when I turn around.", "D-12", 5, Exam.None, rx: "RX-374"),
                new Visit("Cato Riet", "I scraped my hand on the bicycle chain.", "R-08", 6, Exam.Scrape, nervous: true),
                new Visit("Ivo Kreek", "There is a ring in my left ear.", "V-11", 7, Exam.Hearing, response: Signal.Asymmetric, rx: "RX-516"),
                new Visit("Ella Mos", "I can't fall asleep. Here's the prescription.", "S-31", 8, Exam.None, rx: "RX-419"),
                new Visit("Sef Lee", "I have a heavy cough. I can barely stop coughing.", "F-40", 9, Exam.Cough),
                new Visit("Fien Vos", "My eyes are watering in the wind.", "L-05", 10, Exam.Light)
            };
        }

        internal static Visit ThroatVariant(Visit source, VisitorKind kind, bool patches, int alternatePhoto, bool anomalyLeft = false)
        {
            if (!source.IsThroatCase) throw new ArgumentException("Expected an F-04 visit.");
            bool wrongPhoto = kind == VisitorKind.Double;
            if (wrongPhoto && (alternatePhoto < 0 || alternatePhoto == source.Appearance || alternatePhoto >= 33))
                throw new ArgumentOutOfRangeException(nameof(alternatePhoto));
            return new Visit(source.Name, source.Request, source.MedicineCode, source.Appearance,
                Exam.Throat, kind, Signal.Typical, nervous: source.Nervous, soreThroat: patches,
                documentAppearance: wrongPhoto ? alternatePhoto : source.Appearance, anomalyLeft: anomalyLeft);
        }

        private void VaryVisits(Random random, int[] deliveredStock)
        {
            Visit[] pool = StandardVisitors();
            // The same person can return with a different complaint. This also makes
            // the R-80 stock row a legitimate sale during ordinary service.
            if (random.NextDouble() < .26)
                pool[6] = new Visit("Cato Riet", "The skin across my knuckles keeps splitting.",
                    "R-80", 6, Exam.None);
            int[] minima = { 8, 11, 12, 12, 13, 13, 14 };
            int[] maxima = { 10, 12, 12, 13, 13, 14, 14 };
            int count = random.Next(minima[Stage], maxima[Stage] + 1);
            if (Stage > 0) count += Rating >= 45 ? random.Next(1, 3) : Rating < 25 ? -4 : Rating < 35 ? -2 : 0;
            int[] minCopies = {1,1,2,2,3,3,4}, maxCopies = {2,3,4,5,6,7,8};
            int copies = random.Next(minCopies[Stage], maxCopies[Stage]+1);
            count += copies - (Stage == 0 ? 1 : 2);
            if (Stage > 0) visits.Clear();
            for (int slot = Stage == 0 ? 1 : 0; slot < copies; slot++)
            {
                if (slot == 1 && Stage > 0)
                {
                    Visit forgery = pool[3];
                    visits.Add(new Visit(forgery.Name, forgery.Request, forgery.MedicineCode, forgery.Appearance, forgery.Examination,
                        VisitorKind.Demon, forgery.Response, rx: forgery.Rx,
                        prescriptionFault: (PrescriptionFault)(1 + (Stage - 1) % 3)));
                    continue;
                }
                int encounter = random.Next(15);
                Visit copy = encounter < 5 ? pool[0] : encounter < 8 ? pool[4] : encounter==8 ? pool[6] : pool[random.Next(1, pool.Length)];
                // Keep faces distinct within the intruder group. Reserve Ada for
                // the forged prescription and leave the tutorial roster intact.
                int firstChoice = copy.Appearance;
                for (int attempt=0;attempt<pool.Length;attempt++)
                {
                    if (!(slot == 0 && copies > 1 && copy.Appearance == 3) &&
                        !visits.Exists(v => v.Appearance == copy.Appearance)) break;
                    copy = pool[(firstChoice + attempt + 1) % pool.Length];
                }
                if (copy.IsThroatCase)
                {
                    VisitorKind kind = random.Next(2) == 0 ? VisitorKind.Double : VisitorKind.Demon;
                    int alternate = (copy.Appearance + random.Next(1, pool.Length)) % pool.Length;
                    visits.Add(ThroatVariant(copy, kind, random.Next(2) == 0, alternate, random.Next(2) == 0));
                }
                else if (copy.Examination == Exam.Breath && encounter < 8)
                {
                    visits.Add(new Visit(copy.Name, copy.Request, copy.MedicineCode, copy.Appearance,
                        Exam.Breath, VisitorKind.Demon, Signal.Typical, anomalyLeft: random.Next(2) == 0));
                }
                else
                {
                    visits.Add(new Visit(copy.Name, copy.Request, copy.MedicineCode, copy.Appearance, copy.Examination,
                        VisitorKind.Double, Signal.Typical, rx: copy.Rx, documentAppearance: (copy.Appearance + 4) % pool.Length));
                }
            }
            var candidates = new List<Visit>(pool);
            candidates.RemoveAll(candidate => visits.Exists(v => v.Appearance == candidate.Appearance));
            // Prescriptions become more common as the quota rises.
            while (visits.Count < count)
            {
                if (candidates.Count == 0) candidates.AddRange(pool);
                List<Visit> preferred = Stage >= 2 && random.NextDouble() < .76
                    ? candidates.FindAll(candidate => candidate.Rx != null) : candidates;
                if (preferred.Count == 0) preferred = candidates;
                Visit chosen = preferred[random.Next(preferred.Count)];
                visits.Add(chosen);
                candidates.Remove(chosen);
            }
            if (Stage > 0 && Rating >= 35) SupportQuota(pool, random, deliveredStock);
            var available=new List<int>();
            for(int i=0;i<33;i++)available.Add(i);
            for(int i=0;i<visits.Count;i++){
                int pick=random.Next(available.Count);
                visits[i]=Assign101(visits[i],available[pick],random.Next(4));
                available.RemoveAt(pick);
            }
            int first = Stage == 0 ? 3 : 0;
            for (int i = visits.Count - 1; i > first; i--)
            {
                int j = random.Next(first, i + 1);
                (visits[i], visits[j]) = (visits[j], visits[i]);
            }
            // Bonus encounters; never replace a quota-supporting human sale.
            if (Stage == 1 || Stage == 3)
                visits.Insert(random.Next(1, visits.Count), SpecialVisit137(Stage == 1 ? 1 : 2));
        }

        internal static Visit[] Preview101(){
            var originals=StandardVisitors();
            var list=new Visit[33];
            for(int i=0;i<33;i++){
                var v=originals[i%11];
                list[i]=Assign101(v,i,i/11);
            }
            return list;
        }
        static Visit Assign101(Visit v,int id,int variant){
            Exam exam=v.Examination;
            string line=v.Request;
            if(v.MedicineCode=="L-05"){
                exam=Exam.Light;
                line=variant==0?"My eyes feel dry and gritty. They water in the wind.":"My eyes feel dry, but the tears keep coming.";
            }
            if(v.MedicineCode=="R-08"){
                if(variant>0){
                    exam=Exam.Cheek;
                    line=variant==1?"I scraped my cheek on a branch. Can you take a look?":"I grazed my cheek on a rough wall.";
                } else line="I scraped the back of my hand.";
            }
            return new Visit(Names101[id],line,v.MedicineCode,id,exam,v.Kind,v.Response,v.Nervous,v.SoreThroat,
                sheet:v.Sheet, documentAppearance:v.DocumentAppearance==v.Appearance?id:(id+4)%33,
                forgedDate:v.ForgedDate,prescriptionFault:v.RxFault,anomalyLeft:v.AnomalyLeft);
        }

        private void SupportQuota(Visit[] pool, Random random, int[] deliveredStock, int testTarget = -1)
        {
            var supply = new int[Medicines.Length];
            var demand = new int[Medicines.Length];
            for (int i = 0; i < supply.Length; i++)
                supply[i] = OpeningStock.Shelf[i] + OpeningStock.Reserve[i] + (deliveredStock?[i] ?? 0);

            foreach (Visit visit in visits)
                if (visit.Kind == VisitorKind.Human) demand[MedicineIndex(visit)]++;

            int possibleSales = 0;
            for (int i = 0; i < supply.Length; i++)
                possibleSales += Math.Min(supply[i], demand[i]) * Medicines[i].PriceCents;

            while (possibleSales < (testTarget < 0 ? QuotaCents : testTarget))
            {
                int removeAt = -1;
                int lostSale = int.MaxValue;
                for (int i = visits.Count - 1; i >= 0; i--)
                {
                    if (visits[i].Kind != VisitorKind.Human) continue;
                    int item = MedicineIndex(visits[i]);
                    int value = demand[item] > supply[item] ? 0 : Medicines[item].PriceCents;
                    if (value >= lostSale) continue;
                    removeAt = i;
                    lostSale = value;
                }

                Visit replacement = null;
                int gainedSale = lostSale;
                int start = random.Next(pool.Length);
                for (int i = 0; i < pool.Length; i++)
                {
                    Visit candidate = pool[(start + i) % pool.Length];
                    int item = MedicineIndex(candidate);
                    if (demand[item] >= supply[item] || Medicines[item].PriceCents <= gainedSale) continue;
                    replacement = candidate;
                    gainedSale = Medicines[item].PriceCents;
                }
                if (replacement == null) break;

                demand[MedicineIndex(visits[removeAt])]--;
                demand[MedicineIndex(replacement)]++;
                visits[removeAt] = replacement;
                possibleSales += gainedSale - lostSale;
            }
        }

        private static int MedicineIndex(Visit visit) =>
            Array.FindIndex(Medicines, medicine => medicine.Code == visit.MedicineCode);

        [Serializable] internal sealed class VisitSave
        {
            public string name, request, rx, code, documentName;
            public int appearance, documentAppearance, exam, kind, response, sheet, fault;
            public bool nervous, sore, forged, anomalyLeft;
            public VisitSave(Visit v)
            {
                name=v.Name; request=v.Request; rx=v.Rx; code=v.MedicineCode; documentName=v.DocumentName;
                appearance=v.Appearance; documentAppearance=v.DocumentAppearance; exam=(int)v.Examination;
                kind=(int)v.Kind; response=(int)v.Response; sheet=(int)v.Sheet; fault=(int)v.RxFault;
                nervous=v.Nervous; sore=v.SoreThroat; forged=v.ForgedDate; anomalyLeft=v.AnomalyLeft;
            }
            public Visit Restore() => new Visit(name, request, code, appearance, (Exam)exam, (VisitorKind)kind,
                (Signal)response, nervous, sore, rx, (Paper)sheet, documentName, documentAppearance, forged,
                string.IsNullOrEmpty(rx), (PrescriptionFault)fault, anomalyLeft);
        }
        [Serializable] internal sealed class ShiftSave
        {
            public int stage, openingRating, rating, openingTill, sales, register, bonus, penalty, takings;
            // Absent in older saves: those transactions were already evaluated.
            public int pendingIntruderPenalty, intruderPenaltyTotal;
            public int completed, damage, served, refusals, intruders, paperErrors, marks, misidentified, pressure, gaps, mode, reaction;
            public bool aborted, suspicious, leaking, openingLeaking;
            public double fuel, openingFuel;
            public int cans, openingCans;
            public string feedback;
            public int[] shelf, reserve, openingShelf, openingReserve;
            public int fuelAccount, openingFuelAccount, emergencyCans;
            public string[] reviews, audit, incidents;
            public VisitSave[] visits;
            public VisitSave closingImitator137;
            public bool closingChaseCleared137;
        }
        internal ShiftSave CaptureShift()
        {
            return new ShiftSave {
                stage=Stage, openingRating=OpeningRating, rating=Rating, openingTill=OpeningTillCents,
                fuelAccount=FuelAccount, openingFuelAccount=OpeningFuelAccount, emergencyCans=EmergencyCans,
                sales=SalesCents, register=RegisterCents, bonus=BonusCents, penalty=PenaltyCents, takings=TakingsCents,
                pendingIntruderPenalty=pendingIntruderPenaltyCents, intruderPenaltyTotal=IntruderPenaltyTotalCents,
                completed=Completed, damage=Damage, served=Served, refusals=CorrectRefusals, intruders=IntrudersSupplied,
                paperErrors=PaperErrors, marks=AccurateMarks, misidentified=Misidentified, pressure=Pressure, gaps=SecurityGaps,
                mode=(int)Mode, reaction=(int)Reaction, aborted=Aborted, suspicious=Suspicious, feedback=Feedback,
                fuel=Supply.Fuel, cans=Supply.ReserveCans, leaking=Supply.Leaking,
                openingFuel=OpeningSupply.Fuel, openingCans=OpeningSupply.ReserveCans, openingLeaking=OpeningSupply.Leaking,
                shelf=(int[])CurrentStock.Shelf.Clone(), reserve=(int[])CurrentStock.Reserve.Clone(),
                openingShelf=(int[])OpeningStock.Shelf.Clone(), openingReserve=(int[])OpeningStock.Reserve.Clone(),
                reviews=reviews.ToArray(), audit=audit.ToArray(), incidents=incidents.ToArray(),
                visits=visits.ConvertAll(v=>new VisitSave(v)).ToArray(),
                closingImitator137=ClosingImitator137==null?null:new VisitSave(ClosingImitator137),
                closingChaseCleared137=ClosingChaseCleared137
            };
        }
        internal static ApothecaryShift RestoreShift(ShiftSave d)
        {
            if(d==null || d.stage<0 || d.stage>=Quotas.Length || d.visits==null || d.visits.Length==0 ||
                d.completed<0 || d.completed>d.visits.Length || !Enum.IsDefined(typeof(TurnMode),d.mode) ||
                (d.mode==(int)TurnMode.Customer && d.completed>=d.visits.Length)) throw new ArgumentException("Invalid shift save");
            var stock=new StockLevels();
            Array.Copy(d.openingShelf,stock.Shelf,Medicines.Length); Array.Copy(d.openingReserve,stock.Reserve,Medicines.Length);
            var result=new ApothecaryShift(d.stage, 1938, stock,d.openingTill,
                new GeneratorSupply(d.openingFuel,d.openingCans,d.openingLeaking),true,d.openingRating,d.reviews);
            result.visits.Clear(); foreach(var v in d.visits) result.visits.Add(v.Restore());
            Array.Copy(d.shelf,result.CurrentStock.Shelf,Medicines.Length); Array.Copy(d.reserve,result.CurrentStock.Reserve,Medicines.Length);
            result.Supply.Restore(d.fuel,d.cans,d.leaking);
            result.FuelAccount=d.fuelAccount; result.OpeningFuelAccount=d.openingFuelAccount; result.EmergencyCans=d.emergencyCans;
            result.Rating=d.rating; result.SalesCents=d.sales; result.RegisterCents=d.register; result.BonusCents=d.bonus;
            result.PenaltyCents=d.penalty; result.TakingsCents=d.takings; result.Completed=d.completed; result.Damage=d.damage;
            result.pendingIntruderPenaltyCents=Math.Max(0,d.pendingIntruderPenalty);
            // 116/117 saves lack the total field and used $15 per intruder.
            // Preserve those historical charges, including unsettled ones.
            result.IntruderPenaltyTotalCents=d.intruderPenaltyTotal>0 ? d.intruderPenaltyTotal : Math.Max(0,d.intruders)*1500;
            result.Served=d.served; result.CorrectRefusals=d.refusals; result.IntrudersSupplied=d.intruders;
            result.PaperErrors=d.paperErrors; result.AccurateMarks=d.marks; result.Misidentified=d.misidentified;
            result.Pressure=d.pressure; result.SecurityGaps=d.gaps; result.Mode=(TurnMode)d.mode;
            result.Reaction=(DecisionReaction)d.reaction; result.Aborted=d.aborted; result.Suspicious=d.suspicious;
            result.Feedback=d.feedback??"";
            if(d.audit!=null) result.audit.AddRange(d.audit); if(d.incidents!=null) result.incidents.AddRange(d.incidents);
            result.ClosingChaseCleared137=d.closingChaseCleared137;
            result.ClosingImitator137=d.closingImitator137?.Restore();
            if(result.ClosingImitator137==null && d.intruders>0)
                result.ClosingImitator137=result.visits.Find(v=>v.Kind!=VisitorKind.Human && result.audit.Exists(line=>
                    line.StartsWith(v.Name+" (imitator)",StringComparison.Ordinal) && line.Contains("Medicine issued to an imitator")));
            // Pre-91 counter attacks are discarded when loading older saves.
            return result;
        }

        public void StartService()
        {
            if (Mode == TurnMode.Arrival) Mode = TurnMode.Customer;
        }

        public void SelectTestVisit(int position, Visit replacement = null)
        {
            Completed = Math.Clamp(position, 0, visits.Count);
            if (Completed < visits.Count && replacement != null) visits[Completed] = replacement;
            Aborted = false;
            Suspicious = false;
            Reaction = DecisionReaction.None;
            Mode = Completed < visits.Count ? TurnMode.Customer : TurnMode.Closing;
        }

        // Called only on a fresh isolated F8 test shift. All decisions use the real ledger and stock.
        internal bool CompletePerfectTest(int extraBudget, out int soldItem)
        {
            soldItem = -1;
            if (Mode != TurnMode.Arrival || Completed != 0) return false;
            Visit[] pool = StandardVisitors();
            var remaining = new int[Medicines.Length];
            for (int i = 0; i < remaining.Length; i++) remaining[i] = ShelfCount(i) + ReserveCount(i);
            // Make the test roster legally dispensable and avoid impossible stock demand.
            for (int i = 0; i < visits.Count; i++)
            {
                Visit v = visits[i];
                if (v.Kind != VisitorKind.Human) continue;
                int item = MedicineIndex(v);
                if (item < 0 || remaining[item] == 0 ||
                    (Medicines[item].Prescription && !MatchesPrescription(v, Medicines[item])))
                {
                    Visit replacement = Array.Find(pool, candidate => {
                        int n = MedicineIndex(candidate);
                        return n >= 0 && remaining[n] > 0 &&
                            (!Medicines[n].Prescription || MatchesPrescription(candidate, Medicines[n]));
                    });
                    if (replacement == null) return false;
                    visits[i] = replacement;
                    item = MedicineIndex(replacement);
                }
                remaining[item]--;
            }
            // A test should show actual surplus and the cost of a carton, not fabricated cash.
            SupportQuota(pool, new Random(61), null, QuotaCents + extraBudget);
            Array.Clear(remaining, 0, remaining.Length);
            int expected = 0;
            foreach (Visit v in visits)
            {
                if (v.Kind != VisitorKind.Human) continue;
                int i = MedicineIndex(v);
                if (i < 0 || ++remaining[i] > ShelfCount(i) + ReserveCount(i) ||
                    (Medicines[i].Prescription && !MatchesPrescription(v, Medicines[i]))) return false;
                expected += Medicines[i].PriceCents;
            }
            if (expected + QuotaCarryInCents - QuotaSpendingCents < QuotaCents) return false;
            StartService();
            while (Mode == TurnMode.Customer)
            {
                Visit v = Current;
                if (v.Kind == VisitorKind.Human)
                {
                    int i = MedicineIndex(v);
                    if (ShelfCount(i) == 0 && !Restock(i)) return false;
                    if (!Resolve(Medicines[i])) return false;
                    soldItem = i;
                }
                else
                {
                    if (!ResolveIncidentAtCounter(false,false)) return false;
                    expected+=4000;
                }
                Continue();
            }
            return Mode == TurnMode.Closing && TakingsCents == expected;
        }

        public void RecordIncident(string message) => incidents.Add(message);

        public bool TryStealReserve(int medicineIndex, int quantity, out int stolen, bool atOpening = false)
        {
            stolen = Math.Min(CurrentStock.Reserve[medicineIndex], Math.Max(0, quantity));
            CurrentStock.Reserve[medicineIndex] -= stolen;
            if (atOpening) OpeningStock.Reserve[medicineIndex] -= stolen;
            return stolen > 0;
        }

        public void RecordSecurityGap(string opening)
        {
            SecurityGaps++;
            RecordIncident("Unsecured at departure: " + opening + ".");
        }

        public void Abort(string reason)
        {
            if (Mode == TurnMode.Finished) return;
            RecordIncident(reason);
            Aborted = true;
            Mode = TurnMode.Finished;
        }

        public int ShelfCount(int index) => CurrentStock.Shelf[index];
        public int ReserveCount(int index) => CurrentStock.Reserve[index];

        public bool TakeStock(int index, bool reserve)
        {
            int[] row = reserve ? CurrentStock.Reserve : CurrentStock.Shelf;
            if (row[index] <= 0) return false;
            row[index]--;
            return true;
        }

        public bool PutPackOnShelf(int index)
        {
            if (ShelfCount(index) >= ShelfCapacity) return false;
            CurrentStock.Shelf[index]++;
            return true;
        }

        public bool Restock(int index)
        {
            if (ReserveCount(index) == 0 || ShelfCount(index) >= ShelfCapacity) return false;
            CurrentStock.Reserve[index]--;
            CurrentStock.Shelf[index]++;
            return true;
        }

        public static Prescription FindPrescription(string name, string product) =>
            Array.Find(Prescriptions, rx => rx.Patient == name && rx.Code == product);

        public static string PatientId(string name)
        {
            string[] names = Names101;
            int index = Math.Max(0, Array.IndexOf(names, name));
            return "ID-" + (3216 + index * 71).ToString("D5", System.Globalization.CultureInfo.InvariantCulture);
        }

        public static string PatientBirth(int appearance) =>
            appearance<11 ? "06/" + (10 + appearance).ToString("D2") + "/" + (1969 - (appearance * 7) % 46) :
            (1+appearance*5%12).ToString("D2")+"/"+(1+appearance*11%28).ToString("D2")+"/"+(1978-appearance*13%55);

        public static Prescription Lookup(string id)
        {
            string normalized = id?.Trim().Replace(" ", "").Replace("-", "");
            if (string.IsNullOrEmpty(normalized)) return null;
            if (!normalized.StartsWith("RX", StringComparison.OrdinalIgnoreCase)) normalized = "RX" + normalized;
            return Array.Find(Prescriptions,
                entry => string.Equals(entry.Id.Replace("-", ""), normalized, StringComparison.OrdinalIgnoreCase));
        }

        public static Practice PrintedPractice(Visit visit) =>
            Array.Find(Prescriptions, entry => entry.Patient == visit.Name && entry.Code == visit.MedicineCode)?.Practice
            ?? Practices[0];

        public static bool MatchesPrescription(Visit visit, Medicine medicine)
        {
            Prescription rx = Lookup(visit.Rx);
            return rx != null && rx.Patient == visit.Name && rx.Patient == visit.DocumentName
                && rx.Patient == visit.PrintedName && rx.Code == visit.MedicineCode && rx.Code == medicine.Code
                && !visit.ForgedDate;
        }

        public void ToggleSuspicion()
        {
            if (Current != null) Suspicious = !Suspicious;
        }

        public bool Resolve(Medicine medicine, bool alreadyPicked = false)
        {
            Visit visit = Current;
            int index = medicine == null ? -1 : Array.IndexOf(Medicines, medicine);
            if (visit == null || medicine == null ||
                index < 0 || (!alreadyPicked && ShelfCount(index)==0)) return false;
            Reaction = DecisionReaction.None;
            int ratingBefore = Rating;
            string outcome;
            Feedback = "‘Thank you.’";
            if (!alreadyPicked) CurrentStock.Shelf[index]--;
            RegisterCents += medicine.PriceCents;
            if (visit.Kind != VisitorKind.Human)
            {
                // Treat the payment, rating and review exactly like a successful sale.
                // Keep the fine off every live balance until closing the night.
                IntrudersSupplied++;
                if (ClosingImitator137 == null) ClosingImitator137 = visit;
                SalesCents += medicine.PriceCents;
                TakingsCents += medicine.PriceCents;
                Rate(1, "Five stars. Fast service, even after midnight.");
                pendingIntruderPenaltyCents += IntruderSalePenaltyCents;
                IntruderPenaltyTotalCents += IntruderSalePenaltyCents;
                outcome = "Medicine issued to an imitator. $40 penalty";
            }
            else if (medicine.Code != visit.MedicineCode || medicine.Prescription && !MatchesPrescription(visit, medicine))
                {
                    if (medicine.Prescription && !MatchesPrescription(visit, medicine))
                    {
                        PaperErrors++;
                        Reaction = DecisionReaction.InvalidPrescription;
                    }
                    else Reaction = DecisionReaction.WrongMedicine;
                    outcome = "Incorrect issue of " + medicine.Code + ". $15 penalty";
                    Charge(1500);
                    Rate(-3, "One star. Whatever was in that box made me feel worse.");
                    Feedback = "‘Wait. That's not what I asked for.’";
                }
                else
                {
                    Served++;
                    SalesCents += medicine.PriceCents;
                    TakingsCents += medicine.PriceCents;
                    Rate(1, "Five stars. Fast service, even after midnight.");
                    outcome = medicine.Code + " correctly dispensed for $" + (medicine.PriceCents / 100m).ToString("0.00", System.Globalization.CultureInfo.InvariantCulture);
                }
            CompleteVisit(visit, outcome, Rating - ratingBefore);
            return true;
        }

        public bool ResolveIncidentAtCounter(bool fled, bool killedByCreature)
        {
            Visit visit = Current;
            if (visit == null || ((fled || killedByCreature) && visit.Kind!=VisitorKind.Human)) return false;
            Reaction = DecisionReaction.None;
            Feedback = fled ? "The customer runs for the door." : "";
            int ratingBefore = Rating;
            string outcome;
            if (fled)
            {
                outcome = "Fled from the revolver.";
                Rate(-4, "One star. The clerk pulled a revolver on me.");
            }
            else if (killedByCreature)
            {
                outcome = "Taken at the hatch. Missing person report";
                Rate(-5, "A regular has gone missing after visiting the dispensary.");
            }
            else if (visit.Kind == VisitorKind.Human)
            {
                outcome = "Shot by the clerk. $100 penalty and missing person report";
                Charge(10000);
                Rate(-8, "People are asking why a customer never made it home.");
            }
            else
            {
                outcome = "Imitator stopped. $40 bonus";
                BonusCents += 4000;
                TakingsCents += 4000;
            }
            CompleteVisit(visit, outcome, Rating - ratingBefore);
            return true;
        }

        private void Charge(int cents)
        {
            PenaltyCents += cents;
            TakingsCents -= cents;
        }

        private void Rate(int change, string review)
        {
            Rating = Math.Clamp(Rating + change, 10, 50);
            if (reviews.Count == 24) reviews.RemoveAt(0);
            reviews.Add(review);
        }

        private void CompleteVisit(Visit visit, string outcome, int ratingDelta)
        {
            bool entity = visit.Kind != VisitorKind.Human;
            if (Suspicious)
            {
                if (entity) AccurateMarks++;
                else Misidentified++;
            }
            if (ratingDelta != 0)
                outcome += " / Rating " + (ratingDelta / 10m).ToString("+0.0;-0.0", System.Globalization.CultureInfo.InvariantCulture);
            audit.Add(visit.Name + " (" + (entity ? "imitator" : "human") + ") · " + outcome);
            Suspicious = false;
            Completed++;
            Mode = TurnMode.AfterCustomer;
        }

        public bool AddReserve(int index)
        {
            if (ReserveCount(index) >= ReserveCapacity) return false;
            CurrentStock.Reserve[index]++;
            return true;
        }

        public void Continue()
        {
            if (Mode != TurnMode.AfterCustomer) return;
            Mode = Completed == Total ? TurnMode.Closing : TurnMode.Customer;
        }

        internal void SettleIntruderPenalties()
        {
            // The fax (optional) or driving home can close the ledger.
            // Zero the persisted pending balance to prevent charging twice.
            if (Mode != TurnMode.Closing || pendingIntruderPenaltyCents <= 0) return;
            Charge(pendingIntruderPenaltyCents);
            pendingIntruderPenaltyCents = 0;
        }

        public void Finish()
        {
            if (Mode != TurnMode.Closing) return;
            SettleIntruderPenalties();
            Mode = TurnMode.Finished;
        }

        public void RecordShadowCatch()
        {
            Damage++;
            RecordIncident("The shape caught the clerk. Recovered outside the pharmacy.");
        }
    }
}
