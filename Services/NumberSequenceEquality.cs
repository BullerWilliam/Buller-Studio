using BullerStudio.Models;

namespace BullerStudio.Services;

internal static class NumberSequenceEquality
{
    internal static bool Equal(IReadOnlyList<ParticleNumberKeypoint> left, IReadOnlyList<ParticleNumberKeypoint> right)
    {
        if (left.Count != right.Count) return false;
        for (var index = 0; index < left.Count; index++)
        {
            var a = left[index];
            var b = right[index];
            if (a.Time != b.Time || a.Value != b.Value || a.Envelope != b.Envelope) return false;
        }
        return true;
    }
}
