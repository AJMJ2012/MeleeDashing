using System;
using System.Reflection;
using DALib.Checks;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ModLoader;
using static MeleeDashing.MeleeCommon;

namespace MeleeDashing;

public class MeleeDash_Item : GlobalItem
{

	internal int stepEffectTime = 0;
	public override bool InstancePerEntity => true;

	public override void UseStyle(Item item, Player player, Rectangle heldItemFrame)
	{
		if (!MeleeThrustCheck(item)) return;
		if (!Config.Server.Dash) return;
		if (item.IsTool() && !Config.Server.DashTools) return;
		if (player.itemAnimation == player.itemAnimationMax)
		{
			stepEffectTime = Math.Max(player.hermesStepSound.IntendedCooldown, CombinedHooks.TotalAnimationTime(item.useAnimation, player, item) / 4);
			return;
		}
		ApplyDash(item, player);
		ApplyEffect(item, player);
		ApplySlowdown(item, player);
	}

	internal Vector2 CalculateDash(Item item, Player player, Vector2 direction)
	{
		Vector2 coefficient = Vector2.Max(Vector2.Zero, new Vector2(player.runSlowdown * player.moveSpeed, player.gravity));
		float time = Math.Max(0f, CombinedHooks.TotalAnimationTime(item.useAnimation, player, item)) + 1;
		return direction * (0.5f * coefficient * time * time) / time;
	}

	internal void ApplyDash(Item item, Player player)
	{
		MeleeDash_Player dashPlayer = player.GetModPlayer<MeleeDash_Player>();
		MeleeKnockback_Player knockbackPlayer = player.GetModPlayer<MeleeKnockback_Player>();
		float minSpeed = ((player.maxRunSpeed) * player.moveSpeed);
		if (!knockbackPlayer.doneKnockback && !dashPlayer.triedDash && !dashPlayer.doneDash)
		{
			PlayerVectors pv = GetPlayerVectors(item, player);

			Vector2 dash = CalculateDash(item, player, pv.aimVector);
			if (pv.aimVector.Y > 0.99)
			{
				dash.Y = CalculateDash(item, player, pv.aimDirection).Y;
			}
			if (player.direction != pv.aimDirection.X)
			{
				dash.X = CalculateDash(item, player, Vector2.One * player.direction).X;
			}
			if (Config.Server.StrongerDash) dash *= 1.5f;

			//if (Math.Abs(dash.X) > minSpeed / 2f)
			{
				dashPlayer.triedDash = true;
				if (pv.moveDirection.X != 0 && pv.moveDirection.X == player.direction)
				{
					if (Math.Abs(player.velocity.X) < minSpeed)
					{
						// Instantly accelerate the player to maximum base move speed
						player.velocity.X = minSpeed * Math.Sign(player.velocity.X);
					}
					player.velocity.X += dash.X;
					dashPlayer.doneDash = true;
					dashPlayer.dashAmount = dash.X;
				}

				if (!IsOnGround(player) && pv.aimDirection.Y > 0 && player.velocity.Y < dash.Y) // Only dash downwards when aiming downwards
				{
					player.velocity.Y += dash.Y;
					dashPlayer.doneDash = true;
				}
			}
		}
	}

	internal void ApplyEffect(Item item, Player player)
	{
		MeleeDash_Player dashPlayer = player.GetModPlayer<MeleeDash_Player>();
		MeleeKnockback_Player knockbackPlayer = player.GetModPlayer<MeleeKnockback_Player>();
		// Add the hermes boot effect when starting the dash
		float minSpeed = (player.maxRunSpeed * player.moveSpeed) / 2f;
		if (dashPlayer.doneDash && !knockbackPlayer.doneKnockback)
		{
			if (Math.Abs(dashPlayer.dashAmount) >= minSpeed / 2f && stepEffectTime-- > 0)
			{
				player.GetType().GetMethod("SpawnFastRunParticles", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(player, null);
			}
		}
	}

	internal void ApplySlowdown(Item item, Player player)
	{
		MeleeDash_Player dashPlayer = player.GetModPlayer<MeleeDash_Player>();
		MeleeKnockback_Player knockbackPlayer = player.GetModPlayer<MeleeKnockback_Player>();
		// Slow down after dash to compensate for the speed boost
		float minSpeed = (player.maxRunSpeed * player.moveSpeed) / 2f;
		if (dashPlayer.doneDash && !knockbackPlayer.doneKnockback)
		{
			if (Math.Abs(player.velocity.X) > 0) player.velocity.X -= Math.Abs(dashPlayer.dashAmount) / player.itemAnimationMax * Math.Sign(player.velocity.X);
		}
	}
}

public class MeleeDash_Player : ModPlayer
{
	internal bool doneDash;
	internal bool triedDash;
	internal float dashAmount;

	public override void ResetEffects()
	{
		if (Player.itemAnimation <= 1)
		{
			doneDash = false;
			triedDash = false;
			dashAmount = 0f;
		}
	}
}