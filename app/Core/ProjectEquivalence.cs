namespace CheatGuys.Script.Core;
public static class ProjectEquivalence
{
    // Revision counters and save timestamps are local bookkeeping, not authored content.
    public static bool SameContent(ScriptProject left,ScriptProject right)
    {
        var a=ProjectCodec.Clone(left);var b=ProjectCodec.Clone(right);a.Revision=b.Revision=0;a.UpdatedAt=b.UpdatedAt=DateTimeOffset.UnixEpoch;
        return ProjectCodec.Encode(a)==ProjectCodec.Encode(b);
    }
}
