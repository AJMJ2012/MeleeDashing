using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;
using static MeleeDashing.MeleeCommon;

namespace MeleeDashing;

public class MeleeKnockback_Item : GlobalItem
{
	internal PlayerVectors playerKnockbackVectors;
	internal TargetVectors targetKnockbackVectors;

	public override bool InstancePerEntity => true;

	public override void ModifyHitNPC(Item item, Player player, NPC target, ref NPC.HitModifiers modifiers)
		=> PreHit(item, player, target);

	public override void ModifyHitPvp(Item item, Player player, Player target, ref Player.HurtModifiers modifiers)
		=> PreHit(item, player, target);
	public override void OnHitNPC(Item item, Player player, NPC target, NPC.HitInfo hit, int damageDone)
		=> OnHit(item, player, target);
	public override void OnHitPvp(Item item, Player player, Player target, Player.HurtInfo hurtInfo)
		=> OnHit(item, player, target);

	public void PreHit(Item item, Player player, Entity target)
	{
		// Get these before item effects are applied
		targetKnockbackVectors = GetTargetVectors(item, player, target);
		playerKnockbackVectors = GetPlayerVectors(item, player);
	}

	public void OnHit(Item item, Player player, Entity target)
	{
		if (!Config.Server.Knockback) return;
		if (!MeleeKnockbackCheck(item)) return;
		if (target is NPC n && n.active && n.life > 0 || target is Player p && p.active && !p.DeadOrGhost) ApplyKnockback(item, player, target);
	}

/*
	// Old Calculation
	public Vector2 CalculateKnockback(Item item, Player player, Vector2 direction)
	{
		Vector2 coefficient = Vector2.Max(Vector2.Zero, new Vector2(player.runAcceleration, player.gravity));
		float time = Math.Max(0f, CombinedHooks.TotalAnimationTime(item.useAnimation, player, item));
		return direction * new Vector2(
			((time + 2) * coefficient.X) - coefficient.X,			// This is wrong but I can't figure it out.
			(((time / 2f) + 1.5f) * coefficient.Y) - coefficient.Y	// This is actually right but only if thrusting from zero [May be an alternate to: `(0.5 * c * t * t) / t`]
		);
	}
*/

	internal Vector2 CalculateKnockback(Item item, Player player, Vector2 direction)
	{
		// I can't get the X coefficient quite right...
		Vector2 coefficient = Vector2.Max(Vector2.Zero, new Vector2((player.runAcceleration + (player.runSlowdown / 2f)) * player.moveSpeed, player.gravity));
		float time = Math.Max(0f, CombinedHooks.TotalAnimationTime(item.useAnimation, player, item)) + 1;
		return -direction * (0.5f * coefficient * time * time) / time;
	}
	internal void ApplyKnockback(Item item, Player player, Entity target)
	{
		MeleeKnockback_Player knockbackPlayer = player.GetModPlayer<MeleeKnockback_Player>();
		PlayerVectors pv = playerKnockbackVectors;
		TargetVectors tv = targetKnockbackVectors;
		//if (!dashPlayer.doneKnockback)
		{
			float time = Math.Max(0f, CombinedHooks.TotalAnimationTime(item.useAnimation, player, item)) + 1;
			// Invasive air combat
			if (Config.Server.InvasiveAirCombat && !IsOnGround(player) && ((target is NPC && ((target as NPC).noGravity || (target as NPC).noTileCollide || ((target as NPC).type == NPCID.TargetDummy && !IsOnGround(target, true))) && (target as NPC).aiStyle != NPCAIStyleID.Worm && (target as NPC).aiStyle != NPCAIStyleID.WallOfFleshEye && (target as NPC).aiStyle != NPCAIStyleID.WallOfFleshMouth) || (target is Player && !IsOnGround(target))))
			{
				Vector2 knockBack = CalculateKnockback(item, player, pv.aimVector);
				knockBack.Y = CalculateKnockback(item, player, Vector2.One).Y;
				switch (Config.Server.AirBounceStyle)
				{
					case BounceStyle.Evasive:
					case BounceStyle.Invasive:
						knockBack.X = CalculateKnockback(item, player, tv.hitVector).X;
						break;
					case BounceStyle.EvasiveAim:
					case BounceStyle.InvasiveAim:
						// Default
						break;
					case BounceStyle.FreeMovement:
						knockBack.X = -CalculateKnockback(item, player, pv.keyDirection).X;
						break;
					case BounceStyle.HitStop:
						knockBack.X = 0f;
						break;
				}
				switch (Config.Server.AirBounceStyle)
				{
					case BounceStyle.Invasive:
					case BounceStyle.InvasiveAim:
						knockBack.X *= -1f;
						break;
				}
				if (Config.Server.StrongerKnockback) knockBack *= 1.5f;

				player.velocity.X = knockBack.X; // Move into the target
				player.velocity.Y = -Math.Abs(knockBack.Y); // Bounce on the target
				knockbackPlayer.doneKnockback = true;
				// Climb to the top of the target
				if (player.Bottom.Y > target.Top.Y)
				{
					player.velocity.Y -= (float)Math.Sqrt(2f * (player.Bottom.Y - target.Top.Y) * player.gravity / time);
				}
			}
			// Evasive combat
			else
			{
				Vector2 knockBack = CalculateKnockback(item, player, tv.hitVector);
				if (pv.aimDirection.Y > 0 && !IsOnGround(player))
				{
					knockBack.Y = CalculateKnockback(item, player, Vector2.One).Y;
					switch (Config.Server.BounceStyle)
					{
						case BounceStyle.Evasive:
						case BounceStyle.Invasive:
							// Default
							break;
						case BounceStyle.EvasiveAim:
						case BounceStyle.InvasiveAim:
							knockBack.X = CalculateKnockback(item, player, pv.aimVector).X;
							break;
						case BounceStyle.FreeMovement:
							knockBack.X = -CalculateKnockback(item, player, pv.keyDirection).X;
							break;
						case BounceStyle.HitStop:
							knockBack.X = 0f;
							break;
					}
					switch (Config.Server.BounceStyle)
					{
						case BounceStyle.Invasive:
						case BounceStyle.InvasiveAim:
							knockBack.X *= -1f;
							break;
					}
				}
				if (Config.Server.StrongerKnockback) knockBack *= 1.5f;

				if (tv.hitVector.X != player.direction)
				{

					// Move slightly away from target dummies when close to them
					if (pv.moveDirection.X == 0 && IsOnGround(player) && target is NPC && (target as NPC).type == NPCID.TargetDummy)
					{
						if (player.Center.Distance(target.Center) < player.width + target.width)
						{
							player.velocity.X = knockBack.X;
							knockbackPlayer.doneKnockback = true;
						}
					}
					// Move away from targets
					else if (pv.moveDirection.X == 0 || pv.moveDirection.X != tv.moveDirection.X)
					{
						player.velocity.X = knockBack.X;
						knockbackPlayer.doneKnockback = true;
					}
					// Move slightly away from targets moving away from you
					else if (pv.moveDirection.X != 0 && pv.moveDirection.X == tv.moveDirection.X)
					{
						player.velocity.X = (Math.Min(Math.Abs(pv.moveVelocity.X), Math.Abs(tv.moveVelocity.X)) - Math.Abs(knockBack.X)) * -Math.Sign(knockBack.X);
						knockbackPlayer.doneKnockback = true;
					}
				}

				if (!IsOnGround(player))
				{
					// Bounce away from below the target
					if (tv.hitDirection.Y < 0)
					{
						player.velocity.Y += knockBack.Y - (float)Math.Sqrt(2.0 * player.gravity);
						knockbackPlayer.doneKnockback = true;
					}
					// Bounce on the target
					else if (pv.aimDirection.Y > 0)
					{
						player.velocity.Y = knockBack.Y;
						knockbackPlayer.doneKnockback = true;
						// Climb out of the target
						if (player.Bottom.Y > target.Top.Y)
						{
							player.velocity.Y -= (float)Math.Sqrt(2f * (player.Bottom.Y - target.Top.Y) * player.gravity / time);
						}
					}
				}
			}
		}
	}
}

