using System;
using HollowLaws.Sim.Data;

namespace HollowLaws.Sim.Rules
{
    /// <summary>Sprint stamina, the same rule for bots, human players in the sim, and the Unity controller's feel.</summary>
    public static class Stamina
    {
        /// <summary>
        /// Advance stamina by dt seconds. Returns whether the Warden actually sprints this step. Once stamina runs out the
        /// Warden is exhausted and cannot sprint again until it has recovered to RecoverAtS (no flicker at empty).
        /// </summary>
        public static bool Step(ref float stamina, ref bool exhausted, bool wantSprint, float dt, StaminaDef def)
        {
            if (exhausted && stamina >= def.RecoverAtS) exhausted = false;
            if (wantSprint && !exhausted && stamina > 0f)
            {
                stamina = Math.Max(0f, stamina - def.DrainPerS * dt);
                if (stamina <= 0f) exhausted = true;
                return true;
            }
            stamina = Math.Min(def.MaxS, stamina + def.RegenPerS * dt);
            return false;
        }
    }
}
