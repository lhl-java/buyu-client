using UnityEngine;

namespace BuyuClient.Fishing
{
    /// <summary>
    /// Deterministic quadratic Bezier evaluator shared in formula with the
    /// authoritative fishing battle server (canonical 1920x1080 stage coordinates,
    /// centered at (0,0), X in [-960, 960], Y in [-540, 540]).
    /// </summary>
    public static class FishingCurveEvaluator
    {
        public const float CanonicalStageWidth = 1920f;
        public const float CanonicalStageHeight = 1080f;

        public static float ComputeProgress(
            ulong spawnTimeMs,
            uint durationMs,
            ulong serverNowMs,
            ulong frozenAccumulatedMs,
            ulong frozenUntilMs)
        {
            if (durationMs == 0) return 1f;
            ulong effectiveNow = serverNowMs;
            if (frozenUntilMs > 0 && serverNowMs < frozenUntilMs)
            {
                // Clamp clock while table freeze skill is active.
                effectiveNow = frozenUntilMs > 5000 ? frozenUntilMs - 5000 : 0;
            }
            if (effectiveNow <= spawnTimeMs) return 0f;
            ulong elapsed = effectiveNow - spawnTimeMs;
            if (elapsed > frozenAccumulatedMs)
                elapsed -= frozenAccumulatedMs;
            else
                elapsed = 0;
            return (float)((double)elapsed / durationMs);
        }

        public static Vector2 EvaluatePosition(Vector2 start, Vector2 ctrl, Vector2 end, float t)
        {
            float u = 1f - t;
            return (u * u) * start + (2f * u * t) * ctrl + (t * t) * end;
        }

        public static Vector2 EvaluateTangent(Vector2 start, Vector2 ctrl, Vector2 end, float t)
        {
            return 2f * (1f - t) * (ctrl - start) + 2f * t * (end - ctrl);
        }
    }
}
