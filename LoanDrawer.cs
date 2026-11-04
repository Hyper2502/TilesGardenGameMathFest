
using Godot;

public partial class LoanDrawer : Control
{
	private Control drawerPanel;
	private Control drawerTab;

	private Tween drawerTween;

	private const float CLOSED_X = -184f;
	private const float OPEN_X = 0f;
	private const float ANIMATION_DURATION = 0.25f;

	public override void _Ready()
	{
		drawerPanel = GetNode<Control>("DrawerPanel");
		drawerTab = GetNode<Control>("DrawerTab");

		// Detectar cuando el mouse entra o sale de cada elemento.
		drawerPanel.MouseEntered += OnMouseEntered;
		drawerPanel.MouseExited += OnMouseExited;

		drawerTab.MouseEntered += OnMouseEntered;
		drawerTab.MouseExited += OnMouseExited;

		// Posición inicial: cajón cerrado.
		Position = new Vector2(CLOSED_X, Position.Y);
	}

	private void OnMouseEntered()
	{
		OpenDrawer();
	}

	private void OnMouseExited()
	{
		// Esperamos a que Godot actualice el control bajo el mouse.
		Callable.From(CheckMouseOutside).CallDeferred();
	}

	private void CheckMouseOutside()
	{
		Vector2 mousePosition = GetGlobalMousePosition();

		bool overPanel =
			drawerPanel.GetGlobalRect().HasPoint(mousePosition);

		bool overTab =
			drawerTab.GetGlobalRect().HasPoint(mousePosition);

		if (!overPanel && !overTab)
		{
			CloseDrawer();
		}
	}

	private void OpenDrawer()
	{
		AnimateDrawer(OPEN_X);
	}

	private void CloseDrawer()
	{
		AnimateDrawer(CLOSED_X);
	}

	private void AnimateDrawer(float targetX)
	{
		// Evitar que dos animaciones se ejecuten simultáneamente.
		drawerTween?.Kill();

		drawerTween = CreateTween();

		drawerTween.TweenProperty(
			this,
			"position:x",
			targetX,
			ANIMATION_DURATION
		).SetTrans(Tween.TransitionType.Cubic)
		 .SetEase(Tween.EaseType.Out);
	}
}
