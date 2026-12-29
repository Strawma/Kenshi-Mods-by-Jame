using System.Numerics;
using Meitou.Data.Characters;
using Meitou.Simulation;

namespace BodySliders;

public enum BodyZone
{
    MidBelly = 0,
    LowerBelly = 1,
    UpperBelly = 2,
    Chest = 3,
    Shoulders = 4,
    Rear = 5,
    Hips = 6,
    Thighs = 7,
    Calves = 8,
    UpperArms = 9,
    Forearms = 10,
    Neck = 11,
    JawCheeks = 12,
    HandsFeet = 13,
    MidWidth = 14,
    UpperWidth = 15,
    RearWidth = 16,
    DoubleChin = 17,
}

public readonly record struct ZoneInfo(
    BodyZone Zone,
    string Key,
    string Label,
    string Hint,
    int Column);

public sealed class BodyProfile
{
    public const int LegacyZoneCount = 14;
    public const int ZoneCount = 18;
    public const int MinZone = -10;
    public const int MaxZone = 25;
    public const int MinScalePct = 0;
    public const int MaxScalePct = 250;

    /// <summary>
    /// Ordered list of zones as shown in the Character Editor's Body tab.
    /// </summary>
    public static readonly ZoneInfo[] Zones =
    [
        new(BodyZone.MidBelly,   "mid_belly",   "Midsection",             "Main rounded front of the torso",                 0),
        new(BodyZone.MidWidth,   "mid_width",   "Midsection Width",       "Side width of the midsection",                    0),
        new(BodyZone.LowerBelly, "lower_belly", "Lower Midsection",       "Lower front of the torso above the belt",         0),
        new(BodyZone.UpperBelly, "upper_belly", "Upper Midsection",       "Upper front of the torso into the ribs",          0),
        new(BodyZone.UpperWidth, "upper_width", "Upper Torso Width",      "Side width of the upper midsection and ribs",     0),
        new(BodyZone.Chest,      "chest",       "Chest / Bust",           "Female bust bones or male chest fullness",        0),
        new(BodyZone.Shoulders,  "shoulders",   "Shoulders",              "Rounded heavy shoulders and upper back",          0),
        new(BodyZone.Rear,       "rear",        "Rear / Seat",            "Glutes and lower back fullness",                  0),
        new(BodyZone.RearWidth,  "rear_width",  "Rear / Seat Width",      "Side width of the rear and outer hips",           0),
        new(BodyZone.Hips,       "hips",        "Waist / Hips",           "Lower waist and hip width",                       0),

        new(BodyZone.Thighs,     "thighs",      "Thighs",                 "All-round upper leg fullness",                    1),
        new(BodyZone.Calves,     "calves",      "Calves",                 "All-round lower leg fullness",                    1),
        new(BodyZone.UpperArms,  "upper_arms",  "Upper Arms",             "All-round upper arm fullness",                    1),
        new(BodyZone.Forearms,   "forearms",    "Forearms",               "All-round forearm fullness",                      1),
        new(BodyZone.Neck,       "neck",        "Neck",                   "Smooth neck thickness",                           1),
        new(BodyZone.DoubleChin, "double_chin", "Double Chin",            "Soft fullness below the chin and above the neck", 1),
        new(BodyZone.JawCheeks,  "jaw_cheeks",  "Jaw / Cheeks",           "Fuller cheeks and softer jawline",                1),
        new(BodyZone.HandsFeet,  "hands_feet",  "Hands & Feet",           "Subtle hand and foot fullness",                   1),
    ];

    public int ScalePct { get; set; } = 100;
    public int[] Values { get; } = new int[ZoneCount];

    public BodyProfile() { }

    public BodyProfile Clone()
    {
        var copy = new BodyProfile { ScalePct = ScalePct };
        Array.Copy(Values, copy.Values, ZoneCount);
        return copy;
    }

    public int Get(BodyZone z) => Values[(int)z];

    public void Set(BodyZone z, int value) => Values[(int)z] = Math.Clamp(value, MinZone, MaxZone);

    public bool IsNeutral
    {
        get
        {
            if (ScalePct <= 0) return true;
            for (int i = 0; i < ZoneCount; i++)
                if (Values[i] != 0) return false;
            return true;
        }
    }

