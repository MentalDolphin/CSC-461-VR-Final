using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
public class RSSDigit : MonoBehaviour {
    public int value;
    public Vector3 home;
    public Rigidbody body;
    public XRGrabInteractable grab;
    void Update(){if(grab.enabled && !grab.isSelected && transform.position.y<0.55f)ResetPiece();}
    public void ResetPiece(){grab.enabled=false;body.isKinematic=false;body.linearVelocity=Vector3.zero;body.angularVelocity=Vector3.zero;transform.SetPositionAndRotation(home,Quaternion.identity);body.position=home;body.rotation=Quaternion.identity;grab.enabled=true;}
}
