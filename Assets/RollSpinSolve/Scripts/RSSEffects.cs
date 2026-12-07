using System.Collections;
using UnityEngine;

// Runtime-only effects: no scene edits, external audio or material assets required.
public class RSSEffects : MonoBehaviour
{
    AudioSource cues, wheelAudio;
    AudioClip correct, wrong, win, lose, click, spin;
    ParticleSystem confetti;
    Material confettiMaterial;
    [Range(0,1)] public float volume = .45f;
    const int Rate = 22050;
    void Awake(){
        cues = gameObject.AddComponent<AudioSource>(); cues.playOnAwake=false; cues.spatialBlend=0;
        wheelAudio=gameObject.AddComponent<AudioSource>(); wheelAudio.playOnAwake=false; wheelAudio.spatialBlend=0;
        correct=Tune("Correct",new[]{523.25f,659.25f,783.99f},.12f);
        wrong=Tune("Try again",new[]{392f,329.63f,261.63f},.17f);
        win=Tune("Victory",new[]{523.25f,659.25f,783.99f,1046.5f,783.99f,1046.5f},.17f);
        lose=Tune("Restart",new[]{440f,349.23f,293.66f},.22f);
        click=Tune("Puzzle click",new[]{1250f,780f},.035f);
        spin=SpinClip();
    }
    AudioClip Tune(string name,float[] notes,float length){
        int n=Mathf.RoundToInt(length*Rate);float[] data=new float[n*notes.Length];
        for(int j=0;j<notes.Length;j++)for(int i=0;i<n;i++){
            float t=(float)i/Rate;float env=Mathf.Min(1,t/.008f)*Mathf.Clamp01((length-t)/.045f)*Mathf.Exp(-3*t/length);
            float p=2*Mathf.PI*notes[j]*t;data[j*n+i]=.45f*env*(Mathf.Sin(p)+.22f*Mathf.Sin(2*p));
        }
        var clip=AudioClip.Create(name,data.Length,1,Rate,false);clip.SetData(data,0);return clip;
    }
    AudioClip SpinClip(){
        float[] data=new float[2*Rate];var rng=new System.Random(42);
        // Tick timing follows the existing cubic ease-out wheel animation.
        for(int k=0;k<36;k++){
            float t=2*(1-Mathf.Pow(1-k/36f,1f/3f));int start=(int)(t*Rate);
            for(int i=0;i<.025f*Rate && start+i<data.Length;i++){
                float s=(float)i/Rate;data[start+i]+=.24f*Mathf.Exp(-s*160)*(.6f*(float)(rng.NextDouble()*2-1)+.4f*Mathf.Sin(2*Mathf.PI*1050*s));
            }
        }
        var clip=AudioClip.Create("Wheel ticks",data.Length,1,Rate,false);clip.SetData(data,0);return clip;
    }
    public void Answer(bool right){cues.PlayOneShot(right?correct:wrong,volume);}
    public void Click(){cues.PlayOneShot(click,volume*.65f);}
    public void Spin(){wheelAudio.Stop();wheelAudio.clip=spin;wheelAudio.volume=volume*.8f;wheelAudio.Play();}
    public void End(bool won,Transform board){cues.PlayOneShot(won?win:lose,volume);if(won)Celebrate(board);}
    public void Clear(){wheelAudio.Stop();cues.Stop();if(confetti)confetti.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);}
    void Celebrate(Transform board){
        if(!confetti){
            var go=new GameObject("Victory confetti");go.transform.SetParent(transform,false);
            confetti=go.AddComponent<ParticleSystem>();confetti.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            var main=confetti.main;main.loop=false;main.duration=1;main.startLifetime=new ParticleSystem.MinMaxCurve(2f,3.2f);main.startSpeed=new ParticleSystem.MinMaxCurve(.7f,2f);main.startSize=new ParticleSystem.MinMaxCurve(.035f,.075f);main.gravityModifier=.35f;main.maxParticles=180;main.simulationSpace=ParticleSystemSimulationSpace.World;
            main.startRotation=new ParticleSystem.MinMaxCurve(0,6.28f);
            var grad=new Gradient();grad.SetKeys(new[]{new GradientColorKey(new Color(1,.3f,.4f),0),new GradientColorKey(Color.yellow,.25f),new GradientColorKey(Color.cyan,.5f),new GradientColorKey(new Color(.5f,.3f,1),.75f),new GradientColorKey(Color.green,1)},new[]{new GradientAlphaKey(1,0),new GradientAlphaKey(1,1)});
            main.startColor=new ParticleSystem.MinMaxGradient(grad){mode=ParticleSystemGradientMode.RandomColor};
            var emission=confetti.emission;emission.rateOverTime=0;emission.SetBursts(new[]{new ParticleSystem.Burst(0, (short)100),new ParticleSystem.Burst(.4f,(short)60)});
            var shape=confetti.shape;shape.shapeType=ParticleSystemShapeType.Box;shape.scale=new Vector3(2.3f,.12f,.25f);
            var rotation=confetti.rotationOverLifetime;rotation.enabled=true;rotation.z=new ParticleSystem.MinMaxCurve(-4,4);
            var renderer=go.GetComponent<ParticleSystemRenderer>();renderer.renderMode=ParticleSystemRenderMode.Mesh;
            // Small flat colored squares. URP particle shader handles vertex colors.
            var mesh=new Mesh{name="RSS confetti quad"};mesh.vertices=new[]{new Vector3(-.5f,-.3f,0),new Vector3(.5f,-.3f,0),new Vector3(.5f,.3f,0),new Vector3(-.5f,.3f,0)};mesh.uv=new[]{Vector2.zero,Vector2.right,Vector2.one,Vector2.up};mesh.triangles=new[]{0,2,1,0,3,2,0,1,2,0,2,3};mesh.RecalculateBounds();mesh.RecalculateNormals();renderer.mesh=mesh;
            var shader=Shader.Find("Universal Render Pipeline/Particles/Unlit");if(!shader)shader=Shader.Find("Particles/Standard Unlit");
            if(!shader || !shader.isSupported){go.SetActive(false);return;}
            confettiMaterial=new Material(shader);renderer.sharedMaterial=confettiMaterial;
        }
        if(!confetti.gameObject.activeSelf)return;
        confetti.transform.position=board.position+Vector3.up*.75f-Vector3.forward*.3f;confetti.transform.rotation=Quaternion.Euler(90,0,0);confetti.Play();
    }
    void OnDestroy(){if(confettiMaterial)Destroy(confettiMaterial);foreach(var clip in new[]{correct,wrong,win,lose,click,spin})if(clip)Destroy(clip);if(confetti){var r=confetti.GetComponent<ParticleSystemRenderer>();if(r && r.mesh)Destroy(r.mesh);}}
}
