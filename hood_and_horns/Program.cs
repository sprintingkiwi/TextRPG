using System;
using System.Linq;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using TextRPG;
using System.Threading;
using System.ComponentModel;



#region Utilities
public static class Utils
{
    public static void Tale(string text, bool stop = true, bool progressive = true)
    {
        if (progressive)
            foreach (char c in text)
            {
                Console.Write(c);
                Thread.Sleep(3);
            }
        else
            Console.Write(text);

        if (stop) { WaitInput(); }
        else { Console.Write("\n"); }
    }

    public static string WaitInput()
    {
        return Console.ReadLine();
    }

    public static int ProcessChoice(string[] choices, string prompt = "")
    {
        int InvalidInput()
        {
            Tale("Invalid input...", stop: false);
            return Utils.ProcessChoice(choices);
        }

        string choiceOutput = "";
        for (int i = 0; i < choices.Length; i++)
        {
            choiceOutput += (i + 1).ToString() + ": " + choices[i] + "\n"; // PS: Choices start from 1
        }

        if (prompt != "") { prompt = "\n" + prompt; }
        Console.Write(prompt + "\n");
        Console.WriteLine(choiceOutput);
        string answer = WaitInput();
        int parsedAnswer;
        if (int.TryParse(answer, out parsedAnswer))
        {
            parsedAnswer -= 1; // Choices start from 1
            if (parsedAnswer < 0 || parsedAnswer >= choices.Length)
            {
                return InvalidInput();
            }
            else
            {
                return parsedAnswer;
            }
        }
        else
        {
            return InvalidInput();
        }
    }
}
#endregion


////////////////////////////////////////////////
// CREATE CUSTOM CLASSES
////////////////////////////////////////////////
#region MyCharacters
public class MyCharacter : Character
{
    public MyCharacter()
    {
        MaxHP.SetBaseValue(200);
        Attack.SetBaseValue(10);
        Defense.SetBaseValue(10);
        Speed.SetBaseValue(10);
        MaxManaPoints.SetBaseValue(2);
        Name = "Kros";
    }

    public override string Name { get; set; }
    protected int manaPoints = 1;
    public Stat MaxManaPoints { get; } = new Stat("Mana");
    public int CurrentManaPoints
    {
        get { return manaPoints; }
        set
        {
            manaPoints = value;
            if (manaPoints > MaxManaPoints.Value)
                manaPoints = MaxManaPoints.Value;
        }
    }

    protected List<Spell> spellbook = new List<Spell>(); // Known spells
    public List<Spell> Spellbook { get => spellbook; }

    public virtual Spell.ElementType ElementWeakness => Spell.ElementType.None;
    public virtual Spell.ElementType ElementResistance => Spell.ElementType.None;
    public override string LogAction(string actionName)
    {
        return "You " + actionName;
    }

    protected override string[] GetBattleActions()
    {
        List<string> availableActions = new List<string>
        {
                "Attack",
                "Cast Spell",
                "Drink Potion",
                "Change Weapon"
        };

        return availableActions.ToArray();
    }

    public override void ChooseBattleAction(Character opponent) // Get player choice on fight
    {
        // Ask the player to choose among available actions
        ExecuteBattleAction(Utils.ProcessChoice(GetBattleActions(), "Choose your action:"), opponent);
    }
    public void ShowStatus()
    {
        Utils.Tale(Name + " - HP: " + CurrentHP.ToString());
        string status = "Your name is " + Name + "\nHP: " + CurrentHP.ToString() + "\nMana Points: " + manaPoints.ToString() + "\nCurrent Equipment:";
        foreach (EquipSlot slot in equipment.Keys)
            status += "\n" + slot.ToString() + " => " + equipment[slot].ToString() + equipment[slot].PrintHealth;
        Utils.Tale(status);

        switch (Utils.ProcessChoice(new string[]
        {
            "Change Equipment",
            "Back"
        }))
        {
            case 0: ChangeEquipment(); ShowStatus(); break;
            case 1: break;
        }
    }

    public virtual void LearnSpell(Spell spell, bool silent = false)
    {
        spellbook.Add(spell);
    }


    protected override void ExecuteBattleAction(int actionID, Character opponent)
    {
        base.ExecuteBattleAction(actionID, opponent);

        switch (GetBattleActions()[actionID])
        {
            case "Attack":
                new WeaponAttack().Effect(this, opponent);
                break;
            case "Change Weapon":
                if (GetEquipmentFromInventory(EquipSlot.Weapon).Count > 0)
                {
                    Equipment e = ChooseItemFromList(GetEquipmentFromInventory(EquipSlot.Weapon));
                    EquipFromInventory(e);
                    Utils.Tale("Equipped " + e.Name);
                }
                else
                    Utils.Tale("You don't have any weapon in your inventory.");
                break;
            case "Cast Spell":
                ChooseSpell(opponent);
                break;
            case "Drink Potion":
                DrinkPotion();
                break;
            default:
                break;
        }
    }

    void ChooseSpell(Character target)
    {
        Utils.Tale("Bind the spell to its name:\n", stop: false);
        string spellName = Utils.WaitInput();

        // Check if spell is in spellbook
        Spell spell = null;
        foreach (Spell s in spellbook)
            if (s.Name == spellName) { spell = s; break; }
        if (spell == null)
        {
            Utils.Tale("You fail to cast the spell...");
            return;
        }

        //Check mana
        if (spell.ManaCost > manaPoints)
        {
            Utils.Tale(spell.Name + " spell casting failed: not enough mana");
            return;
        }
        else
            manaPoints -= spell.ManaCost;

        spell.Effect(this, target);
    }

    void DrinkPotion()
    {
        List<Potion> potions = GetItemsFromInventory<Potion>();
        if (potions.Count >= 1)
        {
            string[] choices = potions.ConvertAll(x => x.Name).ToArray();
            int choice = Utils.ProcessChoice(choices);
            Consumable chosenConsumable = potions[choice];
            base.UseConsumable(chosenConsumable);
            RemoveFromInventory(chosenConsumable);
        }
        else
            Utils.Tale("There are no Potions in your inventory...");
    }

    public override void TakeDamage(int damage, string description = "")
    {
        base.TakeDamage(damage, description);
        Utils.Tale(LogAction("receive") + " " + damage.ToString() + " points of " + description + "damage");
    }

    public override void UseConsumable(Consumable consumable)
    {
        base.UseConsumable(consumable);
        Utils.Tale(LogAction("drink") + " " + consumable.Name);
    }

    public override bool AddToInventory(Item item)
    {
        bool added = base.AddToInventory(item);
        if (added)
            Utils.Tale(item.Name + " added to the inventory.");
        else
        {
            Utils.Tale("You cannot take " + item.Name + ": inventory is full.");
            switch (Utils.ProcessChoice
                    (new string[] { "YES", "NO" },
                    "Drop an item to free space?"))
            {
                case 0:
                    {
                        bool dropped = AskDropItem();
                        if (dropped) { return AddToInventory(item); }
                        break;
                    }

                case 1: break;
            }
        }

        return added;
    }

    public override bool EquipFromInventory(Equipment newEquip)
    {
        bool equipped = base.EquipFromInventory(newEquip);
        if (!equipped)
            Utils.Tale("Cannot equip " + newEquip.Name + ": not in Inventory");
        return equipped;
    }

    bool AskDropItem()
    {
        List<string> choices = InventoryNames;
        choices.Add("Back");
        int choice = Utils.ProcessChoice(choices.ToArray(),
            "Which item do you want to drop?");
        if (choice != choices.Count - 1)
        {
            Item droppingItem = inventory[choice];
            RemoveFromInventory(droppingItem);
            Utils.Tale("Dropped " + droppingItem.Name);
            return true;
        }
        else return false;
    }

