using System;

namespace HostileEntropyDump.Awakening
{
    public static class PuppeteerRules
    {
        public const float Range = 19.9f;
        public const int CastCooldown = 600;
        public const int SuppressionDuration = 600;
        public const float KnowledgeSmallBatch = 10000f;
        public const float KnowledgeLargeBatch = 50000f;
        public const float KnowledgeEfficiency = 0.4f;
        public static int ControlLimit(int level)
        {
            if (level <= 0) return 0;
            return level >= 6 ? 8 : level + 1;
        }
        public static float TransferAmount(float donorXp, float recipientRoom)
        {
            return Math.Max(0f, Math.Min(donorXp, recipientRoom / KnowledgeEfficiency));
        }
        public static float KnowledgeHeat(float amount) => amount * 0.002f;
        public static bool CanPayHeat(bool limit, float current, float maximum, float added)
            => !limit || current + added <= maximum;
        public static bool LinkConflicts(bool samePawn, bool ownerAlreadyLinked, bool endpointAlreadyLinked)
            => samePawn || ownerAlreadyLinked || endpointAlreadyLinked;
    }
}