    public bool HasBoneScaling =>
        ScalePct > 0 && (
            Get(BodyZone.MidWidth) != 0 ||
            Get(BodyZone.UpperWidth) != 0 ||
            Get(BodyZone.RearWidth) != 0 ||
            Get(BodyZone.Hips) != 0 ||
            Get(BodyZone.Thighs) != 0 ||
            Get(BodyZone.Calves) != 0 ||
            Get(BodyZone.UpperArms) != 0 ||
            Get(BodyZone.Forearms) != 0 ||
            Get(BodyZone.HandsFeet) != 0);

    public string SummaryLabel()
    {
        if (IsNeutral) return "Vanilla";
        foreach (var (name, preset) in Presets)
            if (Matches(preset)) return name;
        int maxAbs = 0;
        for (int i = 0; i < ZoneCount; i++)
            maxAbs = Math.Max(maxAbs, Math.Abs(Values[i]));
        return ScalePct == 100 ? $"Custom ({maxAbs})" : $"Custom ({ScalePct}%)";
    }

    public bool Matches(BodyProfile other) => MatchesFirst(other, ZoneCount);

    public bool MatchesFirst(BodyProfile other, int count)
    {
        if (ScalePct != other.ScalePct) return false;
        int n = Math.Min(count, ZoneCount);
        for (int i = 0; i < n; i++)
            if (Values[i] != other.Values[i]) return false;
        return true;
    }

    public void HashInto(ref StateHasher hasher)
    {
        hasher.Add(ScalePct);
        for (int i = 0; i < ZoneCount; i++)
            hasher.Add(Values[i]);
    }

    public void Write(BinaryWriter w)
    {
        w.Write(ScalePct);
        for (int i = 0; i < ZoneCount; i++)
            w.Write(Values[i]);
    }

    public static BodyProfile Read(BinaryReader r, int zoneCount)
    {
        var p = new BodyProfile { ScalePct = Math.Clamp(r.ReadInt32(), MinScalePct, MaxScalePct) };
        int count = Math.Clamp(zoneCount, 0, ZoneCount);
        for (int i = 0; i < count; i++)
            p.Values[i] = Math.Clamp(r.ReadInt32(), MinZone, MaxZone);
        return p;
    }

    public static readonly (string Name, BodyProfile Profile)[] Presets =
    [
        ("Vanilla",   MakePreset(0, 0, 0, 0, 0, 0, 0,   0, 0, 0, 0, 0, 0, 0,   0, 0, 0, 0)),
        ("Slim",      MakePreset(-3, -2, -2, -2, -2, -2, -2,  -3, -2, -2, -2, -2, -2, 0,   -2, -2, -2, 0)),
        ("Stout",     MakePreset(4, 3, 3, 2, 2, 2, 2,   2, 1, 2, 1, 2, 2, 0,   3, 2, 2, 2)),
        ("Portly",    MakePreset(6, 5, 5, 4, 3, 4, 3,   4, 2, 3, 2, 3, 3, 1,   5, 4, 4, 4)),
        ("Corpulent", MakePreset(9, 8, 7, 7, 5, 6, 5,   6, 4, 5, 3, 5, 5, 2,   8, 6, 6, 7)),
        ("Pear",      MakePreset(4, 6, 2, 3, 0, 8, 6,   7, 4, 2, 1, 2, 2, 1,   4, 1, 7, 2)),
        ("Burly",     MakePreset(4, 2, 5, 6, 6, 4, 3,   5, 4, 6, 4, 5, 3, 2,   4, 6, 3, 3)),
    ];

    static BodyProfile MakePreset(
        int midBelly, int lowerBelly, int upperBelly, int chest, int shoulders, int rear, int hips,
        int thighs, int calves, int upperArms, int forearms, int neck, int jawCheeks, int handsFeet,
        int midWidth, int upperWidth, int rearWidth, int doubleChin)
    {
        var p = new BodyProfile { ScalePct = 100 };
        p.Values[(int)BodyZone.MidBelly] = midBelly;
        p.Values[(int)BodyZone.LowerBelly] = lowerBelly;
        p.Values[(int)BodyZone.UpperBelly] = upperBelly;
        p.Values[(int)BodyZone.Chest] = chest;
        p.Values[(int)BodyZone.Shoulders] = shoulders;
        p.Values[(int)BodyZone.Rear] = rear;
        p.Values[(int)BodyZone.Hips] = hips;
        p.Values[(int)BodyZone.Thighs] = thighs;
        p.Values[(int)BodyZone.Calves] = calves;
        p.Values[(int)BodyZone.UpperArms] = upperArms;
        p.Values[(int)BodyZone.Forearms] = forearms;
        p.Values[(int)BodyZone.Neck] = neck;
        p.Values[(int)BodyZone.JawCheeks] = jawCheeks;
        p.Values[(int)BodyZone.HandsFeet] = handsFeet;
        p.Values[(int)BodyZone.MidWidth] = midWidth;
        p.Values[(int)BodyZone.UpperWidth] = upperWidth;
        p.Values[(int)BodyZone.RearWidth] = rearWidth;
        p.Values[(int)BodyZone.DoubleChin] = doubleChin;
        return p;
    }

