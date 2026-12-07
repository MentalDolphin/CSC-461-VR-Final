using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
public class RSSDie : MonoBehaviour {
    public Rigidbody body;
    public XRGrabInteractable grab;
    public Transform[] faces; // index 0 = one, etc.; local forward is outward normal
    public Vector3 home;
    public float trayScale=1f;
    public bool HasResult {get;private set;}
    public int Value {get;private set;}
    bool released, locked;
    float still;
    void Start(){ grab.selectEntered.AddListener(_=>{if(!locked){HasResult=false;released=false;still=0;}}); grab.selectExited.AddListener(_=>{if(!locked){released=true;still=0;}}); }
    void FixedUpdate(){
        if(locked || !grab.enabled || grab.isSelected || !released)return;
        if(transform.position.y<0.65f*trayScale || Mathf.Abs(transform.position.x)>1.15f*trayScale || transform.position.z<0.28f*trayScale || transform.position.z>1.1f*trayScale){ResetDie();return;}
        if(body.linearVelocity.sqrMagnitude<0.003f && body.angularVelocity.sqrMagnitude<0.02f) still+=Time.fixedDeltaTime; else {still=0;HasResult=false;}
        if(still<0.55f)return;
        float best=-2; int face=0;
        for(int i=0;i<faces.Length;i++){float dot=Vector3.Dot(faces[i].forward,Vector3.up);if(dot>best){best=dot;face=i+1;}}
        if(best<0.88f)return;
        Value=face; HasResult=true;
    }
    public void Lock(){locked=true;released=false;grab.enabled=false;body.isKinematic=true;}
    public void ResetDie(){locked=true;grab.enabled=false;body.isKinematic=false;body.linearVelocity=Vector3.zero;body.angularVelocity=Vector3.zero;transform.SetPositionAndRotation(home,Quaternion.identity);body.position=home;body.rotation=Quaternion.identity;HasResult=false;released=false;still=0;locked=false;grab.enabled=true;}
}
