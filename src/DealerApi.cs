using System;
using System.Collections.Generic;

namespace DealerSubmenu
{
    /// <summary>For car mods: sells a car at Jeremy's dealership, in the "Modded vehicles" menu.</summary>
    public static class DealerApi
    {
        internal static readonly List<string> Added = new List<string>();

        /// <summary>
        /// Sells a car at Jeremy's dealership. Call it once, for example in <c>OnInitializeMelon</c>; the car stays on
        /// sale in every save of this game session. Adding the same car again does nothing.
        /// </summary>
        /// <param name="vehicleCode">
        /// The car's vehicle code, in any case. Name and price come from the car itself. The car only has to exist by the
        /// time the player opens the list; if it does not, it is left out and the log says so.
        /// </param>
        /// <exception cref="ArgumentException">The code is empty.</exception>
        public static void AddVehicle(string vehicleCode)
        {
            if (string.IsNullOrWhiteSpace(vehicleCode)) throw new ArgumentException("The vehicle code is empty.", nameof(vehicleCode));
            if (!Added.Exists(code => string.Equals(code, vehicleCode, StringComparison.OrdinalIgnoreCase))) Added.Add(vehicleCode);
        }
    }
}
