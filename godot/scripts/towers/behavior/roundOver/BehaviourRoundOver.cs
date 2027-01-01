using System.Text.Json.Serialization;

[JsonPolymorphic(IgnoreUnrecognizedTypeDiscriminators = true)]
public class BehaviourRoundOver : TowerBehavior
{

    public bool IsCalledOnReInit = true;

    public virtual void Execute(Tower tower)
    {
    }
}