    public static bool TryGetPreset(string name, out BodyProfile preset)
    {
        foreach (var (n, p) in Presets)
        {
            if (n.Equals(name, StringComparison.OrdinalIgnoreCase))
            {
                preset = p;
                return true;
            }
        }
        preset = null!;
        return false;
    }

    static readonly Vector3 BellyDir = Vector3.Normalize(new Vector3(0f, -0.05f, 1f));
    static readonly Vector3 LowerBellyDir = Vector3.Normalize(new Vector3(0f, -0.09f, 1f));
    static readonly Vector3 UpperBellyDir = Vector3.Normalize(new Vector3(0f, -0.08f, 1f));
    static readonly Vector3 ChestFemaleDir = Vector3.Normalize(new Vector3(0f, -0.22f, 1f));
    static readonly Vector3 ChestMaleDir = Vector3.Normalize(new Vector3(0f, -0.26f, 1f));
    static readonly Vector3 UpperBackDir = Vector3.Normalize(new Vector3(0f, 0.15f, -1f));
    static readonly Vector3 RearDir = Vector3.Normalize(new Vector3(0f, -0.14f, -1f));
    static readonly Vector3 RearLeftDir = Vector3.Normalize(new Vector3(0.72f, -0.10f, -0.68f));
    static readonly Vector3 RearRightDir = Vector3.Normalize(new Vector3(-0.72f, -0.10f, -0.68f));
    static readonly Vector3 DoubleChinDir = Vector3.Normalize(new Vector3(0f, -0.58f, 0.81f));
    static readonly Vector3 CheekLeftDir = Vector3.Normalize(new Vector3(0.84f, -0.14f, 0.52f));
    static readonly Vector3 CheekRightDir = Vector3.Normalize(new Vector3(-0.84f, -0.14f, 0.52f));

