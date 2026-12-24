using UnityEngine;
using static TrainOut.Paint;

namespace TrainOut
{
    internal sealed partial class LayoutBuilder
    {
        // New combinations use projected board units. The original tablet
        // layouts retain their own scale and stable campaign slot.
        Piece Last=>board.Pieces[board.Pieces.Count-1];
        Piece Lane(Paint color,int x,int y,int exit,int jackX,int jackY,
            int ice=0,int rock=0,int key=0,int padlock=0,float gauge=1)
        {
            Rail(x+(exit>x ? -55 : 55),y,exit,y,rock,key,padlock);
            current.Gauge=gauge;
            T(color,x,y,jackX,jackY,ice:ice,bow:6);
            return Last;
        }

        void Pair(Paint color,int x,int y,int end,int gap=235,int frozen=0)
        {
            int edge=x+(end>x ? -60 : 60);
            Rail(edge,y,end,y);
            Couple(color,x,y);
            Rail(edge,y+gap,end,y+gap);
            Couple(color,x,y+gap,frozen);
        }

        // Two staggered queues. A single lead from the near end of the
        // lower queue crosses the upper one just ahead of its first engine.
        void Queues(int y,bool reverse=false,int gate=0,int key=0,int padlock=0,int ice=0)
        {
            int X(int a)=>reverse ? 780-a : a;
            Rail(X(50),y,X(710),y,gate,key,padlock);
            T(Pink,X(270),y,X(277),y-133,bow:5);
            T(Orange,X(110),y,X(90),y-133,bow:7);
            Rail(X(685),y+205,X(62),y+205);
            T(Green,X(422),y+205,X(442),y-130,ice:ice,bow:7);
            T(Sky,X(609),y+205,X(625),y+347,bow:9);
        }

