using System.Text.Json.Serialization;

[JsonPolymorphic(IgnoreUnrecognizedTypeDiscriminators = true)]
[JsonDerivedType(typeof(BananaEmitter), "BananaEmitter")]
public class BehaviourRoundStart : TowerBehavior
{
    public virtual void Execute(Tower tower)
    {
    }
}
