using System.Text.Json.Serialization;

[JsonPolymorphic(IgnoreUnrecognizedTypeDiscriminators = true)]
public class BehaviourRoundStart : TowerBehavior
{
    public virtual void Execute(Tower tower)
    {
    }
}