        internal bool Compose(int n)
        {
            // Centre the working area before camera fitting.
            offsetX=-200; offsetY=-270;
            switch(n)
            {
                case 28:
                    Queues(235);
                    Panel(3,0,705,830,467);
                    Lane(Red,158,830,655,154,1002,ice:2);
                    T(Blue,365,830,387,999,bow:7);
                    break;
                case 29:
                    Queues(190,gate:2);
                    Lane(Sun,686,793,93,594,950,ice:4);
                    T(Blue,445,793,384,962,ice:3,bow:6);
                    T(Lime,214,793,129,940,ice:1,bow:5);
                    Queues(1278,true,gate:8,ice:6);
                    break;
                case 35:
                    Queues(180);
                    Lane(Red,565,610,55,640,755,padlock:1);
                    Panel(4,0,850,831,415);
                    Lane(Blue,105,969,650,120,1120,key:1);
                    T(Lime,320,969,383,1114,bow:5);
                    break;
                case 36:
                    Queues(253,true);
                    Lane(Sun,120,820,637,463,670);
                    break;
                case 37:
                    Queues(220,true,gate:2);
                    Queues(857,ice:4);
                    break;
                case 38:
                    Lane(Sun,130,150,650,114,310,key:2);
                    T(Pink,370,150,402,291,bow:10);
                    Lane(Blue,677,491,116,604,654,key:1,padlock:2);
                    Lane(Green,104,833,688,142,977,padlock:1);
                    T(Orange,253,833,290,978,bow:6);
                    break;
                case 39:
                    Queues(185,true,key:3);
                    Lane(Red,161,653,684,152,811,padlock:3);
                    Panel(5,0,921,838,445);
                    Lane(Violet,679,1056,145,648,1223);
                    T(Orange,485,1056,454,1210,bow:-8);
                    break;
                case 41: case 43: case 49: case 55: case 58: case 64: case 75: case 97:
                    Bridge(n);
                    break;
                case 44:
                    Lane(Orange,120,160,597,138,310);
                    T(Blue,342,160,390,300,bow:5);
                    Panel(2,-30,470,830,560);
                    Lane(Green,102,590,640,160,740);
                    Lane(Pink,620,879,133,538,715);
                    break;
                case 45: case 56: case 65: case 78:
                    Top(-15,0,860,735);
                    if(n==65)
                    {
                        Pair(Blue,127,126,690,414);
                        Pair(Pink,480,330,230,435);
                        Lane(Lime,636,1010,119,656,686);
                    }
                    else if(n==45)
                    {
                        Lane(Blue,107,133,690,178,300);
                        Lane(Orange,646,564,125,503,375);
                    }
                    else Queues(196,n==78);
                    Below();
                    if(n==56)
                    {
                        Lane(Violet,120,167,646,163,323,ice:1);
                        Lane(Blue,612,558,95,568,395);
                        Outside();
                        Lane(Sun,142,1060,643,160,1211);
                    }
                    else if(n==45) Lane(Green,165,366,626,240,513);
                    else Queues(206,n==65);
                    break;
                case 51: case 53: case 57: case 59: case 66: case 77: case 84:
                    HookBoard(n);
                    break;
                case 52:
                    Lane(Green,570,140,101,501,305,key:3);
                    Lane(Red,96,487,650,131,671,padlock:3);
                    T(Orange,283,487,342,672,bow:12);
                    break;
                case 54:
                    Rail(117,764,117,155); T(Red,117,636,268,728,bow:14);
                    Rail(618,155,618,764); T(Green,618,251,328,606,bow:5);
                    Lane(Sun,257,455,497,301,239);
                    break;
                case 60: case 61: case 63:
                    Pair(Blue,115,208,670,251,n==63 ? 2 : 0);
                    if(n==61) Lane(Pink,476,710,125,452,334);
                    if(n==63)
                    {
                        Lane(Red,618,725,120,475,906);
                        T(Lime,385,725,281,894,bow:4);
                        Lane(Orange,365,1095,655,541,596);
                    }
                    break;
                case 62:
                    Lane(Red,126,144,695,640,330);
                    T(Lime,310,144,101,332,bow:8);
                    Lane(Sky,639,553,91,538,733);
                    T(Violet,419,553,190,712,bow:4);
                    break;
                case 67:
                    Queues(220,false,gate:2,key:2);
                    Queues(888,true,padlock:2);
                    break;
                case 68:
                    Queues(166,true);
                    Panel(4,-15,695,838,572);
                    Pair(Pink,125,844,671,262);
                    Lane(Sun,494,988,172,522,769);
                    break;
                case 69:
                    Lane(Sky,135,200,631,143,356);
                    Lane(Orange,592,525,95,439,72);
                    Lane(Red,161,843,663,229,642);
                    break;
                case 71: case 73: case 76: case 87: case 96:
                    ReelBoard(n);
                    break;
                case 72:
                    Path(0,0,0,100,230,676,230,676,792);
                    T(Sun,180,230,492,625,bow:9);
                    T(Blue,443,230,600,396,bow:7);
                    Path(0,0,0,504,879,106,879,106,630);
                    T(Violet,410,879,241,750,bow:12);
                    break;
                case 74:
                    Panel(2,0,0,822,420);
                    Lane(Violet,132,130,657,183,298);
                    T(Red,348,130,459,300,bow:8);
                    Outside();
                    Lane(Orange,643,594,89,581,752,ice:4);
                    Lane(Sky,117,993,653,227,819);
                    T(Lime,345,993,381,820,bow:7);
                    break;
                case 79:
                    Pair(Orange,632,176,80);
                    Lane(Green,296,680,710,271,299);
                    Panel(3,-35,862,890,604);
                    Pair(Violet,115,1023,690,257);
                    T(Sun,386,1280,553,1174,bow:2);
                    break;
                case 81: case 83: case 94:
                    PortalBoard(n);
                    break;
                case 82:
                    Queues(240);
                    Rail(368,1100,368,766);
                    T(Blue,368,971,652,923,bow:14);
                    break;
                case 85: case 86: case 88:
                    WideBoard(n);
                    break;
                case 89:
                    Lane(Pink,586,160,96,652,323);
                    Lane(Lime,140,539,600,262,675);
                    Lane(Violet,564,912,92,383,389);
                    break;
                case 91: case 92: case 93: case 95: case 99: case 100:
                    SwitchBoard(n);
                    break;
                case 98:
                    Rail(130,870,130,172);
                    T(Lime,130,735,297,791,bow:5);
                    Rail(640,175,640,857);
                    T(Sun,640,306,342,692,bow:5);
                    Lane(Blue,263,514,515,-16,304);
                    break;
                default:return false;
            }
            RouteApproaches();
            return true;
        }

