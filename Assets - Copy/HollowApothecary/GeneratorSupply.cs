using System;

namespace HollowApothecary
{
    internal sealed class GeneratorSupply
    {
        public const int FullTank = 100, CanCapacity = 100, ReserveCapacity = 3, WarningLevel = 25;
        public double Fuel { get; private set; }
        public int ReserveCans { get; private set; }
        public bool Leaking { get; private set; }
        public bool HasPower => Fuel > 0;
        public int Gauge => (int)Math.Ceiling(Fuel);

        public GeneratorSupply(double fuel = 85, int reserve = ReserveCapacity, bool leaking = false)
        {
            Fuel = Math.Clamp(fuel, 0, FullTank);
            ReserveCans = Math.Clamp(reserve, 0, ReserveCapacity);
            Leaking = leaking;
        }

        public GeneratorSupply(GeneratorSupply other)
            : this(other.Fuel, other.ReserveCans, other.Leaking) { }

        public static GeneratorSupply OpenNextShift(int stage, GeneratorSupply previous, out bool emergencyFuel)
        {
            emergencyFuel = false;
            if (previous == null || stage % 3 == 0) return new GeneratorSupply();
            emergencyFuel = !previous.HasPower && previous.ReserveCans == 0;
            return emergencyFuel ? new GeneratorSupply(35, 0) : new GeneratorSupply(previous);
        }

        public void Burn(double seconds)
        {
            Fuel = Math.Max(0, Fuel - Math.Max(0, seconds) * (Leaking ? 1.5 : 1) / 7d);
            if (Fuel < .000001d) Fuel = 0;
        }

        public double Impact(bool damage, double percent = 30)
        {
            double loss = Math.Min(Math.Clamp(percent, 25, 35), Fuel);
            Fuel -= loss;
            Leaking |= damage;
            return loss;
        }

        public double SabotageStrike(bool damage)
        {
            double loss = Math.Min(Fuel, 10d);
            Fuel -= loss;
            Leaking |= damage;
            return loss;
        }

        public bool Refill()
        {
            return Fuel < FullTank && TakeCan() && RefillFromHand();
        }

        public bool TakeCan()
        {
            if (ReserveCans == 0) return false;
            ReserveCans--;
            return true;
        }

        public bool RefillFromHand()
        {
            if (Fuel >= FullTank) return false;
            Fuel = FullTank;
            return true;
        }

        public void AddReserveCan() => ReserveCans = Math.Min(ReserveCans + 1, ReserveCapacity);

        public void SetTestFuel(bool full)
        {
            Fuel = full ? FullTank : 0;
            Leaking = false;
        }

        internal void Restore(double fuel, int cans, bool leaking)
        { Fuel=Math.Clamp(fuel,0,FullTank); ReserveCans=Math.Clamp(cans,0,ReserveCapacity); Leaking=leaking; }

        public void SealLeak() => Leaking = false;
    }
}
