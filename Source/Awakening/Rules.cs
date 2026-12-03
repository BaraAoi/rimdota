using System;

namespace HostileEntropyDump.Awakening
{
    // Pure, deterministic rules, shared with the executable regression tests.
    public static class Rules
    {
        public const int Day = 60000;
        public const int Hour = 2500;
        public const int ResurrectionDelay = Day;
        public const int ResurrectionCooldown = 15 * Day;
        public const int ResurrectionExhaustion = 3 * Day;
        public const int BurstDuration = 3 * Hour;
        public const int BurstCooldown = 3 * Day;
        public const int BurstExhaustion = 12 * Hour;
        public const float BurstActivationFocus = 0.30f;
        public const float SkinFocusPerHour = 0.05f;
        public const float RadianceFocusPerHour = 0.10f;

        public static bool CanStartBurst(bool operational, int level, bool active, int now, int readyAt, float focus)
        {
            return operational && level >= 6 && !active && now >= readyAt && focus >= BurstActivationFocus;
        }

        public static float HeatPerDamage(float sensitivity, bool burst)
        {
            return (burst ? 0.7f : 1f) / Math.Max(0.01f, sensitivity);
        }

        public static float AbsorbableDamage(float incoming, float heat, float maxHeat, float sensitivity, bool burst)
        {
            if (incoming <= 0f || sensitivity <= 0f) return 0f;
            float capacity = Math.Max(0f, maxHeat - heat);
            return Math.Min(incoming, capacity / HeatPerDamage(sensitivity, burst));
        }

        public static float RadianceDamage(float original, bool summoned, bool burst)
        {
            return summoned ? original : (28f * (burst ? 1.3f : 1f) + original * 0.5f);
        }

        public static float RadiancePenetration(float original, bool summoned)
        {
            return summoned ? original : 0.5f + original * 0.5f;
        }

        public static bool CanSchedule(bool qualified, bool hasOtherHolder, bool alreadyAwakened, int now, int nextResurrection)
        {
            return qualified && !hasOtherHolder && (!alreadyAwakened || now >= nextResurrection);
        }
    }
}
