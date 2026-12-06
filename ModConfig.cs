using System.ComponentModel;
using Terraria.ModLoader.Config;

// I'll sort out client configs later. I may need to sync some client settings in ModPlayer.

namespace MeleeDashing;

public enum BounceStyle : int
{
	Evasive,
	Invasive,
	EvasiveAim,
	InvasiveAim,
	FreeMovement,
	HitStop,
}

public class ServerConfig : ModConfig
{
	public override ConfigScope Mode => ConfigScope.ServerSide;
	public static ServerConfig Instance;

	[Header("MainSettings")]

	[DefaultValue(true)]
	public bool Dash = true;

	[DefaultValue(true)]
	public bool Knockback = true;

	[Header("ExtraSettings")]

	[DefaultValue(false)]
	public bool DashTools = false;

	[DefaultValue(true)]
	public bool ImmunityFrames = true;

	[DefaultValue(true)]
	public bool InvasiveAirCombat = true;

	[DefaultValue(BounceStyle.Evasive)]
	public BounceStyle BounceStyle;

	[DefaultValue(BounceStyle.InvasiveAim)]
	public BounceStyle AirBounceStyle;

	[Header("OverpoweredSettings")]

	[DefaultValue(false)]
	public bool StrongerDash = false;

	[DefaultValue(false)]
	public bool StrongerKnockback = false;
}

public static class Config
{
	public static ServerConfig Server => ServerConfig.Instance;
}
