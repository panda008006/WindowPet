using System;
using System.Drawing;
using System.IO;
using System.Globalization;

namespace WindowPet {
    internal enum Act { Idle, Lift, Run, Wave, Jump, Look, Snack, Bubble, Stretch, Signature, Rhythm, Nap, LieDown, WakeUp }

    internal sealed class Motion {
        static readonly int[] Counts = {36,26,12,20,20,20,20,20,20};
        static readonly int[] Rates = {6,9,10,10,10,7,7,8,7};
        // Old downloaded pets occupy IDs 3..9999. Keep their IDs stable.
        internal const int Kitten = 10000;
        internal bool IsKitten { get { return PetId==Kitten; } }
        internal bool IsRichPet { get { return IsKitten || (PetId>=3 && Community.IsRich(PetId)); } }
        internal bool CanSleep { get { return IsKitten || (PetId>=3 && Community.HasSleep(PetId)); } }
        internal bool CanSurprise { get { return PetId>=3 && Community.HasSurprise(PetId); } }
        internal bool Sleeping { get { return CanSleep && (Action==Act.Nap || Action==Act.LieDown); } }
        internal static string KittenClip(Act act) {
            switch (act) {
                case Act.Idle: return "idle";
                case Act.Lift: return "drag";
                case Act.Wave: return "click_02";
                case Act.Jump: return "click_01";
                case Act.Look: return "micro_idle";
                case Act.LieDown: return "trans_idle_to_sleep";
                case Act.Nap: return "sleep";
                case Act.WakeUp: return "trans_sleep_to_idle";
                default: throw new ArgumentOutOfRangeException("act");
            }
        }
        internal int PetId {get; private set;}
        internal int Count(Act action) { return IsKitten ? 96 : PetId>=3 ? Community.Library[PetId].counts[Community.Slot(PetId,action)] : PetId==0 ? Counts[(int)action] : 120; }
        internal int ActionCount { get {return PetId==0 ? Counts.Length : 12;} }
        internal void Select(int id) {
            if(id<0 || (id>2 && id!=Kitten && !Community.Library.ContainsKey(id))) throw new ArgumentOutOfRangeException("id");
            PetId=id;
            Play(Act.Idle); rest=6;
        }
        readonly Random random = new Random();
        internal Act Action { get; private set; }
        internal int Frame { get; private set; }
        internal int Offset { get; private set; }
        internal int Direction { get; private set; }
        internal bool Roam = true;
        double elapsed, rest, distance;
        int start;
        public Motion() { Play(Act.Idle); rest = 6; }
        public void Play(Act act) {
            if(IsKitten) KittenClip(act);
            else if(PetId<3) { if((int)act>=ActionCount) throw new ArgumentOutOfRangeException("act"); }
            else if(Community.HasSleep(PetId)) {
                if(act!=Act.Idle && act!=Act.Look && act!=Act.Jump && act!=Act.Wave && act!=Act.Signature &&
                   act!=Act.Lift && act!=Act.LieDown && act!=Act.Nap && act!=Act.WakeUp) act=Act.Wave;
            } else if(Community.IsRich(PetId)) {
                if(act!=Act.Idle && act!=Act.Look && act!=Act.Jump && act!=Act.Wave && act!=Act.Lift) act=Act.Wave;
            } else if(Community.IsCustomMulti(PetId)) {
                int idx=Array.IndexOf(Community.CustomActs,act);
                if(idx<0 || idx>=Community.Library[PetId].counts.Length) act=Act.Wave;
            } else {
                if(act!=Act.Idle && act!=Act.Lift) act=Act.Wave;
            }
            Action = act;
            Frame = 0;
            elapsed = 0;
            if (act == Act.Idle) rest = random.Next(9,19);
        }
        public void Walk(int left, int right, int size) {
            int dir = random.Next(2) == 0 ? -1 : 1;
            if ((dir > 0 ? right : left) < size / 2) dir = -dir;
            int room = dir > 0 ? right : left;
            if (room < size/3) { Play(Act.Look); return; }
            Direction = dir;
            distance = Math.Min(room, size * (0.8 + random.NextDouble()*0.7));
            start = Offset;
            Play(Act.Run);
        }
        public void Tick(double dt, int left, int right, int size) {
            elapsed += dt;
            int rate=IsKitten ? 24 : PetId>=3 ? Community.Library[PetId].rates[Community.Slot(PetId,Action)] : PetId==0 ? Rates[(int)Action] : 12;
            Frame = (int)(elapsed*rate) % Count(Action);
            if (Action == Act.Lift) return;
            if (IsRichPet) {
                if(Action==Act.Idle && elapsed>=rest) Play(Act.Look);
                else if(Action!=Act.Idle && Action!=Act.Nap && elapsed*rate>=Count(Action))
                    Play(Action==Act.LieDown ? Act.Nap : Act.Idle);
                return;
            }
            if (Action == Act.Run) {
                double t = Math.Min(1, elapsed / 2.4);
                int goal = start + Direction*(int)Math.Round(distance*t*t*(3-2*t));
                Offset += Math.Max(-left, Math.Min(right, goal-Offset));
                if (t >= 1) Play(Act.Idle);
            } else if (Action == Act.Idle) {
                if (PetId<3 && elapsed >= rest) {
                    if (Roam && random.Next(3)!=0) Walk(left,right,size);
                    else Play(random.Next(2)==0 ? Act.Look : Act.Stretch);
                }
            } else if (elapsed*rate >= Count(Action)) Play(Act.Idle);
        }
    }