    // Process choices to change equipped items
    protected void ChangeEquipment()
    {
        if (EquippableSlots.Length < 1)
        {
            Utils.Tale("You have no equippable items in your inventory.");
            return;
        }

        int chosenSlot = Utils.ProcessChoice(EquippableSlotsNames.ToArray());
        List<Equipment> equipsToChoose = GetEquipmentFromInventory(EquippableSlots[chosenSlot]);
        int chosenEquip = Utils.ProcessChoice(equipsToChoose.ConvertAll(x => x.Name).ToArray());
        EquipFromInventory(equipsToChoose[chosenEquip]);
    }

    ItemType ChooseItemFromList<ItemType>(List<ItemType> availableItems) where ItemType : Item
    {
        int choice = Utils.ProcessChoice(availableItems.ConvertAll(x => x.Name).ToArray());
        return availableItems[choice];
    }

    // Find equipment and ask what to do
    public virtual void PickUpEquip(Equipment newEquip)
    {
        foreach (Equipment equip in AllEquipment)
            if (equip.Name == newEquip.Name)
            {
                // equip.Repair();
                Utils.Tale("Replaced " + newEquip.Name + " with a new one.");

                if (equipment.ContainsValue(equip))
                    return; // In this case, there's no need to ask to equip it
            }
        if (equipment.ContainsKey(newEquip.RequiredSlot))
        {
            switch (Utils.ProcessChoice
                (new string[] { "YES", "NO" },
                "Replace " + equipment[newEquip.RequiredSlot] + " with " + newEquip.Name + "?"))
            {
                case 0:
                    AddToInventory(equipment[newEquip.RequiredSlot]);
                    Equip(newEquip);
                    break;
                case 1: break;
            }
        }
        else
        {
            switch (Utils.ProcessChoice
                (new string[] { "YES", "NO" },
                "Equip the " + newEquip.Name + "?"))
            {
                case 0: Equip(newEquip); break;
                case 1: AddToInventory(newEquip); break;
            }
        }
    }


    [System.Serializable]
    public class MySaveData : SaveData
    {
        public int CurrentMana { get; set; }
        public List<Skill.SaveData> Spellbook { get; set; }

    }
    public override SaveData GetSaveData()
    {
        SaveData saveData = base.GetSaveData();
        return new MySaveData
        {
            // Get generic character informations
            Stats = saveData.Stats,
            CurrentHP = saveData.CurrentHP,
            Equipment = saveData.Equipment,
            Inventory = saveData.Inventory,

            // Adding game-specific character informations
            Spellbook = Spellbook.ConvertAll(x => x.GetSaveData()),
            CurrentMana = CurrentManaPoints
        };
    }

}

public abstract class Enemy : MyCharacter
{
    public Enemy(Dictionary<EquipSlot, Equipment> equip = null, List<Spell> spellbook = null) : base()
    {
        if (equip != null)
            foreach (KeyValuePair<EquipSlot, Equipment> e in equip)
                Equip(e.Value);
        //else
        //    equipment[EquipSlot.Weapon] = NaturalWeapon;

        if (spellbook != null)
            this.spellbook = spellbook;
    }

    public override string LogAction(string actionName)
    {
        return Name + " " + actionName + "s";
    }

    protected override string[] GetBattleActions()
    {
        return new string[] { "Attack" };
    }

    public override void ChooseBattleAction(Character enemy)
    {
        // Now a simple random strategy
        Random rnd = new Random();
        string[] actions = GetBattleActions();
        ExecuteBattleAction(rnd.Next(0, actions.Length), enemy);
    }

    //public override bool UseShield()
    //{
    //    Random rnd = new Random();
    //    if (rnd.Next(0, 99) < 80)
    //    {
    //        Utils.Tale(Name + " protects himself with a shield.");
    //        return true;
    //    }                
    //    else return false;
    //}

    //protected override void ChooseSpell(Character target)
    //{
    //    throw new NotImplementedException();
    //}

    //protected override void DrinkPotion()
    //{
    //    throw new NotImplementedException();
    //}
}

public class Goblin : Enemy
{

    public override string Name => "Goblin";
    public override Spell.ElementType ElementWeakness => Spell.ElementType.Fire;
    public override Spell.ElementType ElementResistance => Spell.ElementType.Earth;

    public Goblin(Dictionary<EquipSlot, Equipment> equip, List<Spell> spellbook = null) : base(equip, spellbook)
    {
        MaxHP.SetBaseValue(50);
        Attack.SetBaseValue(5);
        Defense.SetBaseValue(5);
        Speed.SetBaseValue(15);
    }
}

public class GoblinShaman : Goblin
{
    public override string Name => "Goblin Shaman";
    public override Spell.ElementType ElementWeakness => Spell.ElementType.None;

    public GoblinShaman(List<Spell> spellbook, Dictionary<EquipSlot, Equipment> equip = null) : base(equip, spellbook)
    {
        MaxHP.SetBaseValue(60);
        Speed.SetBaseValue(15);
    }
}

public class Soldier : Enemy
{
    public override string Name => "Soldier";
    public override Spell.ElementType ElementWeakness => Spell.ElementType.Fire;
    public override Spell.ElementType ElementResistance => Spell.ElementType.Earth;

    public Soldier(Dictionary<EquipSlot, Equipment> equip, List<Spell> spellbook = null) : base(equip, spellbook)
    {
        MaxHP.SetBaseValue(50);
        Attack.SetBaseValue(10);
        Defense.SetBaseValue(7);
        Speed.SetBaseValue(10);
    }
}

public class Wolf : Enemy
{
    public override string Name => "Wolf";
    public override Spell.ElementType ElementWeakness => Spell.ElementType.Fire;
    public override Spell.ElementType ElementResistance => Spell.ElementType.Air;

    public Wolf()
    {
        MaxHP.SetBaseValue(60);
        Attack.SetBaseValue(30);
        Defense.SetBaseValue(25);
        Speed.SetBaseValue(15);
        NaturalWeapon = new NaturalWeapon(rndRange: 25, precision: 80);
    }
}

public class GiantWasp : Enemy
{
    public override string Name => "Giant Wasp";
    public override Spell.ElementType ElementWeakness => Spell.ElementType.Fire;
    public override Spell.ElementType ElementResistance => Spell.ElementType.Earth;

    public GiantWasp()
    {
        MaxHP.SetBaseValue(50);
        Attack.SetBaseValue(40);
        Defense.SetBaseValue(10);
        Speed.SetBaseValue(20);
        NaturalWeapon = new NaturalWeapon(rndRange: 15, precision: 66);
    }
}
#endregion

#region MyActions
public class WeaponAttack : Skill
{

    public override string Name => "Weapon Attack";

    public override void Effect(Character user, Character target)
    {
        Weapon weapon = user.ActiveWeapon;
        string attackLog = user.LogAction("attack") + " " + target.Name;
        if (!(weapon is NaturalWeapon)) { attackLog += " with " + weapon.Name; }
        Utils.Tale(attackLog);

        // Random rolls
        Random rnd = new Random();
        int hitRoll = rnd.Next(1, 100);
        bool hit = hitRoll >= 100 - weapon.Precision + target.Speed.Value;
        bool critical = hitRoll >= (100 - weapon.Critical);

        if (hit)
        {
            // Damage calculations
            int attackValue = rnd.Next(user.Attack.Value - weapon.RndRange, user.Attack.Value + weapon.RndRange + 1);
            if (!critical) { attackValue -= target.Defense.Value; }
            Weapon.DamageType targetWeakness = Weapon.DamageType.None;
            if (target.ActiveWeapon is MyWeapon) { targetWeakness = ((MyWeapon)target.ActiveWeapon).Weakness; }
            int damage = PhysicalDamage(attackValue, weapon.DmgType, targetWeakness);
            if (critical) { damage *= 3; Utils.Tale("CRITICAL HIT!"); } // Apply critical bonus

            // Events call
            target.OnGetHit(damage);
            weapon.OnHit(user, target);
            bool useOutcome = weapon.Use(user);
            if (useOutcome) { Utils.Tale(Name + " is broken."); }

        }
        else { Utils.Tale("The attack misses..."); }
    }

