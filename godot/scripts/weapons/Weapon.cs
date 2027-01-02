using System.Text.Json.Serialization;

[JsonPolymorphic(IgnoreUnrecognizedTypeDiscriminators = true)]
[JsonDerivedType(typeof(Standard), "Standard")]
[JsonDerivedType(typeof(Single), "Single")]
[JsonDerivedType(typeof(Circular), "Circular")]
[JsonDerivedType(typeof(Instant), "Instant")]
public class Weapon
{
	public bool Proxied { get; set; }

	public virtual void Execute(Tower tower, Entity source, Entity target, Vec2 offset = null)
	{
	}
}
