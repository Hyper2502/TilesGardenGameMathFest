using Godot;
using System;

public partial class Main : Control
{
	private Label ExpressionLabel;
	private Label InstructionsLabel;
	private Button CheckButton;
	private Button rotateButton;
	private Button resetButton;
	
	public override void _Ready()
	{
		ExpressionLabel = GetNode<Label>("VBoxContainer/ExpressionLabel");
		InstructionsLabel = GetNode<Label>("VBoxContainer/InstructionsLabel");
		CheckButton = GetNode<Button>("VBoxContainer/Buttons/CheckButton");
		rotateButton = GetNode<Button>("VBoxContainer/Buttons/RotateButton");
		resetButton = GetNode<Button>("VBoxContainer/Buttons/ResetButton");
		
		InstructionsLabel.Text = "Acomoda las piezas para formar un rectangulo";

		CheckButton.Text = "Comprobar";
		rotateButton.Text = "Rotar";
		
		
	}
}
