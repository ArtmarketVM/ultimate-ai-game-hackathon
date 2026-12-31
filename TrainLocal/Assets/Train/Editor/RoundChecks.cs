using UnityEngine;
namespace Train
{
    public static class RoundChecks
    {
        static void Check(bool ok,string name)
        {
            if(!ok) throw new System.Exception(name);
            Debug.Log("PASS "+name);
        }
        [UnityEditor.MenuItem("Train/Check rules")]
        public static void Run()
        {
            var d=new Vector2[3]; var h=new bool[3];
            var r=new Round(new Rules());
            int catches=0,saves=0,ends=0;
            r.Changed+=(kind,a,b)=>{
                if(kind==Change.Caught && a==3) catches++;
                if(kind==Change.Rescued && a==2 && b==1) saves++;
                if(kind==Change.Finished) ends++;
            };
            void Tick(int count){for(int i=0;i<count;i++) r.Step(.02f,d,h);}
            d[2]=Vector2.left; Tick(100);
            Check(r.Players[0].Caught && catches==1,"catch once");
            d[2]=Vector2.zero; d[0]=Vector2.up; h[1]=true; Tick(10);
            Check(r.Players[0].Position.y==170 && saves==0,"immobile and remote rescue denied");
            d[0]=Vector2.zero; d[1]=Vector2.left; Tick(105);
            Check(!r.Players[0].Caught && saves==1 && r.Players[1].Shield>0,"rescue and shield");
            d[1]=Vector2.zero; h[1]=false; Tick(110);
            Check(r.Players[0].Caught,"recapture");
            d[2]=Vector2.right; Tick(100);
            Check(r.Result==Outcome.Conductor && ends==1,"both caught and terminal once");
            r=new Round(new Rules{seconds=.1f}); Tick(10);
            Check(r.Result==Outcome.Passengers,"timeout");
            r=new Round(new Rules()); d[0]=Vector2.up; Tick(100); d[0]=Vector2.left; Tick(90);
            Check(r.Players[0].Position.y>=16 && r.Players[0].Position.x>=180,"wall and seat");
        }
    }
}