        void RouteApproaches()
        {
            foreach(var p in board.Pieces)
            {
                if((p.Circuit!=null || p.Passage!=null) && p.FixedPath==null)
                {
                    p.FixedPath=new Vector2[p.Wire.Length];
                    var rear=p.Home+new Vector2(-53,7);
                    for(int i=0;i<p.FixedPath.Length;i++)
                    {
                        float t=i/(float)(p.FixedPath.Length-1);
                        p.FixedPath[i]=p.Automatic ? Lead.PedalPoint(rear,p.Outlet,t)
                            : p.Passage!=null ? Lead.PortalPoint(p.Outlet,rear,1-t)
                            : Lead.SwitchCurve(rear,p.Outlet,t);
                    }
                }
                if(!p.HasController || p.Circuit!=null || p.Passage!=null ||
                   p==board.Ferry?.Carrier || p==board.Ferry?.Crossing ||
                   p==board.Rewind?.Engine || p==board.Rewind?.Crossing ||
                   p==board.Hook?.Carrier || p==board.Hook?.Owner || p==board.Hook?.Crossing ||
                   !p.Track.Straight) continue;
                p.BottomJack=p.Outlet.y<p.Home.y-60;
                if(board.Tracks.Exists(t=>t.Gauge>1) && board.Passage==null &&
                    (p.Paint==Violet || (p.Paint==Green && !board.Tracks.Exists(t=>t.Lock!=0)) || p.Paint==Blue))
                {
                    // An identical 42-unit clearance passes a normal train (32)
                    // but intercepts the enlarged one (49.6). Pads stay off-rail.
                    p.Elbow=p.Track.Vertical ? Pt(293,397) : Pt(467,p.Home.y-Pt(0,0).y-326);
                    p.BottomJack=false;
                }
                var dir=p.Track.Direction(p.Start);
                var a=p.Home-dir*(p.Track.Vertical?44:53)*p.Track.Gauge+Vector2.up*7;
                p.Routed=new Vector2[p.Wire.Length];
                for(int i=0;i<p.Routed.Length;i++)
                    p.Routed[i]=Lead.RoutingPoint(p,a,p.Outlet,i/(float)(p.Routed.Length-1));
            }
        }

        void Bridge(int n)
        {
            int x=n==97 ? 414 : n==49 ? 507 : 450;
            int start=n==64 ? 995 : 835;
            Rail(x,start+112,x,145);
            T(Blue,x,start,x+219,start+116,bow:15);
            var carrier=Last;
            if(n==64) Panel(1,-24,367,965,376);
            Rail(23,505,n==97 ? 921 : 800,505,key:n==43 ? 1 : 0);
            T(Red,145,505,110,712,bow:10);
            var driver=Last;
            board.Ferry=new RailFerry(carrier,driver);
            Outside();
            if(n==97)
            {
                var remote=Lane(Sky,698,161,935,696,436);
                board.Pedals.Add(new TriggerPedal(driver,remote,Pt(710,505)));
                Rail(330,287,-106,287);
                T(Lime,245,287,229,667,bow:7);
                T(Pink,52,287,73,112,bow:7);
            }
            else if(n==43)
            {
                Queues(1300,true,padlock:1);
                Lane(Sun,698,279,944,665,693);
            }
            else if(n==55)
            {
                Panel(2,0,1127,908,452);
                Lane(Orange,732,1265,127,609,1417);
                T(Green,511,1265,369,1418,bow:7);
            }
            else if(n==75)
            {
                Rail(606,147,898,147); Couple(Violet,675,147);
                Rail(634,785,936,785); Couple(Violet,689,785);
            }
            else if(n==58)
            {
                Lane(Green,697,286,1135,638,715,padlock:2);
                Lane(Pink,232,1405,864,206,1585,key:2);
                T(Sun,447,1405,535,1566,bow:6);
            }
            else if(n==64) Lane(Pink,69,139,209,84,269);
            else if(n==49)
            {
                Lane(Sun,266,247,-65,262,678);
                T(Green,94,247,95,91,bow:7);
            }
            else Lane(Lime,694,225,959,634,683);
        }

        void HookBoard(int n)
        {
            if(n==59) Top(-40,0,900,1150);
            int x=n==66 ? 429 : n==51 ? 273 : 332;
            Rail(x,953,x,406,key:n==77 ? 3 : 0);
            if(n==84)
            {
                Couple(Blue,x,782);
                Rail(685,950,685,420);
                Couple(Blue,685,782);
            }
            else T(Blue,x,782,x+153,907,bow:4);
            var crossing=n==84 ? Last.Partner : Last;
            Rail(77,682,77,328);
            T(Red,77,502,n==84 ? 567 : 611,607,ice:n==53 ? 1 : 0,bow:4);
            var owner=Last;
            Rail(25,132,667,132);
            T(Sun,x,132,102,37,bow:2);
            board.Hook=new CableHook(Last,owner,crossing);
            if(n==51) T(Pink,514,132,623,19,bow:4);
            if(n==53 || n==57 || n==77)
            {
                Lane(Green,120,1132,692,148,1309,rock:n==57 ? 2 : 0,padlock:n==77 ? 3 : 0);
                T(Violet,302,1132,352,1309,bow:7);
                if(n!=53) Lane(Orange,635,1466,132,411,1039);
            }
            if(n==59)
            {
                T(Pink,520,132,604,11,bow:4);
                Below();
                Queues(237);
                Lane(Violet,675,880,82,377,589);
            }
        }

