using Godot;
using System;

public partial class EquipmentDemo : CenterContainer
{
    public static EquipmentInventory CreateSampleInventory()
    {
        var inventory = new EquipmentInventory();
        foreach (var kind in Enum.GetValues<EquipmentKind>())
            foreach (var rarity in Enum.GetValues<EquipmentRarity>())
            {
                int level = rarity == EquipmentRarity.Transcendent ? EquipmentProgression.MaxLevel : 1 + (int)rarity * 10;
                int experience = level == EquipmentProgression.MaxLevel ? 0 : EquipmentProgression.RequiredExperience(level) - 10;
                var item = new EquipmentItem(EquipmentCatalog.StableId($"demo:{kind}:{rarity}"), kind, rarity,
                    Level: level, Experience: experience);
                inventory.TryGrant(item);
                if ((int)kind == (int)rarity)
                {
                    var slot = kind switch
                    {
                        EquipmentKind.Weapon => EquipmentSlot.MainWeapon,
                        EquipmentKind.Shield => EquipmentSlot.OffHand,
                        _ => (EquipmentSlot)kind
                    };
                    inventory.TryEquip(item.Id, slot);
                }
            }
        return inventory;
    }

    public override void _Ready()
    {
        var view = new EquipmentInventoryView
        {
            CustomMinimumSize = new Vector2(960, 540),
            DemoInventory = CreateSampleInventory(),
            Offer = new EquipmentItem(EquipmentCatalog.StableId("demo:shop"), EquipmentKind.Weapon, EquipmentRarity.Common)
        };
        view.Closed += () => GetTree().ChangeSceneToFile("res://Scenes/MainMenu.tscn");
        AddChild(view);
    }
}
