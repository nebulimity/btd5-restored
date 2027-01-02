using System.Text.Json.Serialization;

[JsonPolymorphic(IgnoreUnrecognizedTypeDiscriminators = true)]
[JsonDerivedType(typeof(BananaEmitter), "BananaEmitter")]
public class TowerBehaviorRoundStart : TowerBehavior
{
    public virtual void Execute(Tower tower)
    {
    }
}