    public static int PhysicalDamage(int atkDamage, Weapon.DamageType userType, Weapon.DamageType targetWeakness)
    {
        bool weaponAdvantage = targetWeakness == userType;
        //bool useShield = false;            
        if (weaponAdvantage)
        {
            Utils.Tale("Weapon Advantage!"); // Alert for weapon advantage
            atkDamage = (int)(atkDamage * 1.5f); // Apply weapon weakness

            // Ask to use the shield if target has a shield
            //if (target.equipment.ContainsKey(EquipSlot.Shield))
            //    useShield = target.UseShield();
            //if (useShield)
            //    target.equipment[EquipSlot.Shield].WearOut();
            //else
            //    atkDamage = (int)(atkDamage * 1.5f); // Apply weapon weakness
        }
        return atkDamage;
    }
}

public abstract class Spell : Skill
{
    public enum ElementType { Earth, Water, Fire, Air, None }
    public abstract int Damage { get; }
    public abstract ElementType Element { get; }
    public virtual int ManaCost => 1;

    public override void Effect(Character user, Character target)
    {
        // Cast spell
        MyCharacter myTarget = (MyCharacter)target;
        Utils.Tale(user.LogAction("cast") + " the spell: " + Name);
        int damage = MagicDamage(Damage, Element, myTarget.ElementWeakness, myTarget.ElementResistance);
        target.TakeDamage(damage);
        //base.Effect(user, target);
    }

    public static int MagicDamage(int spellDamage, Spell.ElementType damageElement, Spell.ElementType targetWeakness, Spell.ElementType targetResistance)
    {
        if (targetWeakness == damageElement) // Apply element weakness
        {
            spellDamage *= 2;
            Utils.Tale("Element Weakness!");
        }
        else if (targetResistance == damageElement)
        {
            spellDamage /= 2;
            Utils.Tale("Element Resistance!");
        }
        return spellDamage;
    }
}

public class FireBall : Spell
{
    public override string Name => "Fire Ball";
    public override int Damage => 30;
    public override ElementType Element => ElementType.Fire;
}

public class GustOfWind : Spell
{
    public override string Name => "Gust Of Wind";
    public override int Damage => 30;
    public override ElementType Element => ElementType.Air;
}

public class WaterSurge : Spell
{
    public override string Name => "Water Surge";
    public override int Damage => 30;
    public override ElementType Element => ElementType.Water;
}

public class Earthquake : Spell
{
    public override string Name => "Earthquake";
    public override int Damage => 30;
    public override ElementType Element => ElementType.Earth;
}
public class Meteor : Spell
{
    public override string Name => "MeT3 0r!";
    public override int Damage => 200;
    public override ElementType Element => ElementType.Fire;
    //public override Action<Character, Character> CustomEffects => (user, target) =>
    //{
    //    Utils.Tale("Custom Effects for user: " + user.Name);
    //    Utils.Tale("Custom Effects for target: " + target.Name);
    //};
}
#endregion

#region MyItems



public interface MyWeapon
{
    Weapon.DamageType Weakness { get; }
}


public abstract class MySword : Sword, MyWeapon
{
    public virtual DamageType Weakness => DamageType.Piercing;
}

public abstract class MySpear : Spear, MyWeapon
{
    DamageType MyWeapon.Weakness => DamageType.Bludgeoning;
}

public abstract class MyHammer : Hammer, MyWeapon
{
    DamageType MyWeapon.Weakness => DamageType.Slashing;
}


public class RustySword : MySword
{
    public override string Name => "Rusty Sword";
    public override int Value => 3;
    public override int Attack => 20;
    public override int Durability => 10;
}

public class SteelSword : MySword
{
    public override string Name => "Steel Sword";
    public override int Value => 10;
    public override int Attack => 25;
    public override int Durability => 20;
}

public class Katana : MySword
{
    public override string Name => "Katana";
    public override int Value => 30;
    public override int Attack => 40;
    public override int Durability => 25;
}

public class Dagger : MySword
{
    public override string Name => "Dagger";
    public override int Value => 5;
    public override int Attack => 10;
    public override int RndRange => 5;
    public override int Precision => 100;
    public override int Weight => 0;
    public override int Durability => 20;
}

public class Claymore : MySword
{
    public override string Name => "Claymore";
    public override int Value => 50;
    public override int Attack => 40;
    public override int Weight => 7;
    public override int Durability => 20;
}

public class ThunderBlade : MySword
{
    public override string Name => "Thunder Blade";
    public override int Value => 350;
    public override int Attack => 30;
    public override int Weight => 2;
    public override int Durability => 10;
    public override Action<Character, Character> CustomEffects => (user, target) =>
    {
        Utils.Tale("A thunder strikes " + target.Name + "!");
        MyCharacter myTarget = (MyCharacter)target;
        target.TakeDamage(
            Spell.MagicDamage(20, Spell.ElementType.Air, myTarget.ElementWeakness, myTarget.ElementResistance),
            "Magic "
            );
    };
}

public class ShortSpear : Spear
{
    public override string Name => "Short Spear";
    public override int Value => 7;
    public override int Attack => 20;
    public override int Durability => 20;
}

public class Club : Hammer
{
    public override string Name => "Club";
    public override int Value => 1;
    public override int Attack => 25;
    public override int Durability => 10;
}

public class MorningStar : Hammer
{
    public override string Name => "Morning Star";
    public override int Value => 40;
    public override int Attack => 35;
    public override int Weight => 3;
    public override int Durability => 20;
}

public abstract class Axe : Weapon, MyWeapon
{
    public override DamageType DmgType => DamageType.Slashing;
    public DamageType Weakness => DamageType.Slashing;
    public override int RndRange => 25;
    public override int Precision => 80;
    public override int Critical => 20;
    public override int Weight => 4;
}

public class HandAxe : Axe
{
    public override string Name => "Hand Axe";
    public override int Value => 5;
    public override int Attack => 25;
    public override int Durability => 20;
}

public abstract class Bow : Weapon, MyWeapon
{
    public override DamageType DmgType => DamageType.Piercing;
    public DamageType Weakness => DamageType.Bludgeoning;
    public override int RndRange => 10;
    public override int Precision => 60;
    public override int Critical => 10;
    public override int Weight => 1;
    public override void OnEquip(Character character)
    {
        base.OnEquip(character);
        character.Defense.SetModifier(-10, this);
        character.Speed.SetModifier(10, this);
    }
}

public class ShortBow : Bow
{
    public override string Name => "Short Bow";
    public override int Value => 20;
    public override int Attack => 40;
    public override int Durability => 10;
}

public class LeatherArmor : BodyArmor
{
    public override string Name => "Leather Armor";
    public override int Value => 5;
    public override int Defense => 5;
    public override int Weight => 1;
}

public abstract class Vest : BodyArmor
{
    public override int Defense => 0;
    public abstract int ManaBonus { get; }
    public override int Weight => 0;
    public override void OnEquip(Character character)
    {
        base.OnEquip(character);
        MyCharacter myChar = (MyCharacter)character;
        myChar.MaxManaPoints.SetModifier(ManaBonus, this);
        myChar.CurrentManaPoints += ManaBonus;
    }
}

public class BlueVest : Vest
{
    public override string Name => "Blue Vest";
    public override int Value => 5;
    public override int ManaBonus => 2;
}

public class WoodenShield : Shield
{
    public override string Name => "Wooden Shield";
    public override int Value => 5;
    public override int Defense => 6;
    public override int Durability => 3;
}

public class IronShield : Shield
{
    public override string Name => "Iron Shield";
    public override int Value => 20;
    //public override int Defense => 15;
    public override int Durability => 6;
}

public class PowerNecklace : Accessory
{
    public override string Name => "Power Necklace";
    public override int Value => 100;

