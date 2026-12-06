using System;
using RimWorld;

namespace HostileEntropyDump.Awakening
{
    public static class PuppeteerKnowledge
    {
        // Use BASE skill levels, not genetic aptitudes, passions or learn rates.
        public static float Total(SkillRecord s)
        {
            float xp = s.xpSinceLastLevel;
            for (int i = 0; i < s.GetLevel(false); i++) xp += SkillRecord.XpRequiredToLevelUpFrom(i);
            return Math.Max(0f, xp);
        }
        public static float Maximum
        {
            get
            {
                float xp = -1f;
                for (int i = 0; i <= 20; i++) xp += SkillRecord.XpRequiredToLevelUpFrom(i);
                return xp;
            }
        }
        public static int LevelAt(float xp)
        {
            xp = Math.Max(0f, Math.Min(Maximum, xp));
            int level = 0;
            while (level < 20 && xp >= SkillRecord.XpRequiredToLevelUpFrom(level))
            { xp -= SkillRecord.XpRequiredToLevelUpFrom(level); level++; }
            return level;
        }
        private static void SetTotal(SkillRecord s, float xp)
        {
            xp = Math.Max(0f, Math.Min(Maximum, xp));
            int level = 0;
            while (level < 20 && xp >= SkillRecord.XpRequiredToLevelUpFrom(level))
            { xp -= SkillRecord.XpRequiredToLevelUpFrom(level); level++; }
            s.Level = level;
            s.xpSinceLastLevel = xp;
        }
        public static float Amount(SkillRecord donor, SkillRecord recipient)
        {
            if (donor == null || recipient == null || donor == recipient || donor.TotallyDisabled || recipient.TotallyDisabled) return 0f;
            return PuppeteerRules.TransferAmount(Total(donor), Math.Max(0f, Maximum - Total(recipient)));
        }
        public static bool Transfer(SkillRecord donor, SkillRecord recipient, float amount)
        {
            float available = Amount(donor, recipient);
            if (float.IsNaN(amount) || float.IsInfinity(amount) || amount <= 0f || amount > available + 0.001f) return false;
            amount = Math.Min(amount, available);
            float from = Total(donor), to = Total(recipient);
            SetTotal(donor, from - amount);
            SetTotal(recipient, to + amount * PuppeteerRules.KnowledgeEfficiency);
            return true;
        }
    }
}
