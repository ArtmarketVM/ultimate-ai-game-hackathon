using UnityEngine;
namespace Train
{
    public sealed partial class TrainGame
    {
        static readonly Color Ink = Hex("101820"), White = Hex("EFF5F6"), Muted = Hex("AABAC4");
        static readonly Color[] Colors = { Hex("60E4CE"), Hex("86B9FF"), Hex("FFAE62") };
        static Color Hex(string s) {ColorUtility.TryParseHtmlString("#"+s,out var c); return c;}
        GUIStyle label;
        static void Box(float x,float y,float w,float h,Color color,float radius=0)
        {
            GUI.DrawTexture(new Rect(x,y,w,h), Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,color,0,radius);
        }
        void Text(float x,float y,float w,float h,string text,int size,Color color,bool center=false)
        {
            label.fontSize=size;
            label.alignment=center?TextAnchor.MiddleCenter:TextAnchor.MiddleLeft;
            label.normal.textColor=color;
            GUI.Label(new Rect(x,y,w,h),text,label);
        }
        void OnGUI()
        {
            if(Event.current.type!=EventType.Repaint) return;
            label ??= new GUIStyle(GUI.skin.label){fontStyle=FontStyle.Bold, padding=new RectOffset()};
            Box(0,0,Screen.width,Screen.height,Ink);
            float k=Mathf.Min(Screen.width/960f,Screen.height/600f);
            var old=GUI.matrix;
            GUI.matrix=Matrix4x4.TRS(new Vector3((Screen.width-960*k)/2,(Screen.height-600*k)/2,0),Quaternion.identity,new Vector3(k,k,1));
            Text(38,12,330,40,"SKYDIVE   /   TRAIN",25,White);
            Text(360,12,240,40,"CAR  01   /   LOCAL",14,Muted,true);
            Text(792,12,140,40,"0"+((int)round.Left/60)+":"+Mathf.CeilToInt(round.Left%60).ToString("00"),28,White,true);
            for(int i=0;i<3;i++)
            {
                var p=round.Players[i];
                int x=40+i*296;
                Box(x,60,286,38,Hex("25313C"),6);
                Box(x,62,5,34,Colors[i],2);
                Text(x+14,60,155,38,p.Id+"   "+(i==2?"Conductor":"Passenger"),16,Colors[i]);
                Text(x+151,60,132,38,p.Caught?"CAUGHT":p.Shield>0?"SHIELD":i<2?"FREE":selected==2?"MANUAL":autoChase?"AUTO":"IDLE",13,p.Caught?Colors[2]:White,true);
            }
            Box(38,112,884,380,Hex("4B5963"),32);
            Box(50,120,860,364,Hex("222E36"),23);
            Box(70,132,820,340,Hex("A2ADB3"),10);
            Box(70,244,820,116,Hex("BCC5C9"));
            for(int i=0;i<20;i++) Box(82+i*41,300,20,3,Hex("D6DDDF"));
            for(int i=0;i<5;i++)
            {
                Box(92+i*182,117,66,8,Muted,4);
                Box(92+i*182,479,66,8,Muted,4);
            }
            foreach(var seat in Round.Seats)
            {
                float x=70+seat.x,y=132+seat.y;
                Box(x,y,54,91,Hex("48555E"),8);
                for(int j=0;j<2;j++) Box(x+6,y+5+j*43,42,38,Hex("71818B"),5);
                Box(x+22,y,10,91,Hex("35434E"),4);
            }
            for(int i=2;i>=0;i--)
            {
                var p=round.Players[i];
                float x=p.Position.x+70,y=p.Position.y+132;
                // Separate overlapping tokens visually without changing the simulation.
                if(i==2 && (Vector2.Distance(p.Position,round.Players[0].Position)<35 ||
                            Vector2.Distance(p.Position,round.Players[1].Position)<35))
                    y += p.Position.y<280 ? 41 : -41;
                if(i==selected) Box(x-23,y-23,46,46,White,23);
                Box(x-19,y-19,38,38,Ink,19);
                Box(x-16,y-16,32,32,p.Caught?Muted:Colors[i],16);
                Text(x-16,y-16,32,32,p.Id.ToString(),18,Ink,true);
                if(i==2) Box(x-15,y-17,30,6,Ink,2);
                if(p.Caught)
                {
                    Box(x-40,y-45,80,24,Ink,5);
                    Text(x-40,y-45,80,24,"CAUGHT",13,Colors[2],true);
                }
            }
            bool end=round.Result!=Outcome.Playing;
            if(end || !running)
            {
                Box(207,248,546,108,Ink,14);
                Text(207,259,546,42,end?(round.Result==Outcome.Conductor?"Conductor wins!":"Passengers win!"):"Survive until the next stop",25,White,true);
                Text(207,301,546,38,end?"R   /   New round":"SPACE   /   Start or resume",16,Colors[0],true);
            }
            Text(30,504,900,32,Time.time<until && notice!="" && !end?notice:
                selected==2?"Tag both passengers before time runs out":"Get close to a captured friend and hold E to rescue them",17,White,true);
            Text(30,546,900,28,"1 / 2 / 3   Switch     /     WASD   Move     /     E   Rescue     /     Space   Pause     /     R   Reset",15,Muted,true);
            GUI.matrix=old;
        }
    }
}