    public override void OnEquip(Character character)
    {
        base.OnEquip(character);
        character.MaxHP.SetModifier(30, this);
        character.Attack.SetModifier(15, this);
    }
}

public class Potion : Consumable
{
    public override string Name => "Potion";
    public override int Value => 30;
    public override int Weight => 0;
    protected override void Effect(Character user)
    {
        user.CurrentHP = user.MaxHP.Value;
        Utils.Tale(user.Name + " HP: " + user.CurrentHP);
    }
}

public class Elixir : Potion
{
    public override string Name => "Elixir";
    public override int Value => 70;
    public override int Weight => 0;
    protected override void Effect(Character user)
    {
        // Here custom elixir effects
    }
}
#endregion

#region Battle
public class Battle
{
    Character Char1 { get; }
    Character Char2 { get; }

    public Battle(Character char1, Character char2)
    {
        Char1 = char1; Char2 = char2;
    }

    public enum BattleOutcome { Continue, Win, Lose }

    public Character SingleFight()
    {
        Character CheckOutcome()
        {
            if (Char1.CurrentHP <= 0) { return Char2; }
            else if (Char2.CurrentHP <= 0) { return Char1; }
            else { return null; }
        }

        // Fight
        Character winner = null;
        bool turn = Char1.Speed.Value >= Char2.Speed.Value;
        while (winner == null)
        {
            if (turn)
            {
                Char1.ChooseBattleAction(Char2);
                winner = CheckOutcome();
            }
            else
            {
                Char2.ChooseBattleAction(Char1);
                winner = CheckOutcome();
            }
            turn = !turn;
        }
        return winner;
    }
}
#endregion

#region Scenes
////////////////////////////////////////////////
// SCENES
////////////////////////////////////////////////
public class Scene
{
    public readonly string title;
    private readonly Func<string> func;

    public Scene(string title, Func<string> func)
    {
        this.title = title;
        this.func = func;
    }

    public string Run()
    {
        return func();
    }
}
#endregion

#region Game
////////////////////////////////////////////////
// GAME
////////////////////////////////////////////////
public abstract class Game
{
    protected bool gameOver = false;
    protected readonly SortedList<string, Scene> scenes = new SortedList<string, Scene>();  // List of all scenes
    protected string currentScene;
    protected List<string> achievements = new List<string>();

    public virtual string SavePath => "SaveGame.json";
    //protected abstract Character Player { get; }
    protected abstract string StartScene { get; }


    [System.Serializable]
    public class SaveData
    {
        public string CurrentScene { get; set; }
        public List<string> Achievements { get; set; }
    }

    public virtual SaveData GetSaveData()
    {
        return new SaveData()
        {
            CurrentScene = currentScene,
            Achievements = achievements
        };
    }

    protected abstract void Save(string fileName);

    protected abstract void Load(string fileName);

    protected void AddScene(Scene scene)
    {
        if (scenes.ContainsKey(scene.title))
            throw new Exception("Cannot add two scenes with the same title");

        scenes.Add(scene.title, scene);
    }

    protected string PlayScene(string title)
    {
        if (scenes.ContainsKey(title))
        {
            //Save(SavePath);
            return scenes[title].Run();
        }
        else
        {
            throw new InvalidOperationException("Scene '" + title + "' not found");
        }
    }
}
#endregion

#region MyGame
////////////////////////////////////////////////
// CREATE GAME
////////////////////////////////////////////////
class MyGame : Game
{
    public MyCharacter myPlayer = new MyCharacter();
    protected MyCharacter Player => myPlayer;
    //protected virtual MyCharacter MyPlayer => (MyCharacter)Player;
    protected override string StartScene => "Intro"; // Should be "Intro" for game to start from the beginning; For debug purposes better change it in the savegame.json file


    [System.Serializable]
    public class SaveGame
    {
        public Game.SaveData GameData { get; set; }
        public MyCharacter.MySaveData PlayerData { get; set; }
    }

    protected override void Save(string fileName)
    {
        string jsonString = JsonSerializer.Serialize(new SaveGame()
        {
            GameData = GetSaveData(),
            PlayerData = (MyCharacter.MySaveData)Player.GetSaveData()
        });
        File.WriteAllText(fileName, jsonString);
    }

    protected override void Load(string fileName)
    {
        // Read save file
        string jsonString = File.ReadAllText(fileName);
        SaveGame saveGame = JsonSerializer.Deserialize<SaveGame>(jsonString);

        // Apply changes
        currentScene = saveGame.GameData.CurrentScene;
        achievements = saveGame.GameData.Achievements;
        Player.CurrentHP = saveGame.PlayerData.CurrentHP;
        Player.CurrentManaPoints = saveGame.PlayerData.CurrentMana;
        for (int i = 0; i < Player.stats.Count(); i++)
        {
            Player.stats[i].SetBaseValue(saveGame.PlayerData.Stats[i].BaseValue);
        }
        foreach (Item.SaveData itemData in saveGame.PlayerData.Inventory)
        {
            Item item = Activator.CreateInstance(Type.GetType(itemData.Type)) as Item;
            item.Uses = itemData.Uses;
            Player.AddToInventory(item);
        }
        foreach (Item.SaveData equipData in saveGame.PlayerData.Equipment)
        {
            Equipment equip = Activator.CreateInstance(Type.GetType(equipData.Type)) as Equipment;
            equip.Uses = equipData.Uses;
            Player.Equip(equip);
        }
        foreach (Skill.SaveData spellData in saveGame.PlayerData.Spellbook)
        {
            Spell spell = Activator.CreateInstance(Type.GetType(spellData.Type)) as Spell;
            myPlayer.LearnSpell(spell);
        }
    }

    public Character Battle(Character opponent, Action<MyCharacter, Character> onPlayerDefeat = null)
    {
        Utils.Tale("Starting battle with " + opponent.Name);
        Battle currentBattle = new Battle(myPlayer, opponent);
        Character winner = currentBattle.SingleFight();

        if (winner != myPlayer)
        {
            if (onPlayerDefeat != null)
                onPlayerDefeat(myPlayer, opponent);
            else
            {
                Utils.Tale("You died.");
                Utils.Tale("Game Over");
                Utils.WaitInput();
                Environment.Exit(0);
            }
        }
        else
        {
            Utils.Tale("YOU WIN");
        }

        Utils.Tale("Battle ended");
        return winner;
    }

    void BattleTest()
    {
        // myPlayer settings
        myPlayer.Equip(new RustySword());
        //myPlayer.Equip(new WoodenShield());
        myPlayer.Equip(new BlueVest());
        myPlayer.LearnSpell(new FireBall());
        //myPlayer.LearnSpell(new Meteor());
        myPlayer.AddToInventory(new Potion());
        myPlayer.AddToInventory(new Potion());
        myPlayer.AddToInventory(new Elixir());
        //myPlayer.AddToInventory(new Potion());
        //myPlayer.AddToInventory(new Potion());
        //myPlayer.AddToInventory(new Potion());
        myPlayer.AddToInventory(new ThunderBlade());

        // Test enemy
        //Enemy testEnemy = new Goblin(new Dictionary<Character.EquipSlot, Equipment>()
        //{
        //    { Character.EquipSlot.Weapon, new ShortSpear() },
        //    { Character.EquipSlot.Shield, new WoodenShield() }
        //});
        Enemy testEnemy = new Wolf();

        //myPlayer.FindEquipment(new WoodenShield());
        //myPlayer.FindEquipment(new Club());

        // Battle
        Character winner = Battle(testEnemy, (player, opponent) =>
        {
            Utils.Tale("YOU LOSE");
        });


        // Restore new myPlayer
        myPlayer = new MyCharacter();
    }

    void Rest()
    {
        // Restore Health
        myPlayer.CurrentHP = myPlayer.MaxHP.Value;

        // Save current scene
        Save(SavePath);

        // Feedback
        Utils.Tale("You have recovered your energy.");
        Utils.Tale("You saved the game.");
    }

