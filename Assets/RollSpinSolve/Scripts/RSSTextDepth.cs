using UnityEngine;
// Keep the custom depth-tested material linked to Unity's dynamic font atlas.
[ExecuteAlways, RequireComponent(typeof(TextMesh))]
public class RSSTextDepth : MonoBehaviour {
    TextMesh label;
    void OnEnable(){label=GetComponent<TextMesh>(); Font.textureRebuilt+=Refresh; if(label.font)Refresh(label.font);}
    void OnDisable(){Font.textureRebuilt-=Refresh;}
    void Refresh(Font font){if(!label || label.font!=font)return;var r=GetComponent<MeshRenderer>();if(r && r.sharedMaterial && font.material && r.sharedMaterial.shader.name=="RollSpinSolve/DepthText" && r.sharedMaterial.mainTexture!=font.material.mainTexture)r.sharedMaterial.mainTexture=font.material.mainTexture;}
}
