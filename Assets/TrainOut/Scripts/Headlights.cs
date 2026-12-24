using System.Collections.Generic;
using UnityEngine;

namespace TrainOut
{
    public sealed partial class Playfield
    {
        // One batch for the whole board, created only after measuring the level.
        // The rail wash is depth-tested below cables, the small lens at the nose.
        sealed class LampBatch
        {
            readonly Mesh mesh;
            internal readonly MeshRenderer Renderer;
            readonly List<Vector3> vertices;
            readonly List<Vector4> data;
            readonly List<int> indices;
            internal readonly MaterialPropertyBlock Entry=new MaterialPropertyBlock();

            internal LampBatch(ToyKit kit,int count)
            {
                vertices=new List<Vector3>(count*8);
                data=new List<Vector4>(count*8);
                indices=new List<int>(count*12);
                mesh=kit.NewMesh("Headlights");
                mesh.MarkDynamic();
                Renderer=kit.Draw(null,mesh);
                Renderer.sharedMaterial=kit.Own(new Material(Resources.Load<Shader>("TrainOut/Headlights")));
            }

            internal void Begin()
            {
                vertices.Clear();
                data.Clear();
                indices.Clear();
            }

            internal void Quad(Vector3 centre,Vector3 along,Vector3 across,Vector4 plane,bool lens)
            {
                int n=vertices.Count;
                for(int j=0;j<4;j++)
                {
                    float x=j==1 || j==2 ? 1 : -1, y=j>=2 ? 1 : -1;
                    var p=centre+along*x+across*y;
                    float distance=plane.x*p.x+plane.y*p.y+plane.z*p.z+plane.w;
                    vertices.Add(p);
                    data.Add(new Vector4(x,y,distance,lens ? 1 : 0));
                }
                indices.Add(n); indices.Add(n+1); indices.Add(n+2);
                indices.Add(n); indices.Add(n+2); indices.Add(n+3);
            }

            internal void End()
            {
                Renderer.enabled=vertices.Count!=0;
                if(!Renderer.enabled) return;
                mesh.Clear();
                mesh.SetVertices(vertices);
                mesh.SetUVs(0,data);
                mesh.SetTriangles(indices,0);
            }
        }

        LampBatch lamps;
        internal void SetHeadlights(bool on)
        {
            if(!on)
            {
                if(lamps!=null) lamps.Renderer.enabled=false;
                return;
            }
            lamps??=new LampBatch(kit,Trains.Count);
            UpdateHeadlights();
        }

        static readonly Vector3 LensCentre=new Vector3(.565f,.39f,0);
        internal void UpdateHeadlights()
        {
            lamps.Begin();
            Vector3 eye=BoardPlane*Vector3.up;
            foreach(var pair in Trains)
            {
                var train=pair.Key;
                var v=pair.Value;
                if(!v.Paint.gameObject.activeInHierarchy || Covered(train.Track) || board.Frozen(train)>0) continue;

                // Match the model's suspension pivot and the active tunnel clip,
                // including the reversed plane while leaving a paired portal.
                var pose=v.Paint.transform;
                var pivot=View.RearSocket;
                var lens=pose.TransformPoint(pivot+v.Suspension*(LensCentre-pivot));
                // A parked train can already be close enough to light the arch.
                // On bends only clip on final approach, just like the train.
                var plane=train.Track.Straight ? portals[train.Track].Plane : new Vector4(0,0,0,-1);
                if(v.Paint.sharedMaterial==kit.Entering)
                {
                    v.Paint.GetPropertyBlock(lamps.Entry);
                    plane=lamps.Entry.GetVector("_TunnelPlane");
                }
                if(Vector3.Dot((Vector3)plane,lens)+plane.w>.02f) continue;
                var forward=Vector3.ProjectOnPlane(pose.right,eye).normalized;
                var side=Vector3.Cross(eye,forward);
                float scale=pose.localScale.x;
                var origin=Project(lens);
                // Drop the light onto the rail bed without dropping the lens.
                var wash=At(origin,23)+Vector3.back*(.12f*scale);
                var along=OnFloor(forward)*scale;
                lamps.Quad(wash+along*.91f,along*1.15f,OnFloor(side)*(.94f*scale),plane,false);
                lamps.Quad(lens+eye*(.11f*scale),forward*(.245f*scale),side*(.31f*scale),plane,true);
            }
            lamps.End();
        }

        // Keep the projected shape, but lay every corner at the same height
        // just above the sleepers so vertical beams never cut through the rails.
        static Vector3 OnFloor(Vector3 v)=>new Vector3(v.x,0,v.z+v.y*cos/sin);
    }
}
