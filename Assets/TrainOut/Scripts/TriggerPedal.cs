using UnityEngine;

namespace TrainOut
{
    // A one-shot switch on the lower track. Only the front wheel drives the hinge.
    public sealed class TriggerPedal
    {
        public readonly Piece Driver,Receiver;
        public readonly Vector2 Centre;
        internal const float Hinge=-56, LightTime=.36f;
        readonly float contact;
        public float Press {get;private set;}
        public float Signal {get;private set;}
        public bool Powered=>Signal>=1;

        internal TriggerPedal(Piece driver,Piece receiver,Vector2 centre)
        {
            driver.Circuit=receiver.Circuit=this;
            Driver=driver;
            Receiver=receiver;
            Centre=centre;
            contact=centre.x+Hinge-driver.Home.x-22;
        }

        const float Travel=24;
        public bool TriggersReturn(Move plan)=>!Powered && plan.Barrier==Driver.Track &&
            (plan.Barrier.Gate>0 || plan.Barrier.Lock>0) && plan.Distance>=contact+Travel;

        // Split the frame at switch closure, including on a slow device.
        public bool Advance(CableTow tow)
        {
            if(Powered) return false;
            if(Press<1) Press=Mathf.SmoothStep(0,1,(tow.Distance-contact)/Travel);
            if(Press<1) return false;
            float part=Signal>0 || tow.PreviousDistance>=contact+Travel ? 1 :
                Mathf.InverseLerp(tow.Distance,tow.PreviousDistance,contact+Travel);
            Signal=Mathf.Min(1,Signal+tow.StepSeconds*part/LightTime);
            return Powered;
        }
    }
}
