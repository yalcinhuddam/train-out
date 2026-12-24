using System;
using UnityEngine;

namespace TrainOut.EditorTools
{
    public static class CampaignChecks
    {
        static void Require(bool ok,string rule)
        {
            if(!ok) throw new InvalidOperationException("Campaign • "+rule);
        }

        public static void Verify(TrainGame game)
        {
            for(int n=1;n<=Layouts.Count;n++)
            {
                var b=Layouts.Get(n-1);
                void At(bool present,string feature,params int[] levels)
                {
                    Require(present==(Array.IndexOf(levels,n)>=0),feature+" in level "+n);
                }
                At(b.Pieces.Exists(x=>x.Ice>0),"Ice",7,8,10,14,16,17,22,23,28,29,32,37,47,53,56,63,74,95);
                At(b.Tracks.Exists(x=>x.Gate>0),"Rock",12,13,14,17,19,23,26,29,34,37,48,57,67,76,92,99);
                At(b.Shutters.Exists(x=>x.Top==null),"Garage",20,21,22,24,28,35,39,44,55,64,68,74,79);
                At(b.Tracks.Exists(x=>x.Lock!=0),"Keys",30,31,32,34,35,38,39,43,47,52,58,67,73,77,83,88,93,100);
                At(b.Ferry!=null,"Carrier",40,41,43,49,55,58,64,75,97);
                At(b.Shutters.Exists(x=>x.Top!=null),"Layer",45,46,48,56,59,65,78,96);
                At(b.Hook!=null,"Hook",50,51,53,57,59,66,77,84);
                At(b.Pieces.Exists(x=>x.Partner!=null),"Linked",60,61,63,65,68,75,79,84);
                At(b.Rewind!=null,"Rewind",70,71,73,76,87,96);
                At(b.Passage!=null,"Portal",80,81,83,87,94,100);
                At(b.Tracks.Exists(x=>x.Gauge>1),"Wide",85,86,88,94);
                At(b.Pedal!=null,"Pedal",90,91,92,93,95,97,99,100);
                Require(b.Tracks.TrueForAll(t=>t.Lock==0 || b.Tracks.Exists(a=>a.Key==t.Lock)),"key source "+n);
                if(n==11)
                {
                    // Keep the red crossing on exposed track between the yellow engine and the tunnel.
                    var yellow=b.Pieces[2];
                    var hit=b.Probe(yellow);
                    Require(hit.WireIndex>=0 && hit.Obstacle.Paint==Paint.Red,"left red cable");
                    float along=yellow.Track.Nearest(hit.WirePoint)-yellow.Start;
                    Require(along>115 && yellow.Run-along>100,"visible crossing on level 11");
                }
                if(n==85)
                {
                    Require(b.Probe(b.Pieces[0]).WireIndex>=0 && b.Probe(b.Pieces[2]).Clear,"gauge clearance");
                }
                if(n==87)
                {
                    Require(!b.Probe(b.Passage.Engine).Clear,"portal exit must be blocked");
                }
                if(n==100)
                {
                    Require(!b.Probe(b.Pedal.Driver).Clear && !b.Probe(b.Passage.Engine,true).Clear,"finale dependencies");
                }
            }
            foreach(int hz in new[]{30,60,120})
            {
                foreach(int n in new[]{92,93,99})
                {
                    game.Load(n-1);
                    var board=game.Board;
                    var cam=game.GetComponent<Camera>();
                    void Send(Piece p)
                    {
                        game.Tap(cam.WorldToScreenPoint(Playfield.At(p.Home)));
                        Require(game.Busy,"ignored tap "+n);
                        for(int i=0;game.Busy && i<10*hz;i++) game.Step(1f/hz);
                        Require(!game.Busy,"stuck "+n);
                    }
                    if(n==99) Require(board.Pedals.Count==2,"two independent pedals");
                    foreach(var circuit in board.Pedals)
                    {
                        Require(board.SafeMove(circuit.Driver) && !board.Probe(circuit.Driver).Clear,"returning hint "+n);
                        Send(circuit.Driver);
                        Require(circuit.Powered && circuit.Receiver.Gone && !circuit.Driver.Gone &&
                            game.PositionOf(circuit.Driver)==circuit.Driver.Home && game.Lives==3,"free return "+n);
                    }
                    foreach(var circuit in board.Pedals) Send(circuit.Driver);
                    Require(board.Won && game.State==TrainGame.Mode.Won && game.Lives==3,"complete "+n);
                    if(n==99)
                    {
                        game.Load(n-1);
                        var other=game.Board.Pedals[1];
                        Send(other.Driver);
                        Require(other.Receiver.Gone && game.Lives==3,"second circuit first");
                        Send(other.Driver);
                        Require(game.Lives==2 && !other.Driver.Gone,"spent pedal charges one life");

                        game.Load(n-1);
                        var pair=game.Board.Pedals;
                        foreach(var c in pair)
                            game.Tap(cam.WorldToScreenPoint(Playfield.At(c.Driver.Home)));
                        Require(game.MovingCount==2,"simultaneous drivers");
                        for(int i=0;game.Busy && i<10*hz;i++) game.Step(1f/hz);
                        Require(!game.Busy && game.Lives==3 && pair.TrueForAll(c=>
                            c.Powered && c.Receiver.Gone && !c.Driver.Gone && game.Board.SafeMove(c.Driver)),
                            "simultaneous pulses and rock release");
                    }
                }
            }
            Debug.Log("Validation passed • feature schedule and pedal returns at 30/60/120 Hz");
        }
    }
}
