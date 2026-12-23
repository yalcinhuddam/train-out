using UnityEngine;
using System.IO;

namespace TrainOut.EditorTools
{
    // Native-size regions of the three captures. These sheets are only for art review.
    public static class Compare
    {
        public static void Make()
        {
            if (!File.Exists("Validation/Reference.png") || !File.Exists("Validation/Before.png")) return;
            string[] names={"Reference","Before","Main"};
            var detail=new Texture2D(3*324+4,648,TextureFormat.RGB24,false);
            var full=new Texture2D(1164*2+2,1351,TextureFormat.RGB24,false);
            void Divider(Texture2D target,int x)
            {
                for(int y=0;y<target.height;y++)
                    for(int dx=0;dx<2;dx++) target.SetPixel(x+dx,y,new Color32(231,234,237,255));
            }
            Divider(detail,324);
            Divider(detail,650);
            Divider(full,1164);
            for(int col=0;col<3;col++)
            {
                var source=new Texture2D(2,2,TextureFormat.RGB24,false);
                source.LoadImage(File.ReadAllBytes("Validation/"+names[col]+".png"));
                void Region(int x,int y,int h,int top)
                {
                    detail.SetPixels(col*326,detail.height-top-h,324,h,source.GetPixels(x,source.height-y-h,324,h));
                }
                Region(321,108,170,0);
                Region(95,545,190,170);
                Region(687,258,288,360);
                if(col!=1) full.SetPixels(col==0 ? 0:1166,0,1164,1351,source.GetPixels());
                Object.DestroyImmediate(source);
            }
            File.WriteAllBytes("Validation/Details.png",detail.EncodeToPNG());
            File.WriteAllBytes("Validation/SideBySide.png",full.EncodeToPNG());
            Object.DestroyImmediate(full);
            Object.DestroyImmediate(detail);
        }
    }
}