        void ReelBoard(int n)
        {
            if(n==96)
            {
                Top(-65,-35,853,1170);
                Queues(189,true);
                Lane(Violet,137,880,613,593,593);
                Below();
            }
            int x=n==71 ? 294 : 301;
            Rail(27,434,571,434);
            T(Red,413,434,124,635,bow:5);
            var winch=Last;
            Rail(x,919,x,160,key:n==73 ? 1 : 0);
            T(Blue,x,763,510,270,bow:4);
            board.Rewind=new RewindController(winch,Last,Pt(124,434));
            if(n==71) T(Orange,x,310,129,223,bow:7);
            if(n==73 || n==76)
            {
                Queues(1194,n==76,gate:n==76 ? 1 : 0,padlock:n==73 ? 1 : 0);
            }
            if(n==87)
            {
                // The red lead crosses the second portal span until rewound.
                var passenger=Lane(Violet,495,-88,782,154,-265);
                Rail(151,555,795,555);
                board.Passage=new PortalRoute(passenger,current);
            }
        }

        void PortalBoard(int n)
        {
            var train=Lane(Red,447,271,665,126,n==94 ? -206 : 85);
            Rail(99,641,692,641,padlock:n==83 ? 2 : 0);
            board.Passage=new PortalRoute(train,current);
            if(n==81) Lane(Lime,459,904,116,368,454);
            if(n==83)
            {
                Lane(Pink,654,938,96,626,1118,key:2);
                T(Sun,433,938,366,1103,bow:4);
            }
            if(n==94) Lane(Sun,-35,36,810,-36,232,gauge:1.55f);
        }

        void WideBoard(int n)
        {
            if(n==86)
            {
                Rail(335,837,335,165);
                current.Gauge=1.55f;
                T(Red,335,708,590,767,bow:9);
                Rail(73,140,73,720);
                T(Blue,73,260,152,536,bow:0);
                Lane(Pink,795,351,551,696,566);
                return;
            }
            Lane(Sun,114,237,760,151,439,key:n==88 ? 2 : 0,gauge:1.55f);
            Lane(Violet,592,605,136,334,412);
            if(n==85)
            {
                Lane(Sky,114,868,747,151,1060);
                Lane(Green,592,1236,136,334,1043);
            }
            else
            {
                T(Orange,375,605,326,744,bow:8);
                Queues(1079,true,padlock:2);
            }
        }

        void SwitchBoard(int n)
        {
            void Circuit(int y,int rock=0,bool locked=false,bool reverse=false)
            {
                int x=n==91 || n==100 ? 509 : reverse ? 340 : 307;
                var receiver=Lane(reverse ? Green : Blue,reverse ? 251 : 194,y,740,x-14,y+233,key:locked ? 1 : 0);
                var driver=Lane(reverse ? Orange : Red,109,y+270,746,105,y+465,
                    ice:n==95 ? 2 : 0,rock:rock,padlock:locked ? 1 : 0);
                board.Pedals.Add(new TriggerPedal(driver,receiver,Pt(x,y+270)));
            }
            Circuit(150,n==92 ? 1 : n==99 ? 2 : 0,n==93);
            if(n==91) Lane(Lime,360,734,723,262,366);
            if(n==95)
            {
                Lane(Violet,611,821,114,580,995);
                T(Lime,352,821,299,997,bow:8);
            }
            if(n==99) Circuit(882,2,reverse:true);
            if(n==100)
            {
                Rail(113,823,741,823);
                board.Passage=new PortalRoute(board.Pedal.Receiver,current);
                // The lock guards the train whose lead crosses the red approach.
                // Its key is in turn blocked by a lead across the portal exit.
                Lane(Green,342,640,764,257,348,padlock:3);
                Lane(Violet,706,1054,116,784,1169,key:3);
                Lane(Orange,388,1346,757,454,773);
                T(Pink,588,1346,611,1513,bow:9);
            }
        }
    }
}
