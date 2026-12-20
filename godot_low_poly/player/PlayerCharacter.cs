using Godot;
using System;
using TextRPG;

public partial class PlayerCharacter : TextRPG.Character
{
	public PlayerCharacter()
	{
		Name = "Skeleton";
		MaxHP.SetBaseValue(200);
		Attack.SetBaseValue(10);
	}

	public override string Name { get ; set; }

	public override void ChooseBattleAction(Character opponent)
	{
		throw new NotImplementedException();
	}

	public override string LogAction(string actionName)
	{
		throw new NotImplementedException();
	}

	protected override string[] GetBattleActions()
	{
		throw new NotImplementedException();
	}
}
