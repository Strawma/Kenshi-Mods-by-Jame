using Meitou.Data.Characters;
using Meitou.Data.Fcs;

namespace BodySliders;

/// <summary>
/// How a stat- or hunger-driven body-build channel (muscle definition, muscle bulk, or starvation) is resolved for a character.
/// </summary>
public enum MuscleMode : byte
{
    /// <summary>
    /// Normal Kenshi behavior: driven by the character's skills, attributes, or hunger.
    /// </summary>
    FromSkills = 0,

    /// <summary>
    /// Turned off completely (0% definition, neutral 0.0 muscle bulk, or 0% starvation).
    /// </summary>
    Off = 1,

    /// <summary>
    /// Locked at a fixed 0..100% value regardless of skills, attributes, or hunger.
    /// </summary>
    Custom = 2,
}

/// <summary>
/// Per-character muscle definition, muscle bulk, and starvation overrides read from a look record.
/// </summary>
public readonly record struct MuscleSettings(
    MuscleMode DefinitionMode,
    int DefinitionPct,
    MuscleMode BulkMode,
    int BulkPct,
    MuscleMode StarvationMode = MuscleMode.FromSkills,
    int StarvationPct = MuscleOverride.DefaultCustomPct)
{
    public static readonly MuscleSettings Default = new(
        MuscleMode.FromSkills,
        MuscleOverride.DefaultCustomPct,
        MuscleMode.FromSkills,
        MuscleOverride.DefaultCustomPct,
        MuscleMode.FromSkills,
        MuscleOverride.DefaultCustomPct);

    public bool HasAnyOverride =>
        DefinitionMode != MuscleMode.FromSkills ||
        BulkMode != MuscleMode.FromSkills ||
        StarvationMode != MuscleMode.FromSkills;

    /// <summary>
    /// Applies these overrides to a character's stat- and hunger-driven <see cref="BodyBuild"/>.
    /// </summary>
    public BodyBuild Apply(in BodyBuild live)
    {
        float definition = DefinitionMode switch
        {
            MuscleMode.Off => 0f,
            MuscleMode.Custom => Math.Clamp(DefinitionPct, MuscleOverride.MinPct, MuscleOverride.MaxPct) * 0.01f,
            _ => live.Definition,
        };

        float muscle;
        float shapeMuscle;
        switch (BulkMode)
        {
            case MuscleMode.Off:
                muscle = 0f;
                shapeMuscle = 0f;
                break;
            case MuscleMode.Custom:
                float locked = Math.Clamp(BulkPct, MuscleOverride.MinPct, MuscleOverride.MaxPct) * 0.01f;
                muscle = locked;
                shapeMuscle = locked;
                break;
            default:
                muscle = live.Muscle;
                shapeMuscle = live.ShapeMuscle;
                break;
        }

        float starvation;
        float shapeStarvation;
        switch (StarvationMode)
        {
            case MuscleMode.Off:
                starvation = 0f;
                shapeStarvation = 0f;
                break;
            case MuscleMode.Custom:
                float locked = Math.Clamp(StarvationPct, MuscleOverride.MinPct, MuscleOverride.MaxPct) * 0.01f;
                starvation = locked;
                shapeStarvation = locked;
                break;
            default:
                starvation = live.Starvation;
                shapeStarvation = live.ShapeStarvation;
                break;
        }

        return new BodyBuild(muscle, definition, starvation, shapeMuscle, shapeStarvation);
    }

    public static string FormatMode(MuscleMode mode, int pct, string defaultLabel = "skills") => mode switch
    {
        MuscleMode.Off => "off",
        MuscleMode.Custom => $"custom:{Math.Clamp(pct, MuscleOverride.MinPct, MuscleOverride.MaxPct)}",
        _ => defaultLabel,
    };

    public string FormatSummary(in BodyBuild? live)
    {
        if (live is { } b)
        {
            var eff = Apply(in b);
            string defPart = DefinitionMode == MuscleMode.FromSkills
                ? $"def=skills({eff.Definition:0.00})"
                : $"def={FormatMode(DefinitionMode, DefinitionPct)}({eff.Definition:0.00},raw={b.Definition:0.00})";
            string bulkPart = BulkMode == MuscleMode.FromSkills
                ? $"bulk=skills({eff.ShapeMuscle:0.00})"
                : $"bulk={FormatMode(BulkMode, BulkPct)}({eff.ShapeMuscle:0.00},raw={b.ShapeMuscle:0.00})";
            string starvPart = StarvationMode == MuscleMode.FromSkills
                ? $"starv=hunger({eff.ShapeStarvation:0.00})"
                : $"starv={FormatMode(StarvationMode, StarvationPct, "hunger")}({eff.ShapeStarvation:0.00},raw={b.ShapeStarvation:0.00})";
            return $"{defPart} {bulkPart} {starvPart}";
        }

        return $"def={FormatMode(DefinitionMode, DefinitionPct)} bulk={FormatMode(BulkMode, BulkPct)} starv={FormatMode(StarvationMode, StarvationPct, "hunger")}";
    }
}

/// <summary>
/// Reads and applies per-character muscle definition, muscle bulk, and starvation overrides stored on a character's look record.
/// Hot-path methods are allocation-free and thread-safe for concurrent reads during character rendering.
/// </summary>
public static class MuscleOverride
{
    public const string KeyDefinitionMode = "muscle_def_mode";
    public const string KeyDefinitionPct = "muscle_def";
    public const string KeyBulkMode = "muscle_bulk_mode";
    public const string KeyBulkPct = "muscle_bulk";
    public const string KeyStarvationMode = "starvation_mode";
    public const string KeyStarvationPct = "starvation";

