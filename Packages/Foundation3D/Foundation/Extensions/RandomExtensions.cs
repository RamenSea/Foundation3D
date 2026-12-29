using System;
using RamenSea.Foundation.General;


namespace RamenSea.Foundation.Extensions
{
    public static class RandomExtensions
    {
        /// <summary>Returns a value from minValue to maxValue. Rounding can return maxValue.</summary>
        public static float Next(this Random r, float minValue, float maxValue)
        {
            var f = r.NextDouble().ToFloat();
            var diff = maxValue - minValue;
            return AtMost(minValue + (f * diff), minValue, maxValue);
        }
        /// <summary>Returns a value from minValue to maxValue. Rounding can return maxValue.</summary>
        public static float Next(this PredictableRandom r, float minValue, float maxValue)
        {
            var f = r.NextDouble().ToFloat();
            var diff = maxValue - minValue;
            return AtMost(minValue + (f * diff), minValue, maxValue);
        }
        // The sum can round to a value above maxValue. A range with minValue above maxValue keeps its value.
        private static float AtMost(float value, float minValue, float maxValue) =>
            value > maxValue && minValue <= maxValue ? maxValue : value;
        /// <summary>Returns true with the probability, from 0 (never) to 1 (always).</summary>
        public static bool NextBool(this Random r, float probability)
        {
            return r.NextDouble() < probability;
        }
        /// <summary>Returns true with the probability, from 0 (never) to 1 (always).</summary>
        public static bool NextBool(this PredictableRandom r, float probability)
        {
            return r.NextDouble() < probability;
        }
    }
}
