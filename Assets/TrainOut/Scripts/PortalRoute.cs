using UnityEngine;

namespace TrainOut
{
    // The hidden interval is longer than a carriage, so the same full-size
    // mesh can change clipping planes while entirely inside the paired bores.
    public sealed class PortalRoute
    {
        public readonly Piece Engine;
        public readonly Track Destination;
        internal const float HiddenLength=172;
        public float Transfer=>Engine.Run+HiddenLength;
        public float Length=>Transfer+Destination.Length;
        internal Vector2 Inlet=>Engine.Track.Exit;
        internal Vector2 Outlet=>Destination.Start;
        internal const float FollowTime=1.24f;

        internal PortalRoute(Piece engine,Track destination)
        {
            Engine=engine;
            Destination=destination;
            engine.Passage=this;
        }

        internal bool Across(float distance)=>distance>=Transfer-HiddenLength*.5f;
        internal Vector2 Position(float distance)=>Across(distance)
            ? Outlet+Vector2.right*(distance-Transfer)
            : Engine.Home+Vector2.right*distance;
    }
}