    public const string ModeSkills = "skills";
    public const string ModeHunger = "hunger";
    public const string ModeOff = "off";
    public const string ModeCustom = "custom";

    public const int MinPct = 0;
    public const int MaxPct = 100;
    public const int DefaultCustomPct = 50;

    static readonly string s_defModeKey = ModLooks.KeyOf(BodySlidersMod.ModId, KeyDefinitionMode);
    static readonly string s_defPctKey = ModLooks.KeyOf(BodySlidersMod.ModId, KeyDefinitionPct);
    static readonly string s_bulkModeKey = ModLooks.KeyOf(BodySlidersMod.ModId, KeyBulkMode);
    static readonly string s_bulkPctKey = ModLooks.KeyOf(BodySlidersMod.ModId, KeyBulkPct);
    static readonly string s_starvModeKey = ModLooks.KeyOf(BodySlidersMod.ModId, KeyStarvationMode);
    static readonly string s_starvPctKey = ModLooks.KeyOf(BodySlidersMod.ModId, KeyStarvationPct);

    public static FcsRecord? LookRecordOf(CharacterAppearance? look) =>
        look?.Loadout?.Appearance.Record ?? look?.Body?.Record;

    public static bool IsRobot(CharacterAppearance? look) =>
        look?.Race?.GetBool("is robot") ?? false;

    public static MuscleMode ParseMode(string? raw)
    {
        if (string.IsNullOrEmpty(raw)) return MuscleMode.FromSkills;
        if (raw.Equals(ModeOff, StringComparison.OrdinalIgnoreCase)) return MuscleMode.Off;
        if (raw.Equals(ModeCustom, StringComparison.OrdinalIgnoreCase)) return MuscleMode.Custom;
        return MuscleMode.FromSkills;
    }

    public static MuscleSettings ReadFromRecord(FcsRecord? record)
    {
        if (record is null || record.Strings.Count == 0)
            return MuscleSettings.Default;

        record.Strings.TryGetValue(s_defModeKey, out var rawDefMode);
        record.Strings.TryGetValue(s_bulkModeKey, out var rawBulkMode);
        record.Strings.TryGetValue(s_starvModeKey, out var rawStarvMode);

        var defMode = ParseMode(rawDefMode);
        var bulkMode = ParseMode(rawBulkMode);
        var starvMode = ParseMode(rawStarvMode);

        int defPct = record.Ints.TryGetValue(s_defPctKey, out int d)
            ? Math.Clamp(d, MinPct, MaxPct)
            : DefaultCustomPct;
        int bulkPct = record.Ints.TryGetValue(s_bulkPctKey, out int b)
            ? Math.Clamp(b, MinPct, MaxPct)
            : DefaultCustomPct;
        int starvPct = record.Ints.TryGetValue(s_starvPctKey, out int s)
            ? Math.Clamp(s, MinPct, MaxPct)
            : DefaultCustomPct;

        return new MuscleSettings(defMode, defPct, bulkMode, bulkPct, starvMode, starvPct);
    }

    public static MuscleSettings ReadFromLook(CharacterAppearance? look) =>
        ReadFromRecord(LookRecordOf(look));

    /// <summary>
    /// Fast, allocation-free override check for a character's <see cref="BodyBuild"/>.
    /// Returns true and writes <paramref name="overridden"/> when at least one muscle or starvation override is active on <paramref name="look"/>.
    /// </summary>
    public static bool TryApply(CharacterAppearance? look, in BodyBuild live, out BodyBuild overridden)
    {
        if (look is null || look.Animal is not null || IsRobot(look))
        {
            overridden = live;
            return false;
        }

        var record = LookRecordOf(look);
        if (record is null || record.Strings.Count == 0)
        {
            overridden = live;
            return false;
        }

        record.Strings.TryGetValue(s_defModeKey, out var rawDefMode);
        record.Strings.TryGetValue(s_bulkModeKey, out var rawBulkMode);
        record.Strings.TryGetValue(s_starvModeKey, out var rawStarvMode);

        var defMode = ParseMode(rawDefMode);
        var bulkMode = ParseMode(rawBulkMode);
        var starvMode = ParseMode(rawStarvMode);
        if (defMode == MuscleMode.FromSkills && bulkMode == MuscleMode.FromSkills && starvMode == MuscleMode.FromSkills)
        {
            overridden = live;
            return false;
        }

        int defPct = defMode == MuscleMode.Custom && record.Ints.TryGetValue(s_defPctKey, out int d)
            ? Math.Clamp(d, MinPct, MaxPct)
            : DefaultCustomPct;
        int bulkPct = bulkMode == MuscleMode.Custom && record.Ints.TryGetValue(s_bulkPctKey, out int b)
            ? Math.Clamp(b, MinPct, MaxPct)
            : DefaultCustomPct;
        int starvPct = starvMode == MuscleMode.Custom && record.Ints.TryGetValue(s_starvPctKey, out int s)
            ? Math.Clamp(s, MinPct, MaxPct)
            : DefaultCustomPct;

        overridden = new MuscleSettings(defMode, defPct, bulkMode, bulkPct, starvMode, starvPct).Apply(in live);
        return true;
    }

    /// <summary>
    /// Applies overrides to an optional <see cref="BodyBuild"/> (handling organic previews whose snapshot had no build yet, such as switching from a Skeleton in creation).
    /// </summary>
    public static bool TryApplyNullable(CharacterAppearance? look, BodyBuild? live, out BodyBuild overridden)
    {
        if (live is { } present)
            return TryApply(look, in present, out overridden);

        var neutral = new BodyBuild(0f, 0f, 0f, 0f, 0f);
        return TryApply(look, in neutral, out overridden);
    }
}
