using System.Reflection;
using HarmonyLib;
using Meitou.Data.Characters;
using Meitou.Modding;

namespace BodySliders;

/// <summary>
/// Harmony postfix on <c>CharacterRigs.Shape</c> that applies Body Sliders' bone-based limb thickness and lateral torso/pelvis width
/// directly to each character's <see cref="BodyShapeData"/>. Because Kenshi's skinning scales per-bone without inheriting scale to child bones,
/// thighs never bleed into hanging hands/fingertips and torso/rear width never pulls on forearms, upper arms, or sleeves. Pure and thread-safe
/// (reads only the character's look record, so editor previews, portraits, world characters, and multiplayer clients stay in exact sync).
/// </summary>
internal static class BoneShapePatches
{
    public static void Register(ModContext context)
    {
        try
        {
            var shape = typeof(CharacterRigs).GetMethod(
                "Shape",
                BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public,
                binder: null,
                types: [typeof(CharacterAppearance), typeof(SkeletonRig), typeof(BodyBuild?)],
                modifiers: null);
            if (shape is null || shape.ReturnType != typeof(BodyShapeData))
            {
                context.LogError("Body Sliders: CharacterRigs.Shape not found; bone-based width and limb scaling inactive.");
                return;
            }

            var postfix = typeof(BoneShapePatches).GetMethod(nameof(ShapePostfix), BindingFlags.Static | BindingFlags.NonPublic);
            context.Harmony.Patch(shape, postfix: new HarmonyMethod(postfix));
            context.Log("Body Sliders: bone shape patch active.");
        }
        catch (Exception ex)
        {
            context.LogError($"Body Sliders: failed to patch CharacterRigs.Shape: {ex.GetType().Name}: {ex.Message}");
        }
    }

    static void ShapePostfix(CharacterAppearance c, SkeletonRig rig, ref BodyShapeData? __result)
    {
        if (__result is null || c.Animal is not null) return;

        var record = MuscleOverride.LookRecordOf(c);
        if (!BodyEditorHooks.HasAnyProfileKeys(record)) return;

        if (BodyEditorHooks.ReadFromLook(record) is not { HasBoneScaling: true } profile) return;

        profile.ApplyBoneScales(rig, __result, c.Female);
    }
}