    void UpgradeStat()
    {
        Utils.Tale("What do you want to improve?");
        switch (Utils.ProcessChoice(new string[]
            {
                "Attack",
                "Defense",
                "Speed",
                "Stamina",
                "Mana",
            }))
        {
            case 0: myPlayer.Attack.ChangeBaseValue(10); break;
            case 1: myPlayer.Defense.ChangeBaseValue(10); break;
            case 2: myPlayer.Speed.ChangeBaseValue(10); break;
            case 3: myPlayer.MaxHP.ChangeBaseValue(50); break;
            case 4: myPlayer.MaxManaPoints.ChangeBaseValue(1); break;
        }
    }

    void MainMenu()
    {
    StartMenu:
        Utils.Tale("Welcome to this Text Role-Playing Game!");
        switch (Utils.ProcessChoice(new string[]
        {
            "New game",
            "Continue",
            "Credits",
            "Quit",
            "Battle Test"
        }))
        {
            case 0:
                if (File.Exists(SavePath))
                {
                    Utils.Tale("There's already a save file. Do you want to delete it and start a new game?");
                    Utils.Tale("If you say yes, you will lose your past game progress!");
                    switch (Utils.ProcessChoice(new string[]
                    {
                        "YES",
                        "NO"
                    }))
                    {
                        case 0: File.Delete(SavePath); break;
                        case 1: goto StartMenu;
                    }
                }
                Utils.Tale("Starting new game");
                currentScene = StartScene;
                Initialize();
                break;
            case 1:
                if (File.Exists(SavePath))
                {
                    Utils.Tale("Loading saved game");
                    Load(SavePath);
                }
                else
                {
                    Utils.Tale("There's no save file to load");
                    goto StartMenu;
                }
                break;
            case 2:
                Utils.Tale("This game was realized by Sprintingkiwi: https://github.com/sprintingkiwi/TextRPG");
                Utils.Tale("You can use this game library TextRPG.cs to program your own text RPG game");
                goto StartMenu;
            case 3: Environment.Exit(0); break;
            case 4:
                BattleTest();
                goto StartMenu;
        }
    }

    void Initialize()
    {
        ////////////////////////////////////////////////
        // SETUP myPlayer
        ////////////////////////////////////////////////  
        myPlayer.Equip(new RustySword());
        //myPlayer.LearnSpell(new FireBall());
        myPlayer.MaxManaPoints.SetBaseValue(3);
        myPlayer.CurrentManaPoints = 2;
        //myPlayer.LearnSpell(waterSurge);
        //myPlayer.AddToInventory(new Club());
        //myPlayer.AddToInventory(new BlueVest());
        //myPlayer.AddToInventory(new Potion());
        myPlayer.GetItemsFromInventory<Potion>();
        //myPlayer.AddToInventory(new ShortSpear());
        //Console.WriteLine(myPlayer.Attack.Value);
        //Console.WriteLine(myPlayer.stats.Length);
    }

    public virtual void Run()
    {
        MainMenu();
        CreateScenes();

        //////////////////////////////////////////////
        // MAIN LOOP
        //////////////////////////////////////////////
        while (!gameOver)
        {
            currentScene = PlayScene(currentScene);
        }
    }
#endregion


