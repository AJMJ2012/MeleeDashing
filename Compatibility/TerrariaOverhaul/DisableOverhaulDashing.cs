using System;
using System.Reflection;
using Terraria;
using Terraria.ModLoader;
using TerrariaOverhaul.Common.Melee;

namespace MeleeDashing.Compatibility.TerrariaOverhaul;

[JITWhenModsEnabled("TerrariaOverhaul")]
internal class DisableOverhaulDashing : ModSystem
{
    static readonly MethodInfo ItemMeleeSwingVelocity_UseAnimation_Method = typeof(ItemMeleeSwingVelocity).GetMethod("UseAnimation", BindingFlags.Public | BindingFlags.Instance);
    static readonly MethodInfo ItemMeleeAirCombat_OnHitNPC_Method = typeof(ItemMeleeAirCombat).GetMethod("OnHitNPC", BindingFlags.Public | BindingFlags.Instance);

    public override void Load()
    {
        if (!ModLoader.HasMod("TerrariaOverhaul")) return;
        MonoModHooks.Add(ItemMeleeSwingVelocity_UseAnimation_Method, void (Action<object, Item, Player> orig, object self, Item item, Player player) => { });
        MonoModHooks.Add(ItemMeleeAirCombat_OnHitNPC_Method, void (Action<object, Item, Player, NPC, NPC.HitInfo, int> orig, object self, Item item, Player player, NPC target, NPC.HitInfo hit, int damageDone) => { });
    }
}