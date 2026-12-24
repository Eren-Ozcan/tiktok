using System;
using System.Diagnostics;

namespace MaviKirmizi
{
    /// <summary>Asks Windows to serve the game before ordinary programs, so a busy computer does not slow the stream down.</summary>
    public static class GamePriority
    {
        /// <summary>Raises this process one step above normal. Returns true when it runs above normal afterwards.</summary>
        public static bool Raise()
        {
            try
            {
                using (Process me = Process.GetCurrentProcess())
                {
                    // Somebody who already chose a higher one keeps it.
                    if (!IsAboveNormal(me.PriorityClass)) me.PriorityClass = ProcessPriorityClass.AboveNormal;
                    me.Refresh();
                    return IsAboveNormal(me.PriorityClass);
                }
            }
            catch (Exception ex)
            {
                // The game runs at normal priority too, so this must never stop it.
                UnityEngine.Debug.LogWarning("The priority of the game could not be raised: " + ex.Message);
                return false;
            }
        }

        public static bool IsAboveNormal(ProcessPriorityClass p) =>
            p == ProcessPriorityClass.AboveNormal || p == ProcessPriorityClass.High || p == ProcessPriorityClass.RealTime;
    }
}
