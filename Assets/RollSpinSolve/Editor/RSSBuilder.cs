using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Unity.XR.CoreUtils;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using System.IO;
using System.Linq;

public static class RSSBuilder {
    const string Folder="Assets/RollSpinSolve";
    static Transform room;
    static Material textMaterial;
    // Rounded boxes use a bevelled mesh for the visible surface and the original box collider.
    static Mesh RoundedMesh(Vector3 size, float radius) {
        var v=new System.Collections.Generic.List<Vector3>();
        var normals=new System.Collections.Generic.List<Vector3>();
        var triangles=new System.Collections.Generic.List<int>();
        Vector3 half=size*.5f; radius=Mathf.Min(radius,Mathf.Min(half.x,Mathf.Min(half.y,half.z))*.95f);
        Vector3 inner=half-Vector3.one*radius;
        Vector3[] axes={Vector3.right,Vector3.up,Vector3.forward};
        float[] stops={-1,-.75f,-.5f,0,.5f,.75f,1};
        for(int axis=0;axis<3;axis++) for(int sign=-1;sign<=1;sign+=2){
            int u=(axis+1)%3, w=(axis+2)%3, start=v.Count;
            for(int j=0;j<stops.Length;j++) for(int i=0;i<stops.Length;i++){
                float Coord(float t,float h)=>Mathf.Abs(t)<.001f?0:Mathf.Sign(t)*(h-radius+radius*Mathf.Abs(t));
                Vector3 q=axes[axis]*half[axis]*sign+axes[u]*Coord(stops[i],half[u])+axes[w]*Coord(stops[j],half[w]);
                Vector3 c=new Vector3(Mathf.Clamp(q.x,-inner.x,inner.x),Mathf.Clamp(q.y,-inner.y,inner.y),Mathf.Clamp(q.z,-inner.z,inner.z));
                Vector3 n=(q-c).normalized;v.Add(c+n*radius);normals.Add(n);
            }
            int N=stops.Length;
            for(int j=0;j<N-1;j++)for(int i=0;i<N-1;i++){
                int a=start+j*N+i,bb=a+1,c=a+N,d=c+1;
                if(sign>0)triangles.AddRange(new[]{a,bb,c,bb,d,c});else triangles.AddRange(new[]{a,c,bb,bb,c,d});
            }
        }
        var mesh=new Mesh();mesh.name="Rounded box";mesh.SetVertices(v);mesh.SetNormals(normals);mesh.SetTriangles(triangles,0);mesh.RecalculateBounds();return mesh;
    }
    static GameObject SoftBox(string n,float x,float y,float z,float w,float h,float d,Material m,Transform p=null,bool col=true,float bevel=.025f){
        var g=Box(n,x,y,z,w,h,d,m,p,col);g.transform.localScale=Vector3.one;
        if(col)g.GetComponent<BoxCollider>().size=new Vector3(w,h,d);
        var mesh=RoundedMesh(new Vector3(w,h,d),bevel);
        string path=AssetDatabase.GenerateUniqueAssetPath(Folder+"/Meshes/"+n.Replace("/","_")+".asset");AssetDatabase.CreateAsset(mesh,path);g.GetComponent<MeshFilter>().sharedMesh=mesh;return g;
    }
    static void WheelSector(Transform parent,Material mat){
        // Four colored annular wedges with small gaps and a thick backing rim.
        var vertices=new System.Collections.Generic.List<Vector3>();var tris=new System.Collections.Generic.List<int>();
        const int steps=18;
        for(int i=0;i<=steps;i++){
            float a=Mathf.Lerp(-43,43,i/(float)steps)*Mathf.Deg2Rad;
            Vector3 dir=new Vector3(Mathf.Sin(a),Mathf.Cos(a),0);
            vertices.Add(dir*.075f+Vector3.back*.041f);vertices.Add(dir*.302f+Vector3.back*.041f);
        }
        for(int i=0;i<steps;i++){int j=2*i;tris.AddRange(new[]{j,j+1,j+2,j+1,j+3,j+2});}
        var mesh=new Mesh();mesh.name="Wheel wedge";mesh.SetVertices(vertices);mesh.SetTriangles(tris,0);mesh.RecalculateNormals();mesh.RecalculateBounds();
        string path=AssetDatabase.GenerateUniqueAssetPath(Folder+"/Meshes/WheelWedge.asset");AssetDatabase.CreateAsset(mesh,path);
        var g=Empty("Colored wheel wedge",Vector3.zero,parent);g.AddComponent<MeshFilter>().sharedMesh=mesh;g.AddComponent<MeshRenderer>().sharedMaterial=mat;
    }
    static void Decorate(Material wood,Material cream,Material navy,Material white,Material green,Material[] palette){
        var darkWood=Mat("Honey trim","AD7549");var leaf=Mat("Leaf","4C9A64");var leafLight=Mat("Leaf light","8DCB75");var soil=Mat("Soil","654837");var terracotta=Mat("Terracotta","DB8E6B");
        Box("Ceiling",0,3.16f,1,7,.12f,5,cream,null,false).GetComponent<Renderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        for(int side=-1;side<=1;side+=2){
            Box("Side baseboard",side*3.39f,.09f,1,.12f,.18f,5,darkWood,null,false);
            Box("Side wall rail",side*3.40f,1.04f,1,.07f,.07f,5,white,null,false);
            float x=side*2.65f;
            for(int j=-1;j<=1;j+=2)SoftBox("Bookcase side",x+j*.47f,.85f,2.66f,.09f,1.70f,.55f,darkWood,null,false);
            SoftBox("Bookcase crown",x,1.72f,2.66f,1.04f,.10f,.60f,wood,null,false);
            // Layered notebooks, pencil cup and pencils on student desks.
            SoftBox("Notebook",side*2.2f-.15f,.81f,1.3f,.34f,.035f,.25f,palette[side<0?2:4],null,false,.012f);
            Box("Notebook pages",side*2.2f-.15f,.83f,1.3f,.30f,.012f,.22f,white,null,false);
            var cup=Shape("Pencil cup",PrimitiveType.Cylinder,new Vector3(side*2.2f+.30f,.87f,1.52f),new Vector3(.15f,.085f,.15f),palette[side<0?0:1],null,false);
            for(int i=0;i<4;i++){var pencil=Shape("Pencil",PrimitiveType.Cylinder,new Vector3(side*2.2f+.27f+i*.018f,1.02f,1.52f+(i%2)*.035f),new Vector3(.017f,.13f,.017f),palette[i],null,false);pencil.transform.localRotation=Quaternion.Euler(0,0,(i-1.5f)*9);}
            // Potted plants on the bookcases, with layered sculpted foliage.
            Shape("Plant pot",PrimitiveType.Cylinder,new Vector3(x,1.84f,2.66f),new Vector3(.30f,.11f,.30f),terracotta,null,false);
            Shape("Pot rim",PrimitiveType.Cylinder,new Vector3(x,1.94f,2.66f),new Vector3(.34f,.035f,.34f),terracotta,null,false);
            Shape("Soil",PrimitiveType.Cylinder,new Vector3(x,1.977f,2.66f),new Vector3(.27f,.008f,.27f),soil,null,false);
            for(int i=0;i<7;i++){float angle=i*2.39996f;var stem=Shape("Plant leaf",PrimitiveType.Sphere,new Vector3(x+Mathf.Cos(angle)*.12f,2.08f+(i%3)*.08f,2.66f+Mathf.Sin(angle)*.12f),new Vector3(.12f,.31f,.09f),i%2==0?leaf:leafLight,null,false);stem.transform.localRotation=Quaternion.Euler(Mathf.Sin(angle)*35,0,-Mathf.Cos(angle)*35);}
        }
        Box("Front baseboard",0,.09f,3.39f,6.8f,.18f,.09f,darkWood,null,false);
        for(int i=0;i<3;i++){
            float z=-.65f+i*1.35f;
            Box("Window vertical mullion",-3.30f,1.88f,z,.05f,1.08f,.045f,white,null,false);
            SoftBox("Window sill",-3.27f,1.30f,z,.28f,.075f,1.22f,wood,null,false);
        }
        // Clock, hands and twelve ticks (no overlay text).
        var clock=Shape("Clock frame",PrimitiveType.Cylinder,new Vector3(0,2.87f,3.38f),new Vector3(.38f,.045f,.38f),navy,null,false);clock.transform.localRotation=Quaternion.Euler(90,0,0);
        var face=Shape("Clock face",PrimitiveType.Cylinder,new Vector3(0,2.87f,3.325f),new Vector3(.32f,.012f,.32f),white,null,false);face.transform.localRotation=Quaternion.Euler(90,0,0);
        for(int i=0;i<12;i++){float a=i*Mathf.PI/6;var tick=Box("Clock tick",Mathf.Sin(a)*.125f,2.87f+Mathf.Cos(a)*.125f,3.306f,.012f,.026f,.008f,navy,null,false);tick.transform.localRotation=Quaternion.Euler(0,0,-i*30);}
        Box("Minute hand",.04f,2.90f,3.296f,.015f,.12f,.008f,navy,null,false).transform.localRotation=Quaternion.Euler(0,0,-55);
        Box("Hour hand",-.025f,2.90f,3.29f,.018f,.075f,.008f,navy,null,false).transform.localRotation=Quaternion.Euler(0,0,40);
        for(int i=0;i<3;i++){
            float x=-2+i*2;
            SoftBox("Ceiling light frame",x,3.055f,1,.85f,.10f,.42f,white,null,false);
            Box("Ceiling light diffuser",x,2.996f,1,.72f,.015f,.30f,Mat("Light diffuser","FFF7D8"),null,false);
            var fixture=Empty("Warm ceiling fill",new Vector3(x,2.91f,1)).AddComponent<Light>();fixture.type=LightType.Point;fixture.range=5;fixture.intensity=.65f;fixture.color=new Color(1,.95f,.85f);fixture.shadows=LightShadows.None;
        }
    }
    static XRSocketInteractor MakeSlot(string n,float x,float z,Material navy,Material white,Material teal){
        SoftBox(n+" base",x,.913f,z,.225f,.025f,.205f,navy,null,true,.012f);
        Box(n+" inset",x,.928f,z,.16f,.012f,.15f,white,null,false);
        for(int sign=-1;sign<=1;sign+=2)Box(n+" guide",x+sign*.098f,.947f,z,.022f,.04f,.19f,teal,null,false);
        var sg=Empty(n+" Socket",new Vector3(x,.978f,z));var trigger=sg.AddComponent<BoxCollider>();trigger.size=new Vector3(.155f,.18f,.155f);trigger.isTrigger=true;
        var socket=sg.AddComponent<RSSAnswerSocket>();socket.showInteractableHoverMeshes=false;
        socket.attachTransform=Empty("Attach",Vector3.zero,sg.transform).transform;
        var label=Label(n+" label",n.ToUpperInvariant(),new Vector3(x,.907f,z-.125f),.085f,new Color(.1f,.25f,.35f));label.transform.localRotation=Quaternion.Euler(90,0,0);return socket;
    }
    static Material Mat(string name, string hex){
        string path=Folder+"/Materials/"+name+".mat";
        var m=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(m)return m;
        var shader=Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        m=new Material(shader); if(m.HasProperty("_Smoothness"))m.SetFloat("_Smoothness",.28f); ColorUtility.TryParseHtmlString("#"+hex,out Color c);m.color=c;AssetDatabase.CreateAsset(m,path);return m;
    }
    static GameObject Shape(string n, PrimitiveType type, Vector3 pos, Vector3 scale, Material m, Transform parent=null, bool collision=true){
        var g=GameObject.CreatePrimitive(type);g.name=n;g.transform.SetParent(parent?parent:room,false);g.transform.localPosition=pos;g.transform.localScale=scale;g.GetComponent<Renderer>().sharedMaterial=m;
        if(!collision)Object.DestroyImmediate(g.GetComponent<Collider>());return g;
    }
    static GameObject Box(string n,float x,float y,float z,float w,float h,float d,Material m,Transform p=null,bool col=true)=>Shape(n,PrimitiveType.Cube,new Vector3(x,y,z),new Vector3(w,h,d),m,p,col);
    static TextMesh Label(string n,string value,Vector3 pos,float size,Color color,Transform parent=null){
        var g=new GameObject(n);g.transform.SetParent(parent?parent:room,false);g.transform.localPosition=pos;
        var t=g.AddComponent<TextMesh>();t.text=value;t.fontSize=80;t.characterSize=size/8;t.anchor=TextAnchor.MiddleCenter;t.alignment=TextAlignment.Center;t.color=color;
        t.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");if(!textMaterial){
            string path=Folder+"/Materials/DepthText.mat";textMaterial=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(!textMaterial){var shader=Shader.Find("RollSpinSolve/DepthText");if(!shader)throw new System.Exception("DepthText shader missing. Import all prototype files.");textMaterial=new Material(shader);AssetDatabase.CreateAsset(textMaterial,path);}
        }
        textMaterial.mainTexture=t.font.material.mainTexture;g.GetComponent<MeshRenderer>().sharedMaterial=textMaterial;g.AddComponent<RSSTextDepth>();return t;
    }
    static GameObject Empty(string n,Vector3 pos,Transform p=null){var g=new GameObject(n);g.transform.SetParent(p?p:room,false);g.transform.localPosition=pos;return g;}
    static XRSimpleInteractable Button(string n,string label,float x,float z,Material m){
        var g=SoftBox(n,x,.94f,z,.19f,.075f,.13f,m);var t=Label(n+" label",label,new Vector3(x,.981f,z),.115f,Color.white);t.transform.localRotation=Quaternion.Euler(90,0,0);return g.AddComponent<XRSimpleInteractable>();
    }
    [MenuItem("Roll Spin Solve/Build Classroom")]
    public static void Build(){
        var scene=SceneManager.GetActiveScene();
        var origin=Object.FindFirstObjectByType<XROrigin>();
        if(!origin){EditorUtility.DisplayDialog("XR Origin required","Open your working VR template scene (with XR Origin) before running this builder.","OK");return;}
        if(scene.path.StartsWith(Folder+"/Scenes/")){EditorUtility.DisplayDialog("Use the original template","Open your original VR scene before generating another copy.","OK");return;}
        if(!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
        Directory.CreateDirectory(Folder+"/Meshes");Directory.CreateDirectory(Folder+"/Materials");Directory.CreateDirectory(Folder+"/Scenes");AssetDatabase.Refresh();
        string path=AssetDatabase.GenerateUniqueAssetPath(Folder+"/Scenes/RollSpinSolve_Prototype3.unity");
        if(!EditorSceneManager.SaveScene(scene,path,true))return;
        scene=EditorSceneManager.OpenScene(path);
        origin=Object.FindFirstObjectByType<XROrigin>();
        // Keep the template's XR infrastructure, disable separate environment/demo roots.
        foreach(var root in scene.GetRootGameObjects()){
            bool keep=root.GetComponentInChildren<XROrigin>(true)!=null || root.GetComponentsInChildren<Component>(true).Any(c=>c!=null && (c.GetType().Name=="XRInteractionManager" || c.GetType().Name=="InputActionManager" || c.GetType().Name=="EventSystem" || c.GetType().Name.Contains("Simulator")));
            if(!keep)root.SetActive(false);
        }
        origin.transform.SetPositionAndRotation(Vector3.zero,Quaternion.identity);
        foreach(var b in origin.GetComponentsInChildren<Behaviour>(true)){
            if(!b)continue; string n=b.GetType().Name;
            if(n.Contains("MoveProvider")||n.Contains("TurnProvider")||n.Contains("TeleportationProvider")||n=="GrabMoveProvider"||n=="ClimbProvider")b.enabled=false;
        }
        if(!Object.FindFirstObjectByType<XRInteractionManager>())new GameObject("XR Interaction Manager").AddComponent<XRInteractionManager>();
        room=new GameObject("Roll Spin Solve - Classroom").transform;
        var cream=Mat("Cream","FFF3D6");var mint=Mat("Mint","A7DCCB");var sky=Mat("Sky","75BCE6");var navy=Mat("Navy","24445F");var wood=Mat("Wood","D6A36C");var white=Mat("White","FFFFFF");var green=Mat("Chalkboard","234D43");var yellow=Mat("Yellow","F6C84E");var pink=Mat("Pink","E98091");var purple=Mat("Purple","9275C5");var red=Mat("Red","C74F58");var teal=Mat("Teal","16877D");
        var palette=new[]{sky,pink,yellow,mint,purple};
        Box("Floor",0,-.07f,1,7,.14f,7,wood);
        Box("Back wall",0,1.55f,3.5f,7,3.1f,.12f,cream);
        Box("Left wall",-3.5f,1.55f,1,.12f,3.1f,5,sky);
        Box("Right wall",3.5f,1.55f,1,.12f,3.1f,5,mint);
        Box("Rear wall",0,1.55f,-2.5f,7,3.1f,.12f,cream);
        for(int i=0;i<7;i++)Box("Floor stripe",-3+i,0.006f,1,.035f,.008f,6.8f,cream,null,false);
        Box("Rug",0,.012f,.15f,2.7f,.025f,2.3f,sky,null,false);
        for(int i=0;i<5;i++)Box("Rug stripe",-1.08f+i*.54f,.026f,.15f,.20f,.004f,2.1f,palette[i],null,false);
        SoftBox("Board frame",0,1.83f,3.36f,4.45f,1.65f,.16f,wood);
        Box("Chalkboard",0,1.83f,3.25f,4.22f,1.43f,.08f,green);
        var board=Label("Problem","",new Vector3(0,2.12f,3.19f),.46f,Color.white);
        var feedback=Label("Feedback","",new Vector3(0,1.73f,3.19f),.23f,Color.white);
        var score=Label("Score","",new Vector3(0,1.43f,3.19f),.18f,new Color(1,.87f,.42f));
        SoftBox("Chalk ledge",0,1.02f,3.12f,4.3f,.08f,.28f,wood);
        for(int i=0;i<4;i++)Box("Chalk",-.3f+i*.2f,1.08f,3.05f,.13f,.035f,.035f,palette[i]);
        // Classroom furniture and decorations.
        for(int side=-1;side<=1;side+=2){
            float x=side*2.65f;
            Box("Bookcase back",x,.85f,2.91f,.9f,1.7f,.12f,wood);
            for(int j=0;j<3;j++){
                SoftBox("Shelf",x,.12f+j*.65f,2.65f,.95f,.09f,.52f,wood);
                for(int i=0;i<6;i++)SoftBox("Book",x-.36f+i*.14f,.31f+j*.65f,2.60f,.105f,.30f+(i%3)*.065f,.28f,palette[(i+j)%5]);
            }
            Box("Poster",x,2.25f,3.38f,.8f,.65f,.035f,white);
            Label("Poster text",side<0?"1  2  3\n4  5  6":"YOU\nCAN DO IT!",new Vector3(x,2.25f,3.34f),.18f,new Color(.12f,.30f,.40f));
            SoftBox("Student desk",side*2.2f,.74f,1.35f,1.05f,.10f,.75f,wood);
            for(int i=0;i<4;i++)Box("Desk leg",side*2.2f+(i%2==0?-.43f:.43f),.36f,1.35f+(i<2?-.28f:.28f),.07f,.72f,.07f,navy);
            SoftBox("Chair seat",side*2.2f,.44f,.70f,.55f,.09f,.52f,palette[side<0?1:0]);
            SoftBox("Chair back",side*2.2f,.75f,.43f,.55f,.52f,.07f,palette[side<0?1:0]);
            for(int i=0;i<4;i++)Box("Chair leg",side*2.2f+(i%2==0?-.21f:.21f),.21f,.70f+(i<2?-.19f:.19f),.055f,.42f,.055f,navy);
        }
        for(int i=0;i<9;i++){float x=-2.8f+i*.7f;if(i!=4){var flag=SoftBox("Bunting",x,2.91f,3.36f,.32f,.18f,.035f,palette[i%5],null,false,.015f);flag.transform.localRotation=Quaternion.Euler(0,0,i%2==0?8:-8);}}
        for(int i=0;i<3;i++){
            Box("Window frame",-3.41f,1.88f,-.65f+i*1.35f,.07f,1.25f,1.12f,white);
            Box("Window glass",-3.36f,1.88f,-.65f+i*1.35f,.04f,1.08f,.95f,sky,null,false);
            Box("Window divider",-3.32f,1.88f,-.65f+i*1.35f,.04f,.045f,.95f,white,null,false);
        }
        Decorate(wood,cream,navy,white,green,palette);
        // A ray-selectable board button; its label is on the front surface.
        var startObject=SoftBox("Start game button",0,1.16f,3.12f,.80f,.22f,.12f,teal);
        var startButton=startObject.AddComponent<XRSimpleInteractable>();
        var startLabel=Label("Start label","START",new Vector3(0,1.16f,3.051f),.18f,Color.white);
        int workstationStart=room.childCount;
        // Player workstation: original geometry is uniformly reduced below.
        SoftBox("Activity table",0,.84f,.80f,2.55f,.12f,1.10f,cream);
        for(int i=0;i<4;i++)SoftBox("Table leg",(i%2==0?-1.12f:1.12f),.40f,(i<2?.36f:1.24f),.10f,.80f,.10f,navy);
        SoftBox("Dice tray",-.56f,.912f,.77f,.83f,.024f,.61f,mint);
        SoftBox("Tray left",-.98f,.975f,.77f,.045f,.12f,.62f,teal);SoftBox("Tray right",-.14f,.975f,.77f,.045f,.12f,.62f,teal);
        SoftBox("Tray back",-.56f,.975f,1.08f,.86f,.12f,.045f,teal);SoftBox("Tray front",-.56f,.965f,.46f,.86f,.10f,.045f,teal);
        // Moderate bounce and reduced friction, applied to dice and tray.
        string physicsPath=Folder+"/Materials/LightDice.physicsMaterial";
        var bounce=AssetDatabase.LoadAssetAtPath<PhysicsMaterial>(physicsPath);
        if(!bounce){bounce=new PhysicsMaterial("Light Dice");AssetDatabase.CreateAsset(bounce,physicsPath);}
        bounce.dynamicFriction=.24f;bounce.staticFriction=.30f;bounce.bounciness=.38f;
        bounce.frictionCombine=PhysicsMaterialCombine.Minimum;bounce.bounceCombine=PhysicsMaterialCombine.Maximum;EditorUtility.SetDirty(bounce);
        foreach(var c in room.GetComponentsInChildren<Collider>())if(c.gameObject.name=="Dice tray" || c.gameObject.name.StartsWith("Tray "))c.sharedMaterial=bounce;
        var dice=new RSSDie[2];
        Vector3[] normals={Vector3.up,Vector3.right,Vector3.forward,Vector3.back,Vector3.left,Vector3.down};
        for(int i=0;i<2;i++){
            var home=new Vector3(-.77f+i*.36f,1.04f,.77f);var g=Empty("Die "+(i+1),home);SoftBox("Die body",0,0,0,.145f,.145f,.145f,i==0?white:yellow,g.transform);
            foreach(var c in g.GetComponentsInChildren<Collider>())c.sharedMaterial=bounce;
            var rb=g.AddComponent<Rigidbody>();rb.mass=.035f;rb.linearDamping=.02f;rb.angularDamping=.04f;rb.collisionDetectionMode=CollisionDetectionMode.ContinuousDynamic;
            var grab=g.AddComponent<XRGrabInteractable>();var die=g.AddComponent<RSSDie>();die.body=rb;die.grab=grab;die.home=home;die.faces=new Transform[6];
            for(int f=0;f<6;f++){
                var marker=Empty("Face "+(f+1),normals[f]*.075f,g.transform);marker.transform.localRotation=Quaternion.LookRotation(normals[f],Mathf.Abs(normals[f].y)>.5f?Vector3.forward:Vector3.up);die.faces[f]=marker.transform;
                var num=Label("Number",(f+1).ToString(),Vector3.zero,.12f,new Color(.1f,.2f,.28f),marker.transform);num.transform.localRotation=Quaternion.Euler(0,180,0);
            }
            dice[i]=die;
        }
        var trayInstruction=Label("Tray instruction","ROLL BOTH DICE",new Vector3(-.56f,.928f,.99f),.095f,new Color(.1f,.25f,.35f));
        trayInstruction.transform.localRotation=Quaternion.Euler(90,0,0);
        // Two copies of 0–9, arranged in four rows of five.
        var digits=new RSSDigit[20];
        for(int i=0;i<20;i++){
            int value=i%10;
            var home=new Vector3(.01f+(i%5)*.18f,.956f,.63f+(i/5)*.18f);var g=Empty("Answer block "+value+" copy "+(i/10+1),home);
            SoftBox("Puzzle tile",0,0,0,.13f,.075f,.13f,palette[i%5],g.transform);
            Shape("Puzzle tab",PrimitiveType.Cylinder,new Vector3(.072f,0,0),new Vector3(.055f,.037f,.055f),palette[i%5],g.transform);
            var num=Label("Number",value.ToString(),new Vector3(0,.041f,0),.13f,new Color(.08f,.16f,.25f),g.transform);num.transform.localRotation=Quaternion.Euler(90,0,0);
            var rb=g.AddComponent<Rigidbody>();rb.mass=.08f;var grab=g.AddComponent<XRGrabInteractable>();grab.useDynamicAttach=false;
            var digit=g.AddComponent<RSSDigit>();digit.value=value;digit.home=home;digit.body=rb;digit.grab=grab;digits[i]=digit;
        }
        var tensSocket=MakeSlot("Tens",.28f,.43f,navy,white,teal);
        var socket=MakeSlot("Ones",.54f,.43f,navy,white,teal);
        var solve=Button("Solve button","SOLVE",.85f,.39f,teal);
        // Vertical operator wheel, user selects its hub to spin.
        SoftBox("Wheel stand",.98f,1.12f,1.27f,.09f,.44f,.12f,navy);
        var pivot=Empty("Wheel pivot",new Vector3(.98f,1.48f,1.24f));
        var disc=Shape("Wheel disc",PrimitiveType.Cylinder,Vector3.zero,new Vector3(.65f,.036f,.65f),navy,pivot.transform,false);disc.transform.localRotation=Quaternion.Euler(90,0,0);
        string[] ops={"+","−","×","÷"};
        for(int i=0;i<4;i++){
            var sector=Empty("Operator "+ops[i],Vector3.zero,pivot.transform);sector.transform.localRotation=Quaternion.Euler(0,0,90*i);
            WheelSector(sector.transform,palette[i]);
            Label("Operator symbol",ops[i],new Vector3(0,.19f,-.047f),.23f,new Color(.10f,.22f,.31f),sector.transform);
        }
        var hub=Shape("Spin hub",PrimitiveType.Sphere,new Vector3(.98f,1.48f,1.15f),new Vector3(.17f,.17f,.10f),teal);var spin=hub.AddComponent<XRSimpleInteractable>();
        var wheelResult=Label("Wheel result","?",new Vector3(.98f,1.48f,1.094f),.14f,Color.white);

        Label("Pointer","▼",new Vector3(.98f,1.82f,1.16f),.18f,new Color(.8f,.15f,.12f));
        // Scale individual roots, not the XR rig or classroom. Keep Rigidbody parents unscaled.
        const float workstationScale=.85f;
        for(int i=workstationStart;i<room.childCount;i++){
            var t=room.GetChild(i);t.localPosition*=workstationScale;t.localScale*=workstationScale;
        }
        foreach(var d in dice){d.home=d.transform.position;d.trayScale=workstationScale;}
        foreach(var d in digits)d.home=d.transform.position;
        var lamp=Empty("Classroom Light",new Vector3(0,3,0));lamp.transform.rotation=Quaternion.Euler(45,-25,0);var light=lamp.AddComponent<Light>();light.type=LightType.Directional;light.intensity=1.15f;light.shadows=LightShadows.Soft;
        RenderSettings.ambientLight=new Color(.65f,.65f,.65f);
        RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Flat;
        textMaterial.mainTexture=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf").material.mainTexture;
        var game=Empty("Game Manager",Vector3.zero).AddComponent<RSSChallengeGame>();game.dice=dice;game.digits=digits;game.socket=socket;game.tensSocket=tensSocket;game.solveButton=solve;game.startButton=startButton;game.startLabel=startLabel;game.spinButton=spin;game.board=board;game.feedback=feedback;game.scoreText=score;game.wheelResult=wheelResult;game.wheel=pivot.transform;game.trayInstruction=trayInstruction;
        EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();Selection.activeGameObject=room.gameObject;
        EditorUtility.DisplayDialog("Classroom built","Saved new scene at "+path+". Check the XR rig and enter Play Mode. Original template scene was not replaced.","OK");
    }
}
