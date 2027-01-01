using System.Text.Json.Serialization;

[JsonPolymorphic(IgnoreUnrecognizedTypeDiscriminators = true)]
[JsonDerivedType(typeof(HealthyBananas), "HealthyBananas")]
public class BehaviourRoundOver : TowerBehavior
{

    public bool IsCalledOnReInit = true;

    public virtual void Execute(Tower tower)
    {
    }
}