    /// <summary>
    /// Converts directional torso, chest, shoulder, rear, neck, double-chin, and cheek zones into ordered <see cref="LookBulge"/> records tuned
    /// for male or female bind-pose anatomy. Limb thickness and torso/pelvis lateral width are handled via bone scaling
    /// (<see cref="ApplyBoneScales"/>) so hanging arms and hands in bind pose never bleed into thighs, hips, or torso zones.
    /// </summary>
    public LookBulge[] BuildBulges(bool female)
    {
        if (IsNeutral) return [];

        float s = ScalePct * 0.01f;
        var list = new List<LookBulge>(24);

        // 1. Midsection front: tight X reach (~1.52) and forward center so hanging forearms & hands stay completely untouched
        float mid = Get(BodyZone.MidBelly) * s;
        if (MathF.Abs(mid) > 0.01f)
        {
            float zOff = female ? -0.15f : -0.05f;
            AddSplit(list, "Bip01 Spine1", new Vector3(0f, -0.08f, zOff), 3.3f, mid * 0.21f, 0.90f, BellyDir, new Vector3(0.46f, 1.05f, 1.25f));
        }

        // 2. Lower Midsection front: tight X reach so hanging forearms, hands, and coat sleeves stay clean
        float low = Get(BodyZone.LowerBelly) * s;
        if (MathF.Abs(low) > 0.01f)
        {
            float zOff = female ? -0.05f : 0.00f;
            AddSplit(list, "Bip01 Spine", new Vector3(0f, 0.80f, zOff), 3.0f, low * 0.18f, 0.85f, LowerBellyDir, new Vector3(0.48f, 0.95f, 1.22f));
        }

        // 3. Upper Midsection front / rib transition
        float up = Get(BodyZone.UpperBelly) * s;
        if (MathF.Abs(up) > 0.01f)
        {
            float zOff = female ? -0.15f : 0.15f;
            AddSplit(list, "Bip01 Spine2", new Vector3(0f, 0.25f, zOff), 2.9f, up * 0.15f, 0.85f, UpperBellyDir, new Vector3(0.50f, 0.95f, 1.18f));
        }

        // 4. Chest / Bust (female breast bones vs male paired pectoral offsets tightened ahead of upper arms)
        float chest = Get(BodyZone.Chest) * s;
        if (MathF.Abs(chest) > 0.01f)
        {
            if (female)
            {
                float total = chest * 0.14f;
                AddSplit(list, "L Boob", new Vector3(0f, 0f, -0.45f), 1.95f, total, 0.62f, ChestFemaleDir, new Vector3(0.75f, 0.92f, 1.18f));
                AddSplit(list, "R Boob", new Vector3(0f, 0f, -0.45f), 1.95f, total, 0.62f, ChestFemaleDir, new Vector3(0.75f, 0.92f, 1.18f));
            }
            else
            {
                float total = chest * 0.14f;
                AddSplit(list, "Bip01 Spine2", new Vector3(0.52f, 0.85f, 0.35f), 1.65f, total, 0.55f, ChestMaleDir, new Vector3(0.62f, 0.85f, 1.15f));
                AddSplit(list, "Bip01 Spine2", new Vector3(-0.52f, 0.85f, 0.35f), 1.65f, total, 0.55f, ChestMaleDir, new Vector3(0.62f, 0.85f, 1.15f));
            }
        }

        // 5. Shoulders & Upper Back
        float sh = Get(BodyZone.Shoulders) * s;
        if (MathF.Abs(sh) > 0.01f)
        {
            float armPush = sh * 0.085f;
            AddSplit(list, "Bip01 L UpperArm", new Vector3(0.08f, 0.18f, 0f), 1.50f, armPush, 0.55f, Vector3.Zero, new Vector3(0.88f, 0.85f, 0.92f));
            AddSplit(list, "Bip01 R UpperArm", new Vector3(-0.08f, 0.18f, 0f), 1.50f, armPush, 0.55f, Vector3.Zero, new Vector3(0.88f, 0.85f, 0.92f));
            float backZ = female ? -0.15f : 0.25f;
            AddSplit(list, "Bip01 Spine2", new Vector3(0f, 1.15f, backZ), 2.6f, sh * 0.10f, 0.72f, UpperBackDir, new Vector3(0.68f, 0.90f, 1.05f));
        }

        // 6. Rear / Seat: centered behind pelvis pushing strictly rearward so hanging hands stay clear
        float rear = Get(BodyZone.Rear) * s;
        if (MathF.Abs(rear) > 0.01f)
            AddSplit(list, "Bip01 Pelvis", new Vector3(0f, -0.55f, -0.35f), 2.5f, rear * 0.15f, 0.72f, RearDir, new Vector3(0.54f, 0.95f, 1.15f));

        // 7. Rear / Seat Width: subtle back-lateral glute rounding behind the hands (paired with Pelvis.X bone scaling)
        float rw = Get(BodyZone.RearWidth) * s;
        if (MathF.Abs(rw) > 0.01f)
        {
            float push = rw * 0.06f;
            AddSplit(list, "Bip01 Pelvis", new Vector3(0.35f, -0.50f, -0.65f), 1.45f, push, 0.35f, RearLeftDir, new Vector3(0.80f, 0.90f, 0.85f), shiftCenter: false);
            AddSplit(list, "Bip01 Pelvis", new Vector3(-0.35f, -0.50f, -0.65f), 1.45f, push, 0.35f, RearRightDir, new Vector3(0.80f, 0.90f, 0.85f), shiftCenter: false);
        }

        // 8. Neck (smooth all-round thickening around the neck column)
        float nk = Get(BodyZone.Neck) * s;
        if (MathF.Abs(nk) > 0.01f)
        {
            float zOff = female ? -0.25f : -0.15f;
            AddSplit(list, "Bip01 Neck", new Vector3(0f, 0.25f, zOff), 1.85f, nk * 0.055f, 0.55f, Vector3.Zero, new Vector3(1.15f, 0.88f, 1.05f));
        }

        // 9. Double Chin: sits below the chin & above the lower neck, puffing softly downward and forward without touching the nose, lips, or lower throat
        float dc = Get(BodyZone.DoubleChin) * s;
        if (MathF.Abs(dc) > 0.01f)
        {
            float dcY = female ? -0.50f : -0.37f;
            float dcZ = female ? -0.13f : 0.24f;
            AddSplit(list, "Bip01 Head", new Vector3(0f, dcY, dcZ), 0.96f, dc * 0.048f, 0.22f, DoubleChinDir, new Vector3(0.88f, 0.56f, 0.96f), shiftCenter: false);
        }

        // 10. Jaw / Cheeks: centers sit deep inside the skull with a fixed center and broad radius so cheeks puff smoothly across both cheek apples and jowls instead of spiking
        float jaw = Get(BodyZone.JawCheeks) * s;
        if (MathF.Abs(jaw) > 0.01f)
        {
            float cheekY = female ? -0.06f : 0.06f;
            float cheekZ = female ? 0.06f : 0.44f;
            float push = jaw * 0.056f;
            AddSplit(list, "Bip01 Head", new Vector3(0.06f, cheekY, cheekZ), 1.18f, push, 0.22f, CheekLeftDir, new Vector3(0.95f, 0.72f, 0.68f), shiftCenter: false);
            AddSplit(list, "Bip01 Head", new Vector3(-0.06f, cheekY, cheekZ), 1.18f, push, 0.22f, CheekRightDir, new Vector3(0.95f, 0.72f, 0.68f), shiftCenter: false);
        }

        return [.. list];
    }

