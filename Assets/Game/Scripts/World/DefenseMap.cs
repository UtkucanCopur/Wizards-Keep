using UnityEngine;

public sealed class DefenseMap : MonoBehaviour
{
    [SerializeField] private Transform[] routePoints;
    [SerializeField] private WizardSlot[] wizardSlots;
    [SerializeField] private Transform castle;

    public Transform[] RoutePoints => routePoints;
    public WizardSlot[] WizardSlots => wizardSlots;
    public Transform Castle => castle;

    public void Configure(Transform[] route, WizardSlot[] slots, Transform castleTransform)
    {
        routePoints = route;
        wizardSlots = slots;
        castle = castleTransform;
    }
}
