using System;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;
using static MeleeDashing.MeleeCommon;

namespace MeleeDashing;

// This handles better than Overhaul's immunity frames as it sets it directly on the player, making it multiplayer friendly.

internal class MeleeImmunityFrames_Item : GlobalItem
{
	public override void OnHitNPC(Item item, Player player, NPC target, NPC.HitInfo hit, int damageDone)
	{
		if (!Config.Server.ImmunityFrames) return;
		if (!MeleeImmunityCheck(item)) return;
		uint immunityTime = (uint)Math.Max(120, player.itemAnimationMax);
		var modPlayer = player.GetModPlayer<MeleeImmunityFrames_Player>();
		if (player.whoAmI == Main.myPlayer && damageDone > 0)
			modPlayer.npcImmunity[target.whoAmI] = Main.GameUpdateCount + immunityTime + 1;
	}
}

internal class MeleeImmunityFrames_Projectile : GlobalProjectile
{
	internal IEntitySource source;
	internal uint immunityTime = 0;

	public override bool InstancePerEntity => true;

	public override void OnSpawn(Projectile projectile, IEntitySource source)
	{
		this.source = source;
		immunityTime = 0;
		if (source is EntitySource_ItemUse)
		{
			immunityTime = (uint)Math.Max(120, (source as EntitySource_ItemUse).Player.itemAnimationMax);
		}
	}

	public override void OnHitNPC(Projectile projectile, NPC target, NPC.HitInfo hit, int damageDone)
	{
		if (source is not EntitySource_ItemUse) return;
		if (!Config.Server.ImmunityFrames) return;
		Item item = (source as EntitySource_ItemUse).Item;
		Player player = Main.player[projectile.owner];
		if (!MeleeImmunityCheck(item)) return;
		if (projectile.aiStyle != ProjAIStyleID.Spear)
		{
			if (!MeleeRangeCheck(item, player, target)) return;
		}
		if (immunityTime == 0) return;
		var modPlayer = player.GetModPlayer<MeleeImmunityFrames_Player>();
		if (player.whoAmI == Main.myPlayer && damageDone > 0)
			modPlayer.npcImmunity[target.whoAmI] = Main.GameUpdateCount + immunityTime + 1;
	}
}

internal class MeleeImmunityFrames_Player : ModPlayer
{
	internal uint[] npcImmunity = new uint[Main.npc.Length];

	public override bool CanBeHitByNPC(NPC npc, ref int cooldownSlot)
	{
		if (Player.whoAmI == Main.myPlayer && Main.GameUpdateCount <= npcImmunity[npc.whoAmI]) { return false; }
		return base.CanBeHitByNPC(npc, ref cooldownSlot);
	}
}