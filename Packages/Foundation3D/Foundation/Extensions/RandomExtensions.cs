using System;
using RamenSea.Foundation.General;


namespace RamenSea.Foundation.Extensions {
    public static class RandomExtensions {
        /// <summary>Returns a value from minValue to maxValue. Rounding can return maxValue.</summary>
        public static float Next(this Random r, float minValue, float maxValue) {
            var f = r.NextDouble().ToFloat();
            var diff = maxValue - minValue;
            return minValue + (f * diff);
        }
        /// <summary>Returns a value from minValue to maxValue. Rounding can return maxValue.</summary>
        public static float Next(this PredictableRandom r, float minValue, float maxValue) {
            var f = r.NextDouble().ToFloat();
            var diff = maxValue - minValue;
            return minValue + (f * diff);
        }
        public static bool NextBool(this Random r, float percentChance) {
            return r.NextDouble() < percentChance;
        }
        public static bool NextBool(this PredictableRandom r, float percentChance) {
            return r.NextDouble() < percentChance;
        }
    }
}