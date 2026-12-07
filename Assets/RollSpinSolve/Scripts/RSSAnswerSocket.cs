using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
public class RSSAnswerSocket : XRSocketInteractor {
    public override bool CanHover(IXRHoverInteractable interactable) => interactable.transform.GetComponent<RSSDigit>() != null && base.CanHover(interactable);
    public override bool CanSelect(IXRSelectInteractable interactable) => interactable.transform.GetComponent<RSSDigit>() != null && base.CanSelect(interactable);
}