    /// <summary>
    /// Applies lateral torso/pelvis width and all-round limb thickness directly to <paramref name="shape"/>'s per-bone scales in-place.
    /// Kenshi's skinning scales vertices in model axes per bone without inheriting scale to child bones, so scaling thighs never affects
    /// hanging hands/fingertips and widening the torso or rear never pulls on forearms, upper arms, or sleeves; missing limbs (size 0) stay 0.
    /// </summary>
    public void ApplyBoneScales(SkeletonRig rig, BodyShapeData shape, bool female)
    {
        if (!HasBoneScaling) return;

        float s = ScalePct * 0.01f;
        var boneSize = shape.BoneSize;
        var posSize = shape.PositionalSize;

        void MulBone(string name, float mx, float my, float mz)
        {
            if (rig.Handle(name) is not { } h || h < 0 || h >= boneSize.Length) return;
            var cur = boneSize[h];
            boneSize[h] = new Vector3(cur.X * mx, cur.Y * my, cur.Z * mz);
        }

        void MulPos(string name, float mx, float my, float mz)
        {
            if (rig.Handle(name) is not { } h || h < 0 || h >= posSize.Length) return;
            var cur = posSize[h];
            posSize[h] = new Vector3(cur.X * mx, cur.Y * my, cur.Z * mz);
        }

        // Midsection Width: widens sides of the stomach/midsection. Female waist vertices split weight across Spine/Spine1/Spine2 so blend gently.
        float midW = Get(BodyZone.MidWidth) * s;
        if (MathF.Abs(midW) > 0.01f)
        {
            if (female)
            {
                MulBone("Bip01 Spine1", BoneFactor(midW, 0.028f), 1f, 1f);
                MulBone("Bip01 Spine", BoneFactor(midW, 0.020f), 1f, 1f);
                MulBone("Bip01 Spine2", BoneFactor(midW, 0.010f), 1f, 1f);
            }
            else
            {
                MulBone("Bip01 Spine1", BoneFactor(midW, 0.024f), 1f, 1f);
                MulBone("Bip01 Spine", BoneFactor(midW, 0.016f), 1f, 1f);
            }
        }

        // Upper Torso Width: widens upper torso / ribcage sides and keeps upper arms aligned outside the armpit
        float upW = Get(BodyZone.UpperWidth) * s;
        if (MathF.Abs(upW) > 0.01f)
        {
            MulBone("Bip01 Spine2", BoneFactor(upW, 0.016f), 1f, 1f);
            MulBone("Bip01 L Clavicle", BoneFactor(upW, 0.014f), 1f, 1f);
            MulBone("Bip01 R Clavicle", BoneFactor(upW, 0.014f), 1f, 1f);
            float armOut = BoneFactor(upW, upW > 0f ? 0.015f : 0.008f);
            MulPos("Bip01 L UpperArm", armOut, 1f, 1f);
            MulPos("Bip01 R UpperArm", armOut, 1f, 1f);
        }

        // Waist / Hips: lower waist and hip sides
        float hips = Get(BodyZone.Hips) * s;
        if (MathF.Abs(hips) > 0.01f)
        {
            MulBone("Bip01 Spine", BoneFactor(hips, 0.024f), 1f, 1f);
            MulBone("Bip01 Pelvis", BoneFactor(hips, 0.014f), 1f, 1f);
        }

        // Rear / Seat Width: widens pelvis/seat sides (combined with subtle back-lateral glute bulge in BuildBulges)
        float rearW = Get(BodyZone.RearWidth) * s;
        if (MathF.Abs(rearW) > 0.01f)
        {
            MulBone("Bip01 Pelvis", BoneFactor(rearW, 0.024f), 1f, 1f);
            MulBone("Bip01 Spine", BoneFactor(rearW, 0.008f), 1f, 1f);
        }

        // Thighs: pure bone X/Z scaling so hanging hands and fingertips are 100% untouched
        float th = Get(BodyZone.Thighs) * s;
        if (MathF.Abs(th) > 0.01f)
        {
            float m = BoneFactor(th, 0.028f);
            MulBone("Bip01 L Thigh", m, 1f, m);
            MulBone("Bip01 R Thigh", m, 1f, m);
        }

        // Calves
        float ca = Get(BodyZone.Calves) * s;
        if (MathF.Abs(ca) > 0.01f)
        {
            float m = BoneFactor(ca, 0.026f);
            MulBone("Bip01 L Calf", m, 1f, m);
            MulBone("Bip01 R Calf", m, 1f, m);
        }

        // Upper Arms: zero ribcage bleed
        float ua = Get(BodyZone.UpperArms) * s;
        if (MathF.Abs(ua) > 0.01f)
        {
            float m = BoneFactor(ua, 0.026f);
            MulBone("Bip01 L UpperArm", m, 1f, m);
            MulBone("Bip01 R UpperArm", m, 1f, m);
        }

        // Forearms: zero pelvis/waist bleed
        float fa = Get(BodyZone.Forearms) * s;
        if (MathF.Abs(fa) > 0.01f)
        {
            float m = BoneFactor(fa, 0.026f);
            MulBone("Bip01 L Forearm", m, 1f, m);
            MulBone("Bip01 R Forearm", m, 1f, m);
        }

        // Hands & Feet: zero thigh bleed; Foot Y kept at 1 so ground offset stays exact
        float hf = Get(BodyZone.HandsFeet) * s;
        if (MathF.Abs(hf) > 0.01f)
        {
            float m = BoneFactor(hf, 0.020f);
            MulBone("Bip01 L Hand", m, m, m);
            MulBone("Bip01 R Hand", m, m, m);
            MulBone("Bip01 L Foot", m, 1f, m);
            MulBone("Bip01 R Foot", m, 1f, m);
            MulBone("Bip01 L Toe0", m, m, m);
            MulBone("Bip01 R Toe0", m, m, m);
        }
    }