    internal sealed class Options {
        internal int X, Y, Size=160, Character;
        bool IsSquare { get { return Character==Motion.Kitten || (Character>=3 && Community.IsRich(Character)); } }
        internal int Height { get { return IsSquare ? Size*8/5 : Size; } }
        internal int ContentWidth { get { return IsSquare ? Height : Size*3/2; } }
        internal int Width { get { return ContentWidth; } }
        internal bool Roam=false, Top=true, StudioOnStart=false, Placed;
        internal static Options Read(string file) {
            try {
                string[] fields = File.ReadAllText(file).Split('|');
                int x,y,s,id;
                bool legacy=fields.Length==7 && fields[0]=="wp62";
                bool current=fields.Length==8 && fields[0]=="wp63" && (fields[7]=="0" || fields[7]=="1");
                if ((legacy || current) && int.TryParse(fields[6],out id) && id>=0 && (id<3 || id==Motion.Kitten || Community.Library.ContainsKey(id)) && int.TryParse(fields[1],out x)
                    && int.TryParse(fields[2],out y) && int.TryParse(fields[3],out s)
                    && Math.Abs((long)x)<100000 && Math.Abs((long)y)<100000
                    && (s==120 || s==160 || s==220)
                    && (fields[4]=="1" || fields[4]=="0") && (fields[5]=="1" || fields[5]=="0"))
                    return new Options { X=x,Y=y,Size=s,Character=id,Roam=fields[4]=="1",Top=fields[5]=="1",StudioOnStart=legacy || fields[7]=="1",Placed=true };
            } catch(IOException) {} catch(UnauthorizedAccessException) {}
            return new Options();
        }
        internal void Save(string file) {
            try {
                Directory.CreateDirectory(Path.GetDirectoryName(file));
                string tmp = file+".tmp";
                File.WriteAllText(tmp,string.Format(CultureInfo.InvariantCulture,
                    "wp63|{0}|{1}|{2}|{3}|{4}|{5}|{6}",X,Y,Size,Roam ? 1:0,Top ? 1:0,Character,StudioOnStart ? 1:0));
                if (File.Exists(file)) File.Replace(tmp,file,null);
                else File.Move(tmp,file);
            } catch(IOException) {} catch(UnauthorizedAccessException) {}
        }
        internal Point Clamp(Point p, Rectangle area) {
            return new Point(Math.Max(area.Left,Math.Min(p.X,area.Right-Width)),
                             Math.Max(area.Top,Math.Min(p.Y,area.Bottom-Height)));
        }
    }
}