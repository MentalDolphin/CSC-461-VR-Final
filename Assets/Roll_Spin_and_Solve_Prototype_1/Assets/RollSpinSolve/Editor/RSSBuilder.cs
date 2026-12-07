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
    static Material Mat(string name, string hex){
        string path=Folder+"/Materials/"+name+".mat";
        var m=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(m)return m;
        var shader=Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        m=new Material(shader); ColorUtility.TryParseHtmlString("#"+hex,out Color c);m.color=c;AssetDatabase.CreateAsset(m,path);return m;
    }
    static GameObject Shape(string n, PrimitiveType type, Vector3 pos, Vector3 scale, Material m, Transform parent=null, bool collision=true){
        var g=GameObject.CreatePrimitive(type);g.name=n;g.transform.SetParent(parent?parent:room,false);g.transform.localPosition=pos;g.transform.localScale=scale;g.GetComponent<Renderer>().sharedMaterial=m;
        if(!collision)Object.DestroyImmediate(g.GetComponent<Collider>());return g;
    }
    static GameObject Box(string n,float x,float y,float z,float w,float h,float d,Material m,Transform p=null,bool col=true)=>Shape(n,PrimitiveType.Cube,new Vector3(x,y,z),new Vector3(w,h,d),m,p,col);
    static TextMesh Label(string n,string value,Vector3 pos,float size,Color color,Transform parent=null){
        var g=new GameObject(n);g.transform.SetParent(parent?parent:room,false);g.transform.localPosition=pos;
        var t=g.AddComponent<TextMesh>();t.text=value;t.fontSize=80;t.characterSize=size/8;t.anchor=TextAnchor.MiddleCenter;t.alignment=TextAlignment.Center;t.color=color;
        t.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");g.GetComponent<MeshRenderer>().sharedMaterial=t.font.material;return t;
    }
    static GameObject Empty(string n,Vector3 pos,Transform p=null){var g=new GameObject(n);g.transform.SetParent(p?p:room,false);g.transform.localPosition=pos;return g;}
    static XRSimpleInteractable Button(string n,string label,float x,float z,Material m){
        var g=Box(n,x,.94f,z,.19f,.075f,.13f,m);var t=Label(n+" label",label,new Vector3(x,.981f,z),.115f,Color.white);t.transform.localRotation=Quaternion.Euler(90,0,0);return g.AddComponent<XRSimpleInteractable>();
    }
    [MenuItem("Roll Spin Solve/Build Classroom")]
    public static void Build(){
        var scene=SceneManager.GetActiveScene();
        var origin=Object.FindFirstObjectByType<XROrigin>();
        if(!origin){EditorUtility.DisplayDialog("XR Origin required","Open your working VR template scene (with XR Origin) before running this builder.","OK");return;}
        if(scene.path.StartsWith(Folder+"/Scenes/")){EditorUtility.DisplayDialog("Use the original template","Open your original VR scene before generating another copy.","OK");return;}
        if(!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
        Directory.CreateDirectory(Folder+"/Materials");Directory.CreateDirectory(Folder+"/Scenes");AssetDatabase.Refresh();
        string path=AssetDatabase.GenerateUniqueAssetPath(Folder+"/Scenes/RollSpinSolve.unity");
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
        Box("Board frame",0,1.83f,3.36f,4.45f,1.65f,.16f,wood);
        Box("Chalkboard",0,1.83f,3.25f,4.22f,1.43f,.08f,green);
        Label("Title","ROLL, SPIN, AND SOLVE!",new Vector3(0,2.39f,3.19f),.32f,new Color(1,.87f,.42f));
        var board=Label("Problem","",new Vector3(0,1.92f,3.19f),.53f,Color.white);
        var feedback=Label("Feedback","",new Vector3(0,1.48f,3.19f),.23f,Color.white);
        var score=Label("Score","",new Vector3(0,1.19f,3.19f),.18f,new Color(1,.87f,.42f));
        Box("Chalk ledge",0,1.02f,3.12f,4.3f,.08f,.28f,wood);
        for(int i=0;i<4;i++)Box("Chalk",-.3f+i*.2f,1.08f,3.05f,.13f,.035f,.035f,palette[i]);
        // Classroom furniture and decorations.
        for(int side=-1;side<=1;side+=2){
            float x=side*2.65f;
            Box("Bookcase back",x,.85f,2.91f,.9f,1.7f,.12f,wood);
            for(int j=0;j<3;j++){
                Box("Shelf",x,.12f+j*.65f,2.65f,.95f,.09f,.52f,wood);
                for(int i=0;i<6;i++)Box("Book",x-.36f+i*.14f,.31f+j*.65f,2.60f,.105f,.30f+(i%3)*.065f,.28f,palette[(i+j)%5]);
            }
            Box("Poster",x,2.25f,3.38f,.8f,.65f,.035f,white);
            Label("Poster text",side<0?"1  2  3\n4  5  6":"YOU\nCAN DO IT!",new Vector3(x,2.25f,3.34f),.18f,new Color(.12f,.30f,.40f));
            Box("Student desk",side*2.2f,.74f,1.35f,1.05f,.10f,.75f,wood);
            for(int i=0;i<4;i++)Box("Desk leg",side*2.2f+(i%2==0?-.43f:.43f),.36f,1.35f+(i<2?-.28f:.28f),.07f,.72f,.07f,navy);
            Box("Chair seat",side*2.2f,.44f,.70f,.55f,.09f,.52f,palette[side<0?1:0]);
            Box("Chair back",side*2.2f,.75f,.43f,.55f,.52f,.07f,palette[side<0?1:0]);
            for(int i=0;i<4;i++)Box("Chair leg",side*2.2f+(i%2==0?-.21f:.21f),.21f,.70f+(i<2?-.19f:.19f),.055f,.42f,.055f,navy);
        }
        for(int i=0;i<9;i++){float x=-2.8f+i*.7f;Box("Bunting",x,2.91f,3.36f,.40f,.25f,.035f,palette[i%5],null,false);}
        for(int i=0;i<3;i++){
            Box("Window frame",-3.41f,1.88f,-.65f+i*1.35f,.07f,1.25f,1.12f,white);
            Box("Window glass",-3.36f,1.88f,-.65f+i*1.35f,.04f,1.08f,.95f,sky,null,false);
            Box("Window divider",-3.32f,1.88f,-.65f+i*1.35f,.04f,.045f,.95f,white,null,false);
        }
        // Player workstation: near edge z=.30, top y=.90.
        Box("Activity table",0,.84f,.73f,2.12f,.12f,.86f,cream);
        for(int i=0;i<4;i++)Box("Table leg",(i%2==0?-.91f:.91f),.40f,(i<2?.40f:1.06f),.10f,.80f,.10f,navy);
        Box("Dice tray",-.56f,.912f,.77f,.83f,.024f,.61f,mint);
        Box("Tray left",-.98f,.975f,.77f,.045f,.12f,.62f,teal);Box("Tray right",-.14f,.975f,.77f,.045f,.12f,.62f,teal);
        Box("Tray back",-.56f,.975f,1.08f,.86f,.12f,.045f,teal);Box("Tray front",-.56f,.965f,.46f,.86f,.10f,.045f,teal);
        var dice=new RSSDie[2];
        Vector3[] normals={Vector3.up,Vector3.right,Vector3.forward,Vector3.back,Vector3.left,Vector3.down};
        for(int i=0;i<2;i++){
            var home=new Vector3(-.77f+i*.36f,1.04f,.77f);var g=Empty("Die "+(i+1),home);Box("Die body",0,0,0,.145f,.145f,.145f,i==0?white:yellow,g.transform);
            var rb=g.AddComponent<Rigidbody>();rb.mass=.10f;rb.collisionDetectionMode=CollisionDetectionMode.ContinuousDynamic;
            var grab=g.AddComponent<XRGrabInteractable>();var die=g.AddComponent<RSSDie>();die.body=rb;die.grab=grab;die.home=home;die.faces=new Transform[6];
            for(int f=0;f<6;f++){
                var marker=Empty("Face "+(f+1),normals[f]*.075f,g.transform);marker.transform.localRotation=Quaternion.LookRotation(normals[f],Mathf.Abs(normals[f].y)>.5f?Vector3.forward:Vector3.up);die.faces[f]=marker.transform;
                var num=Label("Number",(f+1).ToString(),Vector3.zero,.12f,new Color(.1f,.2f,.28f),marker.transform);num.transform.localRotation=Quaternion.Euler(0,180,0);
            }
            dice[i]=die;
        }
        Label("Tray instruction","ROLL BOTH DICE",new Vector3(-.56f,1.18f,1.08f),.12f,new Color(.1f,.25f,.35f));
        // Number tiles, arranged in a 3 x 3 grid on the right.
        var digits=new RSSDigit[9];
        for(int i=0;i<9;i++){
            var home=new Vector3(.29f+(i%3)*.17f,.956f,.48f+(i/3)*.17f);var g=Empty("Answer block "+(i+1),home);
            Box("Puzzle tile",0,0,0,.13f,.075f,.13f,palette[i%5],g.transform);
            Shape("Puzzle tab",PrimitiveType.Cylinder,new Vector3(.072f,0,0),new Vector3(.055f,.037f,.055f),palette[i%5],g.transform);
            var num=Label("Number",(i+1).ToString(),new Vector3(0,.039f,0),.13f,new Color(.08f,.16f,.25f),g.transform);num.transform.localRotation=Quaternion.Euler(90,0,0);
            var rb=g.AddComponent<Rigidbody>();rb.mass=.08f;var grab=g.AddComponent<XRGrabInteractable>();grab.useDynamicAttach=false;
            var digit=g.AddComponent<RSSDigit>();digit.value=i+1;digit.home=home;digit.body=rb;digit.grab=grab;digits[i]=digit;
        }
        Box("Answer slot base",.84f,.913f,.65f,.23f,.025f,.23f,navy);
        Box("Slot inset",.84f,.928f,.65f,.15f,.012f,.15f,white,null,false);
        var sg=Empty("Answer Socket",new Vector3(.84f,.976f,.65f));var trigger=sg.AddComponent<BoxCollider>();trigger.size=new Vector3(.18f,.18f,.18f);trigger.isTrigger=true;
        var socket=sg.AddComponent<RSSAnswerSocket>();socket.showInteractableHoverMeshes=false;
        var attach=Empty("Attach",Vector3.zero,sg.transform);socket.attachTransform=attach.transform;
        var slotLabel=Label("Slot label","ANSWER",new Vector3(.84f,.905f,.83f),.10f,new Color(.1f,.25f,.35f));slotLabel.transform.localRotation=Quaternion.Euler(90,0,0);
        var solve=Button("Solve button","SOLVE",.81f,.39f,teal);var next=Button("Next button","NEXT",.03f,.39f,purple);
        // Vertical operator wheel, user selects its hub to spin.
        Box("Wheel stand",.72f,1.12f,1.05f,.09f,.44f,.12f,navy);
        var pivot=Empty("Wheel pivot",new Vector3(.72f,1.48f,1.02f));
        var disc=Shape("Wheel disc",PrimitiveType.Cylinder,Vector3.zero,new Vector3(.65f,.036f,.65f),navy,pivot.transform,false);disc.transform.localRotation=Quaternion.Euler(90,0,0);
        string[] ops={"+","−","×","÷"};
        for(int i=0;i<4;i++){
            var sector=Empty("Operator "+ops[i],Vector3.zero,pivot.transform);sector.transform.localRotation=Quaternion.Euler(0,0,90*i);
            Shape("Operator panel",PrimitiveType.Cylinder,new Vector3(0,.19f,-.045f),new Vector3(.22f,.018f,.22f),palette[i],sector.transform,false).transform.localRotation=Quaternion.Euler(90,0,0);
            Label("Operator symbol",ops[i],new Vector3(0,.19f,-.068f),.23f,Color.white,sector.transform);
        }
        var hub=Shape("Spin hub",PrimitiveType.Sphere,new Vector3(.72f,1.48f,.93f),new Vector3(.17f,.17f,.10f),teal);var spin=hub.AddComponent<XRSimpleInteractable>();
        var wheelResult=Label("Wheel result","?",new Vector3(.72f,1.48f,.874f),.14f,Color.white);
        Label("Spin instruction","SELECT HUB TO SPIN",new Vector3(.72f,1.91f,1.02f),.10f,new Color(.13f,.25f,.35f));
        Label("Pointer","▼",new Vector3(.72f,1.82f,.94f),.18f,new Color(.8f,.15f,.12f));
        var lamp=Empty("Classroom Light",new Vector3(0,3,0));lamp.transform.rotation=Quaternion.Euler(45,-25,0);var light=lamp.AddComponent<Light>();light.type=LightType.Directional;light.intensity=1.15f;light.shadows=LightShadows.Soft;
        RenderSettings.ambientLight=new Color(.55f,.55f,.55f);
        var game=Empty("Game Manager",Vector3.zero).AddComponent<RSSGame>();game.dice=dice;game.digits=digits;game.socket=socket;game.solveButton=solve;game.nextButton=next;game.spinButton=spin;game.board=board;game.feedback=feedback;game.scoreText=score;game.wheelResult=wheelResult;game.wheel=pivot.transform;
        EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();Selection.activeGameObject=room.gameObject;
        EditorUtility.DisplayDialog("Classroom built","Saved new scene at "+path+". Check the XR rig and enter Play Mode. Original template scene was not replaced.","OK");
    }
}
