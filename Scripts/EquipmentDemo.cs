using Godot;
using System;
using System.Linq;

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
        foreach (var kind in Enum.GetValues<StoneKind>())
        {
            for (int i = 0; i < 3; i++)
            {
                int level = i == 0 ? (kind is StoneKind.Ruby or StoneKind.Diamond ? 100 : 10 + (int)kind * 10) :
                    i == 1 && kind == StoneKind.Ruby ? 100 : 1;
                int prestige = i == 0 && kind == StoneKind.Ruby ? 10 :
                    i == 0 && kind == StoneKind.Diamond ? 100 : i == 1 && kind == StoneKind.Ruby ? 1000 : 0;
                int experience = level == StoneProgression.MaxLevel ? 0 : StoneProgression.RequiredExperience(level) - 10;
                inventory.TryGrantStone(new EquipmentStone(EquipmentCatalog.StableId($"demo:stone:{kind}:{i}"), kind,
                    level, prestige, experience));
            }
            var creditSample = new EquipmentStone(EquipmentCatalog.StableId($"demo:stone:credits:{kind}"), kind);
            inventory.TryGrantStone(creditSample);
            inventory.TrySellStone(creditSample.Id);
        }
        void Attach(EquipmentSlot slot, StoneKind kind, int socket)
        {
            var equipment = inventory.At(slot);
            var stone = inventory.Stones.FirstOrDefault(stone => stone.Kind == kind && inventory.AttachmentOf(stone.Id) == null);
            if (equipment != null && stone != null) inventory.TrySocketStone(equipment.Id, socket, stone.Id);
        }
        Attach(EquipmentSlot.MainWeapon, StoneKind.Ruby, 0);
        Attach(EquipmentSlot.MainWeapon, StoneKind.Sapphire, 1);
        Attach(EquipmentSlot.MainWeapon, StoneKind.Quartz, 2);
        Attach(EquipmentSlot.OffHand, StoneKind.Diamond, 0);
        Attach(EquipmentSlot.LeftFoot, StoneKind.Amber, 0);
        Attach(EquipmentSlot.Chest, StoneKind.Topaz, 0);
        return inventory;
    }

    public override void _Ready()
    {
        var view = new EquipmentInventoryView
        {
            CustomMinimumSize = new Vector2(960, 540),
            DemoInventory = CreateSampleInventory(),
            Offer = new EquipmentItem(EquipmentCatalog.StableId("demo:shop"), EquipmentKind.Weapon, EquipmentRarity.Common),
            StoneOffer = new EquipmentStone(EquipmentCatalog.StableId("demo:stone:shop"), StoneKind.Emerald)
        };
        view.Closed += () => GetTree().ChangeSceneToFile("res://Scenes/MainMenu.tscn");
        AddChild(view);
    }
}
