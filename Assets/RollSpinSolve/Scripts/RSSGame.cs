using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

public class RSSGame : MonoBehaviour
{
    public RSSDie[] dice;
    public RSSDigit[] digits;
    public XRSocketInteractor socket, tensSocket;
    public XRSimpleInteractable solveButton, nextButton, spinButton;
    public TextMesh board, feedback, scoreText, wheelResult;
    public Transform wheel;
    int a,b,answer,score,op;
    bool ready, spinning, solved;
    float spinTime, startAngle, targetAngle;
    readonly string[] operators = { "+", "−", "×", "÷" };
    void Start() {
        solveButton.selectEntered.AddListener(_ => Solve());
        nextButton.selectEntered.AddListener(_ => ResetRound());
        spinButton.selectEntered.AddListener(_ => Spin());
        ResetRound();
    }
    void Update() {
        if (!ready && !spinning && dice[0].HasResult && dice[1].HasResult) {
            feedback.text = "Great roll! Spin the wheel.";
            board.text = dice[0].Value + "  ?  " + dice[1].Value + "  =  ?";
        }
        if (!ready && !spinning && (!dice[0].HasResult || !dice[1].HasResult)) {
            board.text = "ROLL  •  SPIN  •  SOLVE";
        }
        if (spinning) {
            spinTime += Time.deltaTime;
            float t = Mathf.Clamp01(spinTime / 2.5f);
            wheel.localRotation = Quaternion.Euler(0,0,Mathf.Lerp(startAngle,targetAngle,1-Mathf.Pow(1-t,3)));
            if(t >= 1) { spinning=false; ready=true; MakeProblem(); }
        }
    }
    public void Spin() {
        if (spinning || ready) return;
        if (!dice[0].HasResult || !dice[1].HasResult) { feedback.text="Roll both dice first!"; return; }
        a=dice[0].Value; b=dice[1].Value;
        // Prototype 2 accepts 0–36; older scenes retain their original single-digit rules.
        var valid = new System.Collections.Generic.List<int>();
        if(tensSocket || a+b<=9) valid.Add(0);
        if(tensSocket || a!=b) valid.Add(1);
        if(tensSocket || a*b<=9) valid.Add(2);
        if(Mathf.Max(a,b)%Mathf.Min(a,b)==0) valid.Add(3);
        if(valid.Count==0) { feedback.text="Try rolling the dice again!"; return; }
        op=valid[Random.Range(0,valid.Count)];
        foreach(var d in dice) d.Lock();
        startAngle=wheel.localEulerAngles.z;
        targetAngle=startAngle+1080+Mathf.Repeat(-op*90-startAngle,360);
        spinTime=0; spinning=true; feedback.text="Spinning...";
    }
    void MakeProblem() {
        if((op==1 || op==3) && a<b) (a,b)=(b,a);
        answer=op==0?a+b:op==1?a-b:op==2?a*b:a/b;
        board.text=$"{a}  {operators[op]}  {b}  =  ?";
        wheelResult.text=operators[op];
        feedback.text=tensSocket ? "Use ONES for one digit.\nUse TENS + ONES for two." : "Place a number in the slot.\nThen press SOLVE!";
    }
    public void Solve() {
        if(!ready) { feedback.text="Roll both dice and spin first!"; return; }
        if(solved) { feedback.text="Press NEXT to play again."; return; }
        if(!socket.hasSelection) { feedback.text="Put a number in the ONES slot."; return; }
        var digit=socket.interactablesSelected[0].transform.GetComponent<RSSDigit>();
        if(digit==null) return;
        int entered=digit.value;
        if(tensSocket && tensSocket.hasSelection){
            var tens=tensSocket.interactablesSelected[0].transform.GetComponent<RSSDigit>();
            if(tens==null)return;
            if(tens.value==0){feedback.text="Leave TENS empty for one digit.";return;}
            entered+=10*tens.value;
        }
        if(entered==answer) { solved=true; score++; board.text=$"{a}  {operators[op]}  {b}  =  {answer}"; feedback.text="Correct! Great job!\nPress NEXT for another round."; scoreText.text="Stars: "+score; }
        else feedback.text="Not quite. Try another number!";
    }
    public void ResetRound() {
        ready=false; spinning=false; solved=false;
        // Cancel socket/hand selections before returning pieces to their homes.
        socket.socketActive=false;
        if(tensSocket)tensSocket.socketActive=false;
        foreach(var d in digits) d.ResetPiece();
        foreach(var d in dice) d.ResetDie();
        socket.socketActive=true;
        if(tensSocket)tensSocket.socketActive=true;
        wheel.localRotation=Quaternion.identity; wheelResult.text="?";
        board.text="ROLL  •  SPIN  •  SOLVE"; feedback.text="Pick up and roll both dice."; scoreText.text="Stars: "+score;
    }
}