    #region Story
    void CreateScenes()
    {
        ////////////////////////////////////////////////
        // CREATE SCENES
        ////////////////////////////////////////////////

        #region Prologue
        AddScene(new Scene("Intro", () =>
        {
            Utils.Tale("\nPART 1: KROS\n");
            Utils.Tale("PROLOGUE: The hood and the horns\n");

            Utils.Tale("You are walking on a muddy path. After a week of travel, you've finally found a place where you can rest.");
            Utils.Tale("A wooden building stands in front of you. An inn of some sort.");
            Utils.Tale("Your name is...");
            Console.WriteLine("YOU CAN EDIT YOUR NAME. LEAVE BLANK = 'Kros'");
            Player.Name = Console.ReadLine(); Utils.Tale("..." + Player.Name);
            Utils.Tale("A gentle female voice whispers something. A voice you are well used to hear.");
            Utils.Tale("JUNO: There there, " + Player.Name + ", you'll finally eat some food and get some rest. We have the money to rent a room.");
            Utils.Tale("There's no one to be seen where the voice comes from.");
            Utils.Tale("Just a gentle breeze, moving the hood on your head...");

            return "Four Graves Inn";
        }));

        AddScene(new Scene("Four Graves Inn", () =>
        {
            Utils.Tale("You find yourself inside the Four Graves Inn. " +
                "There is a quest board in front of you.");

            switch (Utils.ProcessChoice(new string[]
            {
                "View your status",
                "Rest",
                "Talk with the innkeeper",
                "Read the quest board",
            }))
            {
                case 0: myPlayer.ShowStatus(); break;
                case 1: Rest(); break;
                case 2: return "Innkeeper";
                case 3: return "Quest Board";
            }

            return "Four Graves Inn";
        }));


        AddScene(new Scene("Quest Board", () =>
        {
            Utils.Tale("You look at the Inn's Quest Board:");

            switch (Utils.ProcessChoice(new string[]
            {
                "Back",
                "Rescue a girl",
                "Defeat the dragon"
            }))
            {
                case 0: return "Four Graves Inn";
                case 1: return "Lonely Woman";
                case 2: return "Dragon";
            }

            return "";
        }));


        AddScene(new Scene("Innkeeper", () =>
        {
            Utils.Tale("INNKEEPER: You are a stranger, aren't you?");
            Utils.Tale("You look at the face of a middle-aged man, with great mustaches and a bald head.");
            Utils.Tale("INNKEEPER: Well, if you're searching for a job, there's that woman crying alone on that table. No one's gonna help her and... I honestly couldn't blame them.");
            Utils.Tale("INNKEEPER: It's also written on the quest board");
            switch (Utils.ProcessChoice(new string[]
            {
                "Back",
                "Approach the woman"
            }))
            {
                case 0: return "Four Graves Inn";
                case 1: return "Lonely Woman";
            }

            return "";
        }));


        AddScene(new Scene("Lonely Woman", () =>
        {
            Utils.Tale("You approach a lonely woman with long grey hair, crying face down on a wooden table.");
            Utils.Tale("When she hears your steps she looks at you, showing a worn out face marked with the traces of a past beauty.");
            Utils.Tale("WOMAN: Please save my daughter!");
            Utils.Tale("WOMAN: She suddenly disappeared... But I believe she was kidnapped but some goblin and taken to Cave Terror!");

            switch (Utils.ProcessChoice(new string[]
            {
                "Back",
                "Rescue her daughter",
                "Ask for more informations"
            }))
            {
                case 0: return "Four Graves Inn";
                case 1: return "Cave Terror Intro";
                case 2: break;
            }

            achievements.Add("Careful listener");
            Utils.Tale("WOMAN: You can find Cave Terror North-East from here, right after a very big Oak");
            Utils.Tale("WOMAN: Those goblins are horrible creatures... I don't want to think what they could have done to my daughter!");
            Utils.Tale("WOMAN: PLEASE SAVE HER!");

            switch (Utils.ProcessChoice(new string[]
            {
                "Back",
                "Rescue her daughter"
            }))
            {
                case 0: return "Four Graves Inn";
                case 1: return "Cave Terror Intro";
            }

            return "";
        }));


        AddScene(new Scene("Dragon", () =>
        {
            achievements.Add("Reckless novice");
            Utils.Tale("You are yet too weak for this quest.");
            switch (Utils.ProcessChoice(new string[] { "Back" })) { case 0: return "Quest Board"; }
            return "";
        }));

        AddScene(new Scene("Cave Terror Intro", () =>
        {
            Utils.Tale("You reach Cave Terror after walking for an hour.");
            Utils.Tale("You enter a damp cave. The suddenly cold air and the creepy noise you hear from distance make you feel uneasy.");

            if (achievements.Contains("Spellcaster"))
                return "Cave Terror";

            Utils.Tale("JUNO: Remember Kros, you have half Kuraktai blood boiling in your veins!");
            Utils.Tale("JUNO: Should you find yourself great danger, you can use that spell I taught you. Do you remember its name and how to cast it?");

            switch (Utils.ProcessChoice(new string[]
            {
                "Yes",
                "No"
            }))
            {
                case 0:
                    Utils.Tale("The Fire Ball is a powerfull spell.");
                    break;
                case 1:
                    Utils.Tale("Uhmpf! I knew you weren't paying me attention...");
                    Utils.Tale("It's called: Fire Ball.");
                    break;
            }
            Utils.Tale("It is a powerfull spell, and it's the signature spell of your Kuraktai ancestry.");
            Utils.Tale("Remember, in order to cast a spell, you must bind it to its name, exactly as it is written!");
            Utils.Tale("Fire Ball");
            myPlayer.LearnSpell(new FireBall());
            Utils.Tale("Learned spell: " + "Fire Ball");

            achievements.Add("Spellcaster"); // The myPlayer passed the tutorial
            Save(SavePath); // We can save the game because the myPlayer will be able to go back to the Inn anyway

            return "Cave Terror";
        }));


        AddScene(new Scene("Cave Terror", () =>
        {
            switch (Utils.ProcessChoice(new string[]
            {
                "Go back",
                "Move on"
            }))
            {
                case 0: return "Four Graves Inn";
                case 1: break;
            }

            Utils.Tale("As you move forward, deeper into the cave, you hear the sound of fast steps approaching...");
            Utils.Tale("IT'S A GOBLIN!");
            Utils.Tale("And he's not friendly. The Goblin attacks you!");
            Utils.Tale("JUNO: That Goblin is armed with a club!");
            Utils.Tale("JUNO: With your sword you should have a weapon advantage on him.");

            Battle(new Goblin(new Dictionary<Character.EquipSlot, Equipment>()
            {
                { Character.EquipSlot.Weapon, new Club() }
            }));

            Utils.Tale("Leaving behind the body of the dead Goblin, you move your steps onward...");
            Utils.Tale("The path now splits into two directions.");

            switch (Utils.ProcessChoice(new string[]
            {
                "Go Right",
                "Go Left"
            }))
            {
                case 0:
                    Utils.Tale("A natural hall filled with glowing blue crystals stands out before your eyes.");
                    Utils.Tale("JUNO: Marvelous...");
                    Utils.Tale("In a corner you see an armored skeleton: the remainings of an unlucky warrior who came here long time ago.");
                    Utils.Tale("JUNO: Kros, look");
                    Utils.Tale("Next to the skeleton lie a Spear and a worn out bag.");
                    Utils.Tale("JUNO: the Goblins are probably scared by these glowing crystals and never come here...");
                    Utils.Tale("JUNO: You should take the Spear and look inside the bag, there could be some useful item");
                    Utils.Tale("You approach the skeleton with some disgust and the air begins to smell of mold.");
                    myPlayer.AddToInventory(new ShortSpear());
                    Utils.Tale("Inside the bag you find two Potions!");
                    Utils.Tale("JUNO: Great! A Potion can be a life saver.");
                    myPlayer.AddToInventory(new Potion());
                    myPlayer.AddToInventory(new Potion());
                    break;
                case 1:
                    Utils.Tale("You walk down a narrow corridor. Many raw Clubs are piled up agains the walls.");
                    Utils.Tale("Also, a worn out chest lies in corner, filled with spider webs.");
                    Utils.Tale("JUNO: You should take one of those Clubs, it could be useful against certain foes.");
                    myPlayer.AddToInventory(new Club());
                    Utils.Tale("JUNO: ...And let's check that chest. This seems to be the Goblins armory and that might be their treasure vault.");
                    Utils.Tale("You cut the spider webs with your sword and open the chest: there is a Potion inside!");
                    Utils.Tale("JUNO: Great! A Potion can be a life saver.");
                    myPlayer.AddToInventory(new Potion());
                    break;
            }

            Utils.Tale("GAAAAAAAAAAAAAAAA!");
            Utils.Tale("Suddenly you hear a scream. The voice of a young woman...");
            Utils.Tale("JUNO: It's the kindapped girl! We must move forward.");
            Utils.Tale("You move into a larger room. There's wooden cage: it's opened, and inside you see a scared mud-covered girl, crying as loud as she can.");
            Utils.Tale("Before her, another Goblin. As soon as you get closer, the Goblin smells you and turns to you with an angry grin on his face.");
            Utils.Tale("JUNO: Watch out Kros! This Goblin is equipped with a Spear...");
            Utils.Tale("JUNO: You should change your weapon as soon as the battle starts, or you will suffer a weapon disadvantage!");

            Battle(new Goblin(new Dictionary<Character.EquipSlot, Equipment>()
            {
                { Character.EquipSlot.Weapon, new ShortSpear() }
            }));

            Utils.Tale("After the defeated Goblin exhales his last breath, you hurry to free the poor girl.");
            Utils.Tale("YOU: It's alright girl, your mother sent me here to rescue you.");
            Utils.Tale("The trembling girl stands still, confused, but also looking with a spark of curiosity that figure...");
            Utils.Tale("... Of a man with a hood and a long cloak, shrouded in the darkness of the cave.");
            Utils.Tale("JUNO: Hush, little jewel, you are safe now...");
            Utils.Tale("The girl slowly tries to wipe away the tears with the back of his hands.");
            Utils.Tale("GIRL: Who are you? Where did this voice came from?");
            Utils.Tale("JUNO: You can't see me now, I am an air elemental.");
            Utils.Tale("And saying so, a gentle breeze moves the girl's hair.");
            Utils.Tale("GIRL: Air elemental?");
            Utils.Tale("YOU: We must hurry out of this place. Can you walk on your feet?");
            Utils.Tale("GIRL: Yes...");
            Utils.Tale("JUNO: Let's move. We don't know how many Goblins could still be nearby...");

            Utils.Tale("As the three of you approach the much coveted exit of the cave, you suddenly feel an unsettling presence.");
            Utils.Tale("You turn back and see two red eyes glowing in that darkenss you were about to leave behind...");
            Utils.Tale("JUNO: A Wolf!");
            Utils.Tale("JUNO: This Wolf is a fearsome opponent... You might not be able to defeat him with the weapons strenght alone!");
            Utils.Tale("JUNO: This could be the very good moment to try out that Fire Ball spell, don't you think?");
            if (myPlayer.CurrentManaPoints < 2)
            {
                Utils.Tale("JUNO: I see you already consumed your mana, the magical energy that enables you to cast spells.");
                Utils.Tale("JUNO: For this time I will gift you with a bit of my energy...");
                myPlayer.CurrentManaPoints = 2;
                Utils.Tale("JUNO: ...But remember, I won't always be able to do this!");
            }

            Battle(new Wolf());

            achievements.Add("Hero");
            return "After Cave Terror";
        }));

        AddScene(new Scene("After Cave Terror", () =>
        {
            Utils.Tale("JUNO: Kros! Watch out!");
            Utils.Tale("The giant black Wolf jumps towards you with every remnant of its strenght.");
            Utils.Tale("YOU: Fire... Ball!");
            Utils.Tale("The little scared girl stands amazed while a burst of flames flashes out of your hands.");
            Utils.Tale("A burning sphere engulfs the Wolf mid air, crushing the beast against the cave wall.");
            Utils.Tale("Its lifeless body now lying on the ground...");
            Utils.Tale("For a brief moment, no one talks. Only silence, and the smell of roasted meat and burnt fur.");
            Utils.Tale("JUNO: Well done, Kros.");
            Save(SavePath);
            Utils.Tale("---");
            Utils.Tale("The party then heads out of the cave, walking down the path that leads to the Four Graves Inn.");
            Utils.Tale("After nearly an hour of walk, the inn could now be seen in the distance.");
            Utils.Tale("GIRL: My house is on the road, there, near that little wheat field...");
            Utils.Tale("As you approach an old wooden house, the girl recognizes a woman that was praying on her kneel, right after a tombstone.");
            Utils.Tale("Her long black dress moved by a strong wind coming from the hills.");
            Utils.Tale("GIRL: Mother!");
            Utils.Tale("As soon as they see each others, they run to meet and hug.");
            Utils.Tale("WOMAN: Lea!");
            Utils.Tale("GIRL: Mother! I was so scared!");
            Utils.Tale("Says the girl, crying.");
            Utils.Tale("WOMAN: I knew you were still alive. I prayed all the day on the tomb of you father. He protected you...");
            Utils.Tale("Then the girl turns towards you.");
            Utils.Tale("LEA: And this man saved me. He fought all the Goblins that were keeping me captive.");
            Utils.Tale("WOMAN (Looking at you): I don't know how to thank you... We don't have much but we will gladly share our food with you, and you could stay under our roof as long as you need.");
            Utils.Tale("A smile of joy makes its way on your face. You are not used to such kindness.");
            Utils.Tale("JUNO: Kros.");
            Utils.Tale("YOU: I know. We cannot stay.");
            Utils.Tale("As you think of something to answer, a strong gust of wind pulls your hood down,");
            Utils.Tale("revealing two blood-red horns emerging from your black hair, and the unusually dark olive skin of your face");
            Utils.Tale("At this sight, the woman withdraws, pulling her daughter to her arms.");
            Utils.Tale("WOMAN: A monster!");
            Utils.Tale("Their eyes now trembling with fear...");
            Utils.Tale("WOMAN: Please, stay away from us!");
            Utils.Tale("Then the two hurry in the house, barring the door from the inside.");
            Utils.Tale("JUNO: Let's go,");
            Utils.Tale("JUNO: Kros");

            //Utils.Tale("THIS DEMO ENDS HERE.");
            //gameOver = true;
            return "To Snake Village";
        }));
        #endregion

        #region Chapter 1
        AddScene(new Scene("To Snake Village", () =>
        {
            Rest();

            Utils.Tale("You are walking deep inside a forest, which progressively gives way to a swamp.");
            Utils.Tale("Purple lights shining on the vegetation and strange insects buzzing around.");
            Utils.Tale("The feeling that magic is floating in the air...");
            Utils.Tale("YOU: Juno, remind me why we are taking this path...");
            Utils.Tale("JUNO: The Sage told us to find an Naga Priestess.");
            Utils.Tale("YOU: Are you sure that this is the way?");
            Utils.Tale("JUNO: I am. Naga people always live deep into the mystical swamps.");
            Utils.Tale("After a little more walking, the path climbs up a small hill and you catch a glimpse of an engraved ideogram held up on a big wooden portal.");
            Utils.Tale("You don't have the time to ask Juno more informations about it that you feel the cold of steel on your throat...");
            Utils.Tale("... And see a curved blade poking out of the surrounding vegetation!");
            Utils.Tale("You suddenly freeze! Slowly, a stealthy shape slithers onward from behind a bramble.");
            Utils.Tale("A man with almond eyes and a pale light-green skin looks at you with a grim face.");
            Utils.Tale("Black hair carefully gathered in a topknot above his head.");
            Utils.Tale("A long snake-like body stood in place of his legs from the waist down.");
            Utils.Tale("NAGA WARRIOR: Identify yourself!");
            Utils.Tale("JUNO: Honorable Naga warrior. We are headed to your swamp village.");
            Utils.Tale("As Juno started to talk, a feeble wind moved the snake-man's vest under his wooden armor, while he started to look in every direction trying to figure out where the voice was coming from.");
            Utils.Tale("I am Juno, an Air Elemental, and this is Kros, one of the last Kuraktais.");
            Utils.Tale("You take off your hood to show your face and, above all, your horns.");
            Utils.Tale("NAGA WARRIOR: A Kuraktai!");
            Utils.Tale("The Naga suddenly lowers his sword, sheathing it with an elegant gesture. Then he slightly bows to you.");
            Utils.Tale("NAGA WARRIOR: Forgive me. A noble Kuraktai is more than welcome in our swamps.");
            Utils.Tale("NAGA WARRIOR: My name is Kazuto. Follow me, I will lead you to the village.");
            Utils.Tale("---");
            Utils.Tale("After some more walk, the Naga suddenly freeze.");
            Utils.Tale("KAZUTO: Do you hear this bug buzz? They're getting closer.");
            Utils.Tale("YOU: What's getting closer?");
            Utils.Tale("KAZUTO: Giant Wasps, they're predators in these swamps. Prepare to fight!");
            Utils.Tale("As the buzz gets louder, four Giant Wasps with bloodshot eyes emerge surrounding the party.");
            Utils.Tale("KAZUTO: I'll take the two on the left, you take the two on the right!");
            Battle(new GiantWasp());
            Utils.Tale("You take down the first wasp, but the other one is still attacking you!");
            Battle(new GiantWasp());
            Utils.Tale("KAZUTO: They get more aggressive day after day... There must be something that's pushing them out of their territory.");
            Utils.Tale("---");

            return "Snake Village";
        }));


        AddScene(new Scene("Snake Village", () =>
        {
            Utils.Tale("You follow the Naga Warrior through the swamp, alongside your companion Juno.");
            Utils.Tale("After half an hour of walking, you reach the heart of the Naga village: an island inside a lake, surrounded by a wooden palisade.");
            Utils.Tale("As you walk among the Naga folks with your hood down, you can hear murmurs of surprise and admiration.");
            Utils.Tale("NAGA VILLAGER: That's... a real Kuraktai...");
            Utils.Tale("Finally you reach the center of the village. A large building made of intertwined bamboo and plants stands before you.");
            Utils.Tale("KAZUTO: We are here, the Priestess will receive you inside.");
            Utils.Tale("You enter the door moving a curtain of soft silk. Inside, a sinuous figure with long dark hair stands on her snake-like tail, giving you her back.");
            Utils.Tale("PRIESTESS: Come forward.");
            Utils.Tale("PRIESTESS: Come, Kros son of Unk, heir of the Kuraktais.");
            Utils.Tale("YOU: Greetings... your... your majesty...");
            Utils.Tale("Slowly the woman turns around, showing a beautiful face painted with tribal symbols.");
            Utils.Tale("PRIESTESS: Haha... I'm not a Majesty. I'm just a Naga woman, with a deep connection to Nature.");
            Utils.Tale("YOU: How did you know my name?");
            Utils.Tale("PRIESTESS: Time and space are linked, they are bound to Nature, and sometimes I can catch a glimpse of what has yet to happen.");
            Utils.Tale("PRIESTESS: I was waiting for you. We will need your help soon enough.");
            Utils.Tale("PRIESTESS: And I was waiting you too, Elemental.. I can see you have a bound with this boy, just as you had a bound with his father...");
            Utils.Tale("JUNO: I merely hope to be a guidance for him.");
            Utils.Tale("YOU: We were...");
            Utils.Tale("NAGA GUARD: Priestess!!! ");
            Utils.Tale("NAGA GUARD: Priestess!!! It's the humans!");
            Utils.Tale("NAGA GUARD: A whole battalion of human soldiers is heading towards us.");
            Utils.Tale("PRIESTESS: Lift the bridges. Defend the village!");
            Utils.Tale("PRIESTESS: Your destiny unfolds, Kros.");
            Utils.Tale("KAZUTO: I see you don't have much of an equipment.");
            Utils.Tale("KAZUTO: Here, take this sword. It's Naga craftmanship.");
            myPlayer.PickUpEquip(new Katana());
            Utils.Tale("KAZUTO: And these medicines too.");
            myPlayer.AddToInventory(new Potion());
            myPlayer.AddToInventory(new Potion());
            Utils.Tale("You rush outside along with Kazuto. You see Naga warriors running towards the borders of the village, trying to help every villager to get inside the palisade.");
            Utils.Tale("KAZUTO: Most of the enemies are storming the eastern front. Our warriors are well trained. I'm sure they'll take care of them.");
            Utils.Tale("KAZUTO: Come with me, we will guard the western front. Other humans might be attacking from there.");
            Utils.Tale("You follow Kazuto beyond the palisade, while a bunch of other Naga warriors join your group.");
            Utils.Tale("You are startled by screams of battle from the opposite side of the village.");
            Utils.Tale("JUNO: Be brave, Kros. You path will often lead to battle... and being overwhelmed by fear would lead you to certain death.");
            Utils.Tale("At first, nothing moves. But then a shadow moving behind a tree. Sounds of steps approaching.");
            Utils.Tale("KAZUTO: A trap!");
            Utils.Tale("KAZUTO: The attack from the front was a diversion! Gather men here!");
            Utils.Tale("KAZUTO: Kros, be careful and stand by my side!");

            return ("Naga Battle");
        }));

        AddScene(new Scene("Naga Battle", () =>
        {
            Save(SavePath);
            Utils.Tale("More than 20 human warriors surround your group.");

            switch (Utils.ProcessChoice(new string[]
            {
                "Flee",
                "Stand"
            }))
            {
                case 0:
                    Utils.Tale("You try to run away from the battle, but some enemy soldiers intercept you...");
                    Battle(new Soldier(new Dictionary<Character.EquipSlot, Equipment>()
                    {
                        { Character.EquipSlot.Weapon, new ShortSpear() },
                    }));
                    Battle(new Soldier(new Dictionary<Character.EquipSlot, Equipment>()
                    {
                        { Character.EquipSlot.Weapon, new SteelSword() },
                    }));
                    Utils.Tale("Kros! Don't get too far from me or I won't be able to defend you!");
                    break;

                case 1:
                    achievements.Add("Stand battle ground");
                    Utils.Tale("Some enemy soldiers attack you!");
                    Battle(new Soldier(new Dictionary<Character.EquipSlot, Equipment>()
                    {
                        { Character.EquipSlot.Weapon, new HandAxe() },
                        { Character.EquipSlot.Body, new LeatherArmor() },
                    }));
                    Utils.Tale("The enemy dropped a Hand Axe!");
                    myPlayer.PickUpEquip(new HandAxe());
                    Battle(new Soldier(new Dictionary<Character.EquipSlot, Equipment>()
                    {
                        { Character.EquipSlot.Weapon, new ShortSpear() },
                    }));
                    Utils.Tale("KAZUTO: Great work Kros! Now let me take care of these other thugs!");
                    break;
            }
            Utils.Tale("You see Kazuto waiting still as three more human soldiers advance, than he sprints forward and after three cuts of his sword the soldiers lay dead on the ground.");
            Utils.Tale("JUNO: Kros watch! Behind you!");
            Utils.Tale("Another soldier is charging in your direction, but before he can reach you he gets enveloped in a small tornado of leaves.");
            Battle(new Soldier(new Dictionary<Character.EquipSlot, Equipment>()
            {
                { Character.EquipSlot.Weapon, new Club() },
            }));
            Utils.Tale("YOU: Thanks, Juno. He could have taken me by surprise if you hadn't slowed him down.");

            Utils.Tale("As their number decreases, the last human soldiers alive begin to retreat.");
            if (achievements.Contains("Stand battle ground"))
                Utils.Tale("KAZUTO: Thanks Kros, you did a great work!");
            else
                Utils.Tale("KAZUTO: Are you all right?");
            Utils.Tale("KAZUTO: The cowards are retrating, the village is safe... for now.");

            return "Snake Village End";
        }));

        AddScene(new Scene("Snake Village End", () =>
        {
            Rest();

            Utils.Tale("You, Juno and Kazuto return inside the Priestess temple.");
            Utils.Tale("PRIESTESS: The Naga people thank you for fighting at our side, Kros son of Unk.");
            Utils.Tale("PRIESTESS: The two of you can be our guests as long as you need, if you wanna rest or heal some wound.");
            Utils.Tale("JUNO: We thank you so much, but Kros and I will depart right now.");
            Utils.Tale("JUNO: But before that, we need to ask you something. We are in search of an ancient magical artifact, the...");
            Utils.Tale("PRIESTESS: The Obsidian Sword, the Legendary weapon forged in ancient Kuraktai history.");
            Utils.Tale("YOU: Well yes but... How did you know? Well, never mind...");
            Utils.Tale("JUNO: We were told that a Naga Priestess might know something, since your people helped forging the Obsidian Sword.");
            Utils.Tale("PRIESTESS: Unfortunately, I can't tell you much abou...");
            Utils.Tale("Suddenly, the eyes of the priestess roll back and her chest starts to tremble.");
            Utils.Tale("PRIESTESS: Dark times are coming, chosen one!");
            Utils.Tale("PRIESTESS: The Flame Sword is only one of the Three Legendary Weapons you must find.");
            Utils.Tale("PRIESTESS: Your search will start North-West from here, in a place that has no sky...");
            Utils.Tale("PRIESTESS: A great evil is upon us. You must find the Three Weapons! You must duel with...");
            Utils.Tale("The priestess eyes get back to normal and her trembling stops.");
            Utils.Tale("PRIESTESS (clearing her voice): ...as I was saying, I can't tell you much about the sword.");
            Utils.Tale("YOU: Did you just...");
            Utils.Tale("JUNO: Lady Priestess, you had a vision!");
            Utils.Tale("PRIESTESS: A vision? What are you talking about?");
            Utils.Tale("JUNO: You just told us something, you were like... possessed?");
            Utils.Tale("KAZUTO (a little shaken): That's... That's right, My Lady...");
            Utils.Tale("PRIESTESS: Interesting. An unconscious vision. For what I know it never happened before.");
            Utils.Tale("PRIESTESS: Such a rare phenomenon, It only happens when a vision is very very powerful... What did I exactly say?");
            Utils.Tale("YOU: Something about dark times, three weapons that I should find and... Oh, and you called me 'chosen one'");
            Utils.Tale("PRIESTESS: I see.");
            Utils.Tale("JUNO: The three weapons? I only know about the existence of the Obsidian Sword. In my long life I never heard proof about the other two being more than just a tale.");
            Utils.Tale("PRIESTESS: They exist. I've seen all the three legendary weapons once, in my visions.");
            Utils.Tale("PRIESTESS: The Obsidian Sword.");
            Utils.Tale("PRIESTESS: The Sacred Lance.");
            Utils.Tale("PRIESTESS: The Calamity Hammer.");
            Utils.Tale("PRIESTESS: Three Weapons of Power, three legendary items, hidden in the world they are bound to save.");
            Utils.Tale("PRIESTESS: So you, Kros, must find them.");
            Utils.Tale("PRIESTESS: Humans killing elementals, ancient races becoming violent... The world has no balance now.");
            Utils.Tale("PRIESTESS: ");


            Utils.Tale("");
            return "";
        }));

        AddScene(new Scene("A new Journey", () =>
        {
            Rest();

            Utils.Tale("");
            return "";
        }));

        AddScene(new Scene("", () =>
        {
            Rest();

            Utils.Tale("");
            return "";
        }));
        #endregion
    }
}


////////////////////////////////////////////////
// START THE GAME
////////////////////////////////////////////////
class Program
{
    static void Main(string[] args)
    {
        try
        {
            new MyGame().Run();
            Utils.Tale("GAME OVER");
            Utils.Tale("PRESS A KEY TO CLOSE THE GAME");
            Utils.WaitInput();
        }
        catch (InvalidOperationException e)
        {
            Utils.Tale(e.Message);
        }
    }
}
#endregion