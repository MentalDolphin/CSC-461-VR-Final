using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

// Prototype 3: button callbacks only queue requests; all transitions run outside XR events.
public class RSSChallengeGame : MonoBehaviour
{
    public RSSDie[] dice;
    public RSSDigit[] digits;
    public XRSocketInteractor socket, tensSocket;
    public XRSimpleInteractable solveButton, startButton, spinButton;
    public TextMesh board, feedback, scoreText, wheelResult, startLabel, trayInstruction;
    public Transform wheel;
    enum Phase { Menu, Resetting, Roll, SpinReady, Spinning, Answer, Feedback, Finished }
    Phase phase;
    bool startRequested, spinRequested, solveRequested;
    int a,b,answer,op,correct,mistakes;
    float spinTime,startAngle,targetAngle;
    const int Goal=10, AllowedMistakes=1;
    readonly string[] operators={"+","−","×","÷"};
    RSSEffects effects;
    void Start(){
        effects=GetComponent<RSSEffects>();if(!effects)effects=gameObject.AddComponent<RSSEffects>();
        socket.selectEntered.AddListener(_=>{if(phase==Phase.Answer)effects.Click();});
        tensSocket.selectEntered.AddListener(_=>{if(phase==Phase.Answer)effects.Click();});
        startButton.selectEntered.AddListener(_=>startRequested=true);
        spinButton.selectEntered.AddListener(_=>spinRequested=true);
        solveButton.selectEntered.AddListener(_=>solveRequested=true);
        phase=Phase.Menu;
        ShowMenu("Ready to play?","Get 10 correct. One mistake allowed.","START");
    }
    static void Set(TextMesh t,string value){if(t && t.text!=value)t.text=value;}
    void ShowMenu(string message,string hint,string button){
        Set(board,message);Set(feedback,hint);Set(scoreText,phase==Phase.Menu?"":Progress());
        Set(startLabel,button);startButton.gameObject.SetActive(true);startLabel.gameObject.SetActive(true);
        trayInstruction.gameObject.SetActive(false);Set(wheelResult,"?");
    }
    string Progress()=>"Correct: "+correct+" / "+Goal+"     Mistakes: "+mistakes+" / "+AllowedMistakes;
    void Update(){
        bool start=startRequested, spin=spinRequested, solve=solveRequested;
        startRequested=spinRequested=solveRequested=false;
        if(start && (phase==Phase.Menu || phase==Phase.Finished)){
            effects.Clear();correct=mistakes=0;phase=Phase.Resetting;
            startButton.gameObject.SetActive(false);startLabel.gameObject.SetActive(false);
            Set(scoreText,Progress());Set(board,"");Set(feedback,"Get ready!");
            StartCoroutine(ResetObjects(false));return;
        }
        if(phase==Phase.Roll || phase==Phase.SpinReady){
            bool both=dice[0].HasResult && dice[1].HasResult;
            if(both && phase==Phase.Roll){phase=Phase.SpinReady;Set(board,dice[0].Value+"  ?  "+dice[1].Value+"  =  ?");Set(feedback,"Spin the wheel.");trayInstruction.gameObject.SetActive(false);}
            else if(!both && phase==Phase.SpinReady){ShowRoll();}
            if(spin && both){BeginSpin();return;}
        }
        if(phase==Phase.Spinning){
            spinTime+=Time.deltaTime;float t=Mathf.Clamp01(spinTime/2f);
            wheel.localRotation=Quaternion.Euler(0,0,Mathf.Lerp(startAngle,targetAngle,1-Mathf.Pow(1-t,3)));
            if(t>=1){phase=Phase.Answer;MakeProblem();}
        }
        if(solve && phase==Phase.Answer)CheckAnswer();
    }
    void ShowRoll(){phase=Phase.Roll;Set(board,"");Set(feedback,"");trayInstruction.gameObject.SetActive(true);Set(wheelResult,"?");}
    void BeginSpin(){
        a=dice[0].Value;b=dice[1].Value;
        var valid=new List<int>{0,1,2};if(Mathf.Max(a,b)%Mathf.Min(a,b)==0)valid.Add(3);
        op=valid[Random.Range(0,valid.Count)];phase=Phase.Spinning;
        foreach(var d in dice)d.Lock();
        startAngle=wheel.localEulerAngles.z;targetAngle=startAngle+1080+Mathf.Repeat(-op*90-startAngle,360);
        spinTime=0;effects.Spin();Set(feedback,"");
    }
    void MakeProblem(){
        if((op==1 || op==3) && a<b){int temp=a;a=b;b=temp;}
        answer=op==0?a+b:op==1?a-b:op==2?a*b:a/b;
        Set(board,$"{a}  {operators[op]}  {b}  =  ?");Set(wheelResult,operators[op]);
        Set(feedback,"Place your answer, then press Solve.");
    }
    static RSSDigit Selected(XRSocketInteractor s){return s && s.hasSelection && s.interactablesSelected.Count>0?s.interactablesSelected[0].transform.GetComponent<RSSDigit>():null;}
    void CheckAnswer(){
        var ones=Selected(socket);var tens=Selected(tensSocket);
        if(!ones){Set(feedback,"Put a number in ONES.");return;}
        if(tens && tens.value==0){Set(feedback,"Leave TENS empty for one digit.");return;}
        int entered=ones.value+(tens?10*tens.value:0);
        phase=Phase.Feedback; // block duplicate solve requests immediately
        bool right=entered==answer;
        if(right)correct++;else mistakes++;
        effects.Answer(right);
        Set(board,$"{a}  {operators[op]}  {b}  =  {answer}");
        Set(feedback,right?"Correct!":"Incorrect. You entered "+entered+".");Set(scoreText,Progress());
        StartCoroutine(ResetObjects(true));
    }
    IEnumerator ResetObjects(bool showFeedback){
        // Feedback stays on screen; do not mutate XR selection lists in selectEntered.
        if(showFeedback)yield return new WaitForSeconds(1.6f);
        phase=Phase.Resetting;
        socket.socketActive=false;tensSocket.socketActive=false;
        socket.enabled=false;tensSocket.enabled=false;
        foreach(var d in digits)d.grab.enabled=false;
        foreach(var d in dice)d.grab.enabled=false;
        yield return null; // let XR unregister/cancel selection before moving bodies
        foreach(var d in digits)d.ResetPiece();
        foreach(var d in dice)d.ResetDie();
        Physics.SyncTransforms();
        yield return null;
        socket.enabled=true;tensSocket.enabled=true;socket.socketActive=true;tensSocket.socketActive=true;
        wheel.localRotation=Quaternion.identity;Set(wheelResult,"?");
        if(correct>=Goal || mistakes>AllowedMistakes){
            phase=Phase.Finished;
            effects.End(correct>=Goal,board.transform);
            ShowMenu(correct>=Goal?"You Win!":"You Lose!",correct>=Goal?"Great work! Play again?":"Select Restart to try again.","RESTART");
        }else ShowRoll();
    }
}
