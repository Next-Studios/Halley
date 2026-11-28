using System;

namespace Halley.Core
{
    /// <summary>
    /// Coins earned in one run, and how many of them have already been paid
    /// into the wallet. A run can end more than once (hit, watch an ad to
    /// continue, hit again); paying only the unpaid part means nothing is
    /// counted twice.
    /// </summary>
    public class RunEconomy
    {
        private readonly float _multiplier;
        private readonly int _passesPerCoin;
        private int _passes;
        private float _fraction;

        public int Passes { get { return _passes; } }
        public int Earned { get; private set; }
        public int Paid { get; private set; }
        public int Unpaid { get { return Earned - Paid; } }

        public RunEconomy(float multiplier, int passesPerCoin)
        {
            _multiplier = Math.Max(0f, multiplier);
            _passesPerCoin = Math.Max(1, passesPerCoin);
        }

        /// <summary>Count one row passed. Returns the whole coins this pass added.</summary>
        /// <param name="boost">Extra factor, e.g. 2 while Double coins is active.</param>
        public int AddPass(float boost = 1f)
        {
            _passes++;
            if (_passes % _passesPerCoin != 0) return 0;
            _fraction += _multiplier * Math.Max(0f, boost);
            int whole = (int)Math.Floor(_fraction + 1e-4f);
            _fraction -= whole;
            Earned += whole;
            return whole;
        }

        public void AddBonus(int coins)
        {
            if (coins > 0) Earned += coins;
        }

        /// <summary>Marks everything earned so far as paid and returns the amount to pay now.</summary>
        public int TakeUnpaid()
        {
            int due = Earned - Paid;
            Paid = Earned;
            return due;
        }
    }
}
