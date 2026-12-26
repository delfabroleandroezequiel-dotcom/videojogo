using Godot;
using Metroidvania.Shared;

namespace Metroidvania.World;

// In a dark room, an enemy's red eyes stay visible while its body doesn't: a copy of its current frame
// drawn over it with SoloOjos.gdshader. The attack telegraph tints the eyes too, so it still reads.
[GlobalClass]
public partial class OjosEnLaOscuridad : Node
{
	[Export] public NodePath Enemigo;

	private AnimatedSprite2D _cuerpo;
	private Sprite2D _ojos;
	private Stats _stats;

	public override void _Ready()
	{
		Node enemigo = GetNodeOrNull(Enemigo);
		_cuerpo = enemigo?.GetNodeOrNull<AnimatedSprite2D>("Visual/CharacterSprite");
		_stats = enemigo?.GetNodeOrNull<Stats>("Stats");
		if (_cuerpo is null)
		{
			SetProcess(false);
			return;
		}
		_ojos = new Sprite2D
		{
			Material = new ShaderMaterial { Shader = GD.Load<Shader>("res://resources/shaders/SoloOjos.gdshader") },
			TextureFilter = CanvasItem.TextureFilterEnum.Nearest,
		};
		_cuerpo.AddChild(_ojos);
	}

	public override void _Process(double delta)
	{
		if (!IsInstanceValid(_cuerpo) || !IsInstanceValid(_ojos))
		{
			SetProcess(false);
			return;
		}
		_ojos.Visible = _stats is null || _stats.CurrentHealth > 0;
		_ojos.Texture = _cuerpo.SpriteFrames.GetFrameTexture(_cuerpo.Animation, _cuerpo.Frame);
		_ojos.Offset = _cuerpo.Offset;
		_ojos.Centered = _cuerpo.Centered;
		_ojos.FlipH = _cuerpo.FlipH;
		_ojos.SelfModulate = _cuerpo.SelfModulate;
	}
}
