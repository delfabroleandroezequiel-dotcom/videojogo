using Godot;
using Metroidvania.Shared;

namespace Metroidvania.Items;

public enum ItemType
{
	Ability,
	Ring,
	Quest,
	Lore,
	HealUpgrade,
	Key,
	// Used up from the quick slots or the inventory (see Player.UseConsumable); what it does comes
	// from its fields below (e.g. ImbueElement for the resins).
	Consumable,
	// A sword the player holds (see PlayerInventory.ApplySword): its attributes below are what it does.
	Weapon
}

[GlobalClass]
public partial class Item : Resource
{
	[Export] public string Id = "";
	[Export] public string ItemName = "";
	[Export(PropertyHint.MultilineText)] public string Description = "";
	[Export] public ItemType Type = ItemType.Lore;
	// Shown in item slots (shop). Optional — slots fall back to the item's initial without it.
	[Export] public Texture2D Icon;
	// Stackable items are held as a count instead of a one-time "collected" flag — e.g. small keys
	// that get used up by the lock they open (see SaveManager.GetItemCount/ConsumeItem).
	[Export] public bool Stackable;

	[Export] public string AbilityId = "";

	[Export] public int HealthBonus;
	[Export] public int StaminaBonus;
	[Export] public int AttackBonus;
	[Export] public int DefenseBonus;

	// Consumable resins: coats the sword in this element for ImbueDuration seconds (Normal = not a resin).
	[Export] public DamageElement ImbueElement = DamageElement.Normal;
	[Export] public float ImbueDuration = 60f;

	// Consumable that is never used up: blowing it calls Alathea to the nearest PuntoAlathea of a
	// boss arena (the hunting horn). Held as a count of 1 so it lives in the quick bar.
	[Export] public bool CallsAlly;

	// Consumable that makes the screen sway for MareoDuracion seconds (the trance mushroom), with an
	// optional thought line from the player (localization keys, one picked in turn).
	[Export] public float MareoDuracion;
	[Export] public string[] MareoPensamientos = { };

	// Consumable that heals over time (the life stone, after Dark Souls II's lifegems): restores
	// CuraFraccion of max health, spread evenly over CuraDuracion seconds. Another one restarts it.
	[Export(PropertyHint.Range, "0,1")] public float CuraFraccion;
	[Export] public float CuraDuracion = 5f;

	// Consumable that speeds up stamina recovery (the stamina herb): regen is multiplied by
	// ResistenciaMultiplicador for ResistenciaDuracion seconds. Another one restarts the timer.
	[Export] public float ResistenciaMultiplicador = 1f;
	[Export] public float ResistenciaDuracion = 60f;

	// Weapons: the most a single hit can deal (0 = no limit, the player's own AttackPower) and whether
	// its hits wear down an enemy's poise.
	[Export] public int WeaponDamageCap;
	[Export] public bool WeaponBreaksPoise = true;
}
