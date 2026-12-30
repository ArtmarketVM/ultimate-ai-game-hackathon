using System;
using UnityEngine;

namespace Train
{
    public enum Role { Passenger, Conductor }
    public enum Outcome { Playing, Passengers, Conductor }
    public enum Change { Caught, Rescued, Finished }

    [Serializable]
    public class Rules
    {
        public float seconds = 45, walk = 155, chase = 93, reach = 43, rescue = 66, shield = 2;
    }

    public sealed class Pawn
    {
        public readonly int Id;
        public readonly Role Role;
        public Vector2 Position { get; internal set; }
        public bool Caught { get; internal set; }
        public float Shield { get; internal set; }
        internal Pawn(int id, Role role, float x, float y)
        {
            Id = id; Role = role; Position = new Vector2(x,y);
        }
    }

    // One simulation tick per host step. No input devices, scene objects or network calls.
    public sealed class Round
    {
        public readonly Pawn[] Players = {
            new Pawn(1, Role.Passenger, 220, 170),
            new Pawn(2, Role.Passenger, 600, 170),
            new Pawn(3, Role.Conductor, 410, 170)
        };
        public static readonly Rect[] Seats = MakeSeats();
        public const float Radius = 16;
        public Outcome Result { get; private set; }
        public float Left { get; private set; }
        public event Action<Change,int,int> Changed;
        readonly Rules rules;
        public Round(Rules rules) { this.rules = rules; Left = rules.seconds; }

        static Rect[] MakeSeats()
        {
            var seats = new Rect[8];
            for(int i=0;i<4;i++)
            {
                seats[i] = new Rect(110+i*182,0,54,91);
                seats[i+4] = new Rect(110+i*182,249,54,91);
            }
            return seats;
        }
        static bool Clear(Vector2 v)
        {
            if(v.x < Radius || v.x > 820-Radius || v.y < Radius || v.y > 340-Radius) return false;
            foreach(var s in Seats)
                if(v.x>s.xMin-Radius && v.x<s.xMax+Radius && v.y>s.yMin-Radius && v.y<s.yMax+Radius) return false;
            return true;
        }
        static void Move(Pawn p, Vector2 delta)
        {
            var x = p.Position + new Vector2(delta.x,0);
            if(Clear(x)) p.Position = x;
            var y = p.Position + new Vector2(0,delta.y);
            if(Clear(y)) p.Position = y;
        }
        static bool Near(Pawn a, Pawn b, float range)
        {
            if(Vector2.Distance(a.Position,b.Position)>range) return false;
            foreach(var seat in Seats)
            {
                var left = a.Position.x < b.Position.x ? a.Position : b.Position;
                var right = a.Position.x < b.Position.x ? b.Position : a.Position;
                if(left.x>=seat.xMax || right.x<=seat.xMin || right.x==left.x) continue;
                float y1 = Mathf.Lerp(left.y,right.y,Mathf.InverseLerp(left.x,right.x,seat.xMin));
                float y2 = Mathf.Lerp(left.y,right.y,Mathf.InverseLerp(left.x,right.x,seat.xMax));
                if(Mathf.Max(y1,y2)>seat.yMin && Mathf.Min(y1,y2)<seat.yMax) return false;
            }
            return true;
        }
        public void Step(float dt, Vector2[] directions, bool[] help)
        {
            if(Result!=Outcome.Playing) return;
            Left = Mathf.Max(0,Left-dt);
            for(int i=0;i<3;i++)
            {
                var p=Players[i];
                p.Shield=Mathf.Max(0,p.Shield-dt);
                if(!p.Caught) Move(p,Vector2.ClampMagnitude(directions[i],1)*dt*(i==2?rules.chase:rules.walk));
            }
            var guard=Players[2];
            for(int i=0;i<2;i++)
            {
                var p=Players[i];
                if(!p.Caught && p.Shield<=0 && Near(guard,p,rules.reach))
                {
                    p.Caught=true;
                    Changed?.Invoke(Change.Caught,guard.Id,p.Id);
                }
            }
            for(int i=0;i<2;i++)
            {
                var p=Players[i]; var friend=Players[1-i];
                if(help[i] && !p.Caught && friend.Caught && Near(p,friend,rules.rescue))
                {
                    friend.Caught=false;
                    p.Shield=friend.Shield=rules.shield;
                    Changed?.Invoke(Change.Rescued,p.Id,friend.Id);
                }
            }
            if(Players[0].Caught && Players[1].Caught) Result=Outcome.Conductor;
            else if(Left<=0) Result=Outcome.Passengers;
            if(Result!=Outcome.Playing) Changed?.Invoke(Change.Finished,0,0);
        }
    }
}
