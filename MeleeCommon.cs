using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.GameInput;
using Terraria.ID;
using Terraria.ModLoader;

namespace MeleeDashing;

public static class MeleeCommon
{
	internal const float sq2 = 1.4142135623730950488016887242097f;

	internal struct PlayerVectors
	{
		internal Vector2 aimDistance = Vector2.Zero;
		internal Vector2 aimVector = Vector2.Zero;
		internal Vector2 aimDirection = Vector2.Zero;
		internal Vector2 moveVelocity = Vector2.Zero;
		internal Vector2 moveDirection = Vector2.Zero;
		internal Vector2 moveVector = Vector2.Zero;
		internal Vector2 keyDirection = Vector2.Zero;
		public PlayerVectors() { }
	}

	internal struct TargetVectors
	{
		internal Vector2 hitDistance = Vector2.Zero;
		internal Vector2 hitDirection = Vector2.Zero;
		internal Vector2 hitVector = Vector2.Zero;
		internal Vector2 moveVelocity = Vector2.Zero;
		internal Vector2 moveDirection = Vector2.Zero;
		internal Vector2 moveVector = Vector2.Zero;
		public TargetVectors() { }
	}

	internal static PlayerVectors GetPlayerVectors(Item item, Player player)
	{
		PlayerVectors v = new PlayerVectors();
		Vector2 aimPosition = LockOnHelper.AimedTarget?.position ?? Main.MouseWorld;
		v.aimDistance = aimPosition - player.Center;
		v.aimVector = v.aimDistance.SafeNormalize(Vector2.Zero);
		v.aimDirection = new Vector2(Math.Sign(v.aimVector.X), Math.Sign(v.aimVector.Y));
		v.moveVelocity = player.velocity;
		v.moveVector = v.moveVelocity.SafeNormalize(Vector2.Zero);
		v.moveDirection = new Vector2(Math.Sign(v.moveVelocity.X), Math.Sign(v.moveVelocity.Y));
		v.keyDirection = new Vector2(
			(player.controlRight ? 1f : 0f) - (player.controlLeft ? 1f : 0f),
			(player.controlDown ? 1f : 0f) - (player.controlUp || player.controlJump ? 1f : 0f)
		);
		v.aimVector = Vector2.Clamp(v.aimVector * sq2, -Vector2.One, Vector2.One);
		return v;
	}

	internal static TargetVectors GetTargetVectors(Item item, Player player, Entity target)
	{
		TargetVectors v = new TargetVectors();
		v.hitDistance = target.Center - player.Center;
		v.hitVector = v.hitDistance.SafeNormalize(Vector2.Zero);
		v.hitDirection = new Vector2(Math.Sign(v.hitVector.X), Math.Sign(v.hitVector.Y));
		v.moveVelocity = target.velocity;
		v.moveVector = v.moveVelocity.SafeNormalize(Vector2.Zero);
		v.moveDirection = new Vector2(Math.Sign(v.moveVector.X), Math.Sign(v.moveVector.Y));
		return v;
	}

	internal static bool MeleeCheck(Item item)
	{
		Projectile projectile = new Projectile();
		projectile.SetDefaults(item.shoot);

		bool sword = (item.useStyle == ItemUseStyleID.Swing && (!item.noMelee || projectile.aiStyle == ProjAIStyleID.NightsEdge || projectile.aiStyle == ProjAIStyleID.TrueNightsEdge));
		bool shortSword = ((item.useStyle == ItemUseStyleID.Thrust || item.useStyle == ItemUseStyleID.Rapier) && !item.noMelee) || projectile.aiStyle == ProjAIStyleID.ShortSword;
		bool spear = projectile.aiStyle == ProjAIStyleID.Spear; // No Knockback
		bool flail = projectile.aiStyle == ProjAIStyleID.Flail || projectile.aiStyle == ProjAIStyleID.Flairon || projectile.aiStyle == ProjAIStyleID.Harpoon; // No Thrust
		bool other = item.CountsAsClass(DamageClass.Melee) && projectile.aiStyle == ProjAIStyleID.HeldProjectile || projectile.aiStyle == ProjAIStyleID.Drill; // No Thrust

		return (sword || shortSword || spear || flail || other) && item.damage > 0;
	}

