using System;

namespace RamenSea.Foundation.General
{
    /// <summary>
    /// Random numbers from a seed. The same seed gives the same numbers on all platforms and .NET versions.
    /// A player can predict them, so do not use it for security.
    /// Based on System.Random of the .NET Framework. The license is in Third Party Notices.md.
    /// </summary>
    [Serializable]
    public class PredictableRandom
    {
        /// <summary>
        /// What the next numbers depend on. Save it to continue with the same numbers later.
        /// </summary>
        [Serializable]
        public struct State
        {
            public int iNext;
            public int iNextP;
            public int[] seedArray;
        }
        private const int MBIG = int.MaxValue;
        private const int MSEED = 161803398;
        private const int MZ = 0;

        private State _state;
        /// <summary>
        /// A copy of the state. To restore it, set it on a random.
        /// Throws for an array of the wrong length, and for indexes that no random can have.
        /// </summary>
        public State state
        {
            get => Copy(_state);
            set
            {
                if (value.seedArray == null || value.seedArray.Length != 56)
                {
                    throw new ArgumentException("State has no valid seedArray", nameof(value));
                }
                if (value.iNext is < 0 or > 55 || value.iNextP is < 1 or > 55 ||
                    (value.iNextP - value.iNext + 55) % 55 != 21)
                {
                    throw new ArgumentException($"State has no valid indexes: {value.iNext} and {value.iNextP}",
                        nameof(value));
                }
                _state = Copy(value);
            }
        }
        private static State Copy(State state)
        {
            state.seedArray = (int[])state.seedArray.Clone();
            return state;
        }
        public PredictableRandom()
            : this(Environment.TickCount) { }

        public PredictableRandom(int seed)
        {
            _state = new State()
            {
                seedArray = new int[56],
            };
            Reseed(seed);
        }
        public PredictableRandom(State state)
        {
            this.state = state;
        }

        public void Reseed(int seed)
        {
            int ii;
            int mj, mk;

            var subtraction = seed == int.MinValue ? int.MaxValue : Math.Abs(seed);
            mj = MSEED - subtraction;
            _state.seedArray[55] = mj;
            mk = 1;
            for (var i = 1; i < 55; i++)
            {
                ii = 21 * i % 55;
                _state.seedArray[ii] = mk;
                mk = mj - mk;
                if (mk < 0)
                {
                    mk += MBIG;
                }

                mj = _state.seedArray[ii];
            }

            for (var k = 1; k < 5; k++)
            {
                for (var i = 1; i < 56; i++)
                {
                    _state.seedArray[i] -= _state.seedArray[1 + (i + 30) % 55];
                    if (_state.seedArray[i] < 0)
                    {
                        _state.seedArray[i] += MBIG;
                    }
                }
            }

            _state.iNext = 0;
            _state.iNextP = 21;
        }

        /// <summary>
        /// Returns a number from 0 to below 1.
        /// </summary>
        protected virtual double Sample()
        {
            return InternalSample() * (1.0 / MBIG);
        }

        private int InternalSample()
        {
            int retVal;
            var locINext = _state.iNext;
            var locINextp = _state.iNextP;

            if (++locINext >= 56)
            {
                locINext = 1;
            }

            if (++locINextp >= 56)
            {
                locINextp = 1;
            }

            retVal = _state.seedArray[locINext] - _state.seedArray[locINextp];

            if (retVal == MBIG)
            {
                retVal--;
            }

            if (retVal < 0)
            {
                retVal += MBIG;
            }

            _state.seedArray[locINext] = retVal;

            _state.iNext = locINext;
            _state.iNextP = locINextp;

            return retVal;
        }

        /// <summary>
        /// Returns a number from 0 to below int.MaxValue.
        /// </summary>
        public virtual int Next()
        {
            return InternalSample();
        }

        /// <summary>
        /// Returns a number from 0 to below 1, with more possible values than Sample.
        /// </summary>
        private double GetSampleForLargeRange()
        {
            var result = InternalSample();
            var negative = InternalSample() % 2 == 0;
            if (negative)
            {
                result = -result;
            }

            double d = result;
            d += int.MaxValue - 1;
            d /= 2 * (uint)int.MaxValue - 1;
            return d;
        }

        /// <summary>
        /// Returns a number from minValue to below maxValue, or minValue if they are equal. Throws if minValue is
        /// above maxValue.
        /// </summary>
        public virtual int Next(int minValue, int maxValue)
        {
            if (minValue > maxValue)
            {
                throw new ArgumentOutOfRangeException(nameof(minValue), minValue,
                    $"It must not be above the maximum {maxValue}.");
            }

            var range = (long)maxValue - minValue;
            if (range <= int.MaxValue)
            {
                return (int)(Sample() * range) + minValue;
            }

            return (int)((long)(GetSampleForLargeRange() * range) + minValue);
        }

        /// <summary>
        /// Returns a number from 0 to below maxValue, or 0 if maxValue is 0. Throws if maxValue is below 0.
        /// </summary>
        public virtual int Next(int maxValue)
        {
            if (maxValue < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(maxValue), maxValue, "It must be 0 or more.");
            }
            return (int)(Sample() * maxValue);
        }

        /// <summary>
        /// Returns a number from 0 to below 1.
        /// </summary>
        public virtual double NextDouble()
        {
            return Sample();
        }

        /// <summary>
        /// Fills the whole array with random bytes.
        /// </summary>
        public virtual void NextBytes(byte[] buffer)
        {
            if (buffer == null)
            {
                throw new ArgumentNullException(nameof(buffer));
            }

            for (var i = 0; i < buffer.Length; i++)
            {
                buffer[i] = (byte)(InternalSample() % (byte.MaxValue + 1));
            }
        }
    }
}
