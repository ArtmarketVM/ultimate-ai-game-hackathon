using UnityEngine;

namespace Train
{
    public sealed partial class TrainGame : MonoBehaviour
    {
        public Rules rules = new Rules();
        public bool autoChase = true;
        Round round;
        int selected;
        bool running;
        readonly Vector2[] move = new Vector2[3];
        readonly bool[] help = new bool[3];
        string notice;
        float until;
        void Awake() => ResetGame();
        void ResetGame()
        {
            round = new Round(rules);
            selected=0;
            running=false;
            notice="";
            round.Changed += (kind,actor,target) => {
                until=Time.time+2;
                if(kind==Change.Caught)
                {
                    notice="Passenger "+target+" caught";
                    if(selected==target-1) selected=1-selected;
                }
                if(kind==Change.Rescued) notice="Rescue!  "+actor+" -> "+target;
            };
        }
        void Update()
        {
            if(Input.GetKeyDown(KeyCode.R)) ResetGame();
            if(Input.GetKeyDown(KeyCode.Space) && round.Result==Outcome.Playing) running=!running;
            for(int i=0;i<3;i++)
                if(Input.GetKeyDown((KeyCode)((int)KeyCode.Alpha1+i)) && !round.Players[i].Caught) selected=i;
        }
        Vector2 Pursuit()
        {
            var g=round.Players[2].Position;
            Pawn target=null;
            foreach(var p in round.Players)
                if(p.Role==Role.Passenger && !p.Caught && p.Shield<=0 &&
                   (target==null || (p.Position-g).sqrMagnitude<(target.Position-g).sqrMagnitude)) target=p;
            if(target==null) return Vector2.zero;
            var t=target.Position;
            // Route via the central aisle before entering a different seating bay.
            bool barrier=false;
            foreach(var seat in Round.Seats)
                if(seat.center.x>Mathf.Min(g.x,t.x) && seat.center.x<Mathf.Max(g.x,t.x)) barrier=true;
            if(barrier && (g.y<110 || g.y>230)) return new Vector2(0,170-g.y);
            if(barrier) return new Vector2(t.x-g.x,170-g.y);
            return t-g;
        }
        void FixedUpdate()
        {
            if(!running || round.Result!=Outcome.Playing) return;
            for(int i=0;i<3;i++)
            {
                move[i]=Vector2.zero;
                help[i]=i==selected && Input.GetKey(KeyCode.E);
            }
            move[selected]=new Vector2(
                (Input.GetKey(KeyCode.D)||Input.GetKey(KeyCode.RightArrow)?1:0)-(Input.GetKey(KeyCode.A)||Input.GetKey(KeyCode.LeftArrow)?1:0),
                (Input.GetKey(KeyCode.S)||Input.GetKey(KeyCode.DownArrow)?1:0)-(Input.GetKey(KeyCode.W)||Input.GetKey(KeyCode.UpArrow)?1:0));
            if(selected!=2 && autoChase) move[2]=Pursuit();
            round.Step(Time.fixedDeltaTime,move,help);
        }
    }
}