	internal static bool MeleeImmunityCheck(Item item)
	{
		return item.damage > 0;
	}

	internal static bool MeleeKnockbackCheck(Item item)
	{
		Projectile projectile = new Projectile();
		projectile.SetDefaults(item.shoot);

		bool sword = (item.useStyle == ItemUseStyleID.Swing && (!item.noMelee || projectile.aiStyle == ProjAIStyleID.NightsEdge || projectile.aiStyle == ProjAIStyleID.TrueNightsEdge));
		bool shortSword = ((item.useStyle == ItemUseStyleID.Thrust || item.useStyle == ItemUseStyleID.Rapier) && !item.noMelee) || projectile.aiStyle == ProjAIStyleID.ShortSword;
		bool flail = projectile.aiStyle == ProjAIStyleID.Flail || projectile.aiStyle == ProjAIStyleID.Flairon || projectile.aiStyle == ProjAIStyleID.Harpoon;
		bool other = item.CountsAsClass(DamageClass.Melee) && projectile.aiStyle == ProjAIStyleID.HeldProjectile || projectile.aiStyle == ProjAIStyleID.Drill;

		return (sword || shortSword || flail || other) && item.damage > 0;
	}

	internal static bool MeleeThrustCheck(Item item)
	{
		Projectile projectile = new Projectile();
		projectile.SetDefaults(item.shoot);

		bool sword = (item.useStyle == ItemUseStyleID.Swing && (!item.noMelee || projectile.aiStyle == ProjAIStyleID.NightsEdge || projectile.aiStyle == ProjAIStyleID.TrueNightsEdge));
		bool shortSword = ((item.useStyle == ItemUseStyleID.Thrust || item.useStyle == ItemUseStyleID.Rapier) && !item.noMelee) || projectile.aiStyle == ProjAIStyleID.ShortSword;
		bool spear = projectile.aiStyle == ProjAIStyleID.Spear;

		return (sword || shortSword || spear) && item.damage > 0;
	}

	internal static bool MeleeRangeCheck(Item item, Player player, Entity target)
	{
		Vector2 direction = (player.Center - target.Center).SafeNormalize(Vector2.Zero);
		Vector2 targetPosition;
		Vector2 playerPosition;
		// TODO: Use trigernomotry
		if (direction.Y < -0.333)
		{
			if (direction.X < -0.333)
			{
				targetPosition = target.TopLeft;
				playerPosition = player.BottomRight;

			}
			else if (direction.X > 0.333)
			{
				targetPosition = target.TopRight;
				playerPosition = player.BottomLeft;
			}
			else
			{
				targetPosition = target.Top;
				playerPosition = player.Bottom;
			}
		}
		else if (direction.Y > 0.333)
		{
			if (direction.X < -0.333)
			{
				targetPosition = target.BottomLeft;
				playerPosition = player.TopRight;
			}
			else if (direction.X > 0.333)
			{
				targetPosition = target.BottomRight;
				playerPosition = player.TopLeft;
			}
			else
			{
				targetPosition = target.Bottom;
				playerPosition = player.Top;
			}
		}
		else
		{
			if (direction.X < -0.333)
			{
				targetPosition = target.Left;
				playerPosition = player.Right;
			}
			else if (direction.X > 0.333)
			{
				targetPosition = target.Right;
				playerPosition = player.Left;
			}
			else
			{
				targetPosition = target.Center;
				playerPosition = player.Center;
			}
		}
		return playerPosition.Distance(targetPosition) < (item.width + item.height) * item.scale;
	}

	internal static bool IsOnGround(Entity entity, bool solidOnly = false)
	{
		return Collision.SolidCollision(entity.position + new Vector2(0f, 2f), entity.width, entity.height, !solidOnly) && entity.velocity.Y == 0;
	}
}