    static float BoneFactor(float value, float perUnit) => MathF.Max(0.25f, 1f + value * perUnit);

    static void AddSplit(
        List<LookBulge> list, string bone, Vector3 offset, float radius, float totalPush,
        float perPassCap, Vector3 dir, Vector3 stretch, bool shiftCenter = true)
    {
        // Keep every pass strictly below OgreMeshBulge.MaxPushShare (0.45 * shortestReach), accounting for up to 24% radius shrink
        // across split passes, so sliders stay strictly monotonic with zero clamped plateaus or jumps.
        float minStretch = MathF.Min(stretch.X, MathF.Min(stretch.Y, stretch.Z));
        float shrinkFloor = shiftCenter ? 0.76f : 1.0f;
        float safeCap = MathF.Min(perPassCap, 0.44f * radius * shrinkFloor * minStretch);

        float abs = MathF.Abs(totalPush);
        if (abs <= safeCap)
        {
            list.Add(new(bone, offset, radius, totalPush) { Direction = dir, Stretch = stretch });
            return;
        }
        int passes = Math.Clamp((int)MathF.Ceiling(abs / safeCap), 2, 12);
        float each = totalPush / passes;
        for (int i = 0; i < passes; i++)
        {
            float shift = shiftCenter ? i * 0.14f : 0f;
            var off = dir == Vector3.Zero || !shiftCenter ? offset : offset + dir * shift;
            float rad = shiftCenter ? radius * (1f - MathF.Min(0.24f, i * 0.03f)) : radius;
            list.Add(new(bone, off, rad, each) { Direction = dir, Stretch = stretch });
        }
    }
}
