using System.Text.Json.Serialization;

[JsonPolymorphic(IgnoreUnrecognizedTypeDiscriminators = true)]
[JsonDerivedType(typeof(RotateToTarget), "RotateToTarget")]
public class TowerBehaviorProcess : TowerBehavior
{
	public virtual void Process(Tower tower, double delta)
	{
	}
}