internal class MeleeKnockback_Projectile : GlobalProjectile
{
	internal IEntitySource source;
	public override bool InstancePerEntity => true;

	public override void OnSpawn(Projectile projectile, IEntitySource source)
	{
		this.source = source;
	}

	public override void ModifyHitNPC(Projectile projectile, NPC target, ref NPC.HitModifiers modifiers)
		=> PreHit(projectile, target);
	public override void ModifyHitPlayer(Projectile projectile, Player target, ref Player.HurtModifiers modifiers)
		=> PreHit(projectile, target);
	public override void OnHitNPC(Projectile projectile, NPC target, NPC.HitInfo hit, int damageDone)
		=> OnHit(projectile, target);
	public override void OnHitPlayer(Projectile projectile, Player target, Player.HurtInfo info)
		=> OnHit(projectile, target);

	public void PreHit(Projectile projectile, Entity target)
	{
		// Get these before item effects are applied
		if (source is not EntitySource_ItemUse) return;
		Item item = (source as EntitySource_ItemUse).Item;
		item.TryGetGlobalItem<MeleeKnockback_Item>(out var meleeKnockback_Item);
		Player player = Main.player[projectile.owner];
		meleeKnockback_Item.targetKnockbackVectors = GetTargetVectors(item, player, target);
		meleeKnockback_Item.playerKnockbackVectors = GetPlayerVectors(item, player);
	}

	public void OnHit(Projectile projectile, Entity target)
	{
		if (source is not EntitySource_ItemUse) return;
		if (!Config.Server.Knockback) return;
		Item item = (source as EntitySource_ItemUse).Item;
		Player player = Main.player[projectile.owner];
		if (!MeleeKnockbackCheck(item)) return;
		if (!MeleeRangeCheck(item, player, target)) return;
		item.TryGetGlobalItem<MeleeKnockback_Item>(out var meleeKnockback_Item);
		if (target is NPC n && n.active && n.life > 0 || target is Player p && p.active && !p.DeadOrGhost) meleeKnockback_Item?.ApplyKnockback(item, player, target);
	}
}

public class MeleeKnockback_Player : ModPlayer
{
	internal bool doneKnockback;

	public override void ResetEffects()
	{
		if (Player.itemAnimation <= 1)
		{
			doneKnockback = false;
		}
	}
}