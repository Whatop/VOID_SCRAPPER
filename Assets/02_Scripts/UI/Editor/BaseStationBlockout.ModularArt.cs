using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

public static partial class BaseStationBlockout
{
    public const string ModularArtRoot = BaseStationProductionPromotion.RuntimeRoot + "ModularArt/";
    const string ArtPackage = "ArtTools/Aseprite/Output/43_BaseStationModularTrial/";
    // Two source pixels per cell, in image coordinates, rooted at (0,0) world.
    const int ArtGrid = 512, ArtOrigin = 256;
    struct ArtSample { public int texture, x, y, rotation, owner; }
    [Serializable] class ArtManifest { public ArtAsset[] assets; }
    [Serializable] class ArtAsset { public string id, export; public int width, height; }
    static readonly string[] DeckKinds = { "deck_fill", "deck_edge", "deck_corner" };
    static readonly string[] WallKinds = { "wall_strip", "wall_endcap", "wall_corner" };

    [MenuItem("VOID SCRAPPER/Blockout/Integrate Modular Art")]
    public static void IntegrateModularArt()
    {
        ApprovedVisualIntegration.Guard();
        Directory.CreateDirectory(ModularArtRoot); AssetDatabase.Refresh();
        var manifest = JsonUtility.FromJson<ArtManifest>(File.ReadAllText(ArtPackage + "asset_manifest.json"));
        foreach (var asset in manifest.assets)
        {
            string path = ModularArtRoot + asset.id + ".png";
            var bytes = File.ReadAllBytes(ArtPackage + asset.export);
            if (File.Exists(path) && !File.ReadAllBytes(path).SequenceEqual(bytes))
                throw new InvalidOperationException("Existing runtime copy differs from handoff: " + path);
            if (!File.Exists(path)) File.WriteAllBytes(path, bytes);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite; importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = 32; importer.filterMode = FilterMode.Point;
            importer.mipmapEnabled = false; importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.alphaIsTransparency = true; importer.isReadable = true; importer.wrapMode = TextureWrapMode.Clamp;
            importer.npotScale = TextureImporterNPOTScale.None;
            var settings = new TextureImporterSettings(); importer.ReadTextureSettings(settings);
            settings.spriteAlignment = (int)SpriteAlignment.Center; settings.spritePivot = new Vector2(.5f,.5f);
            settings.spriteMeshType = SpriteMeshType.FullRect; importer.SetTextureSettings(settings); importer.SaveAndReimport();
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (texture.width != asset.width || texture.height != asset.height) throw new Exception("Canvas changed: " + asset.id);
            string materialPath = ModularArtRoot + asset.id + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
            if (material == null) { material = new Material(Shader.Find("Sprites/Default")); AssetDatabase.CreateAsset(material, materialPath); }
            material.mainTexture = texture; material.color = Color.white; EditorUtility.SetDirty(material);
        }
        foreach (string path in new[] { BaseStationProductionPromotion.Station, EnemyRosterAuthoring.BaseA, EnemyRosterAuthoring.BaseB })
        {
            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                var layout = ReadLayout(path == BaseStationProductionPromotion.Station ? "station" : "base");
                var geometry = root.transform.Find("BlockoutGeometry");
                AssembleDeck(geometry, layout); AssembleWalls(geometry, layout);
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }
        AssetDatabase.SaveAssets(); AssetDatabase.Refresh();
        Debug.Log("Modular art persisted on production compounds; the review variants inherit it. No scene authored.");
    }

    static Texture2D ArtTexture(string faction, string kind) => AssetDatabase.LoadAssetAtPath<Texture2D>(ModularArtRoot + faction + "_" + kind + ".png");
    static Vector2 ArtPoint(int x, int y) => new Vector2((x-ArtOrigin)/16f, (ArtOrigin-y)/16f);
    static bool Inside(Vector2 p, Vector2[] polygon)
    {
        bool inside = false;
        for (int i=0,j=polygon.Length-1; i<polygon.Length; j=i++)
            if ((polygon[i].y>p.y)!=(polygon[j].y>p.y) && p.x<(polygon[j].x-polygon[i].x)*(p.y-polygon[i].y)/(polygon[j].y-polygon[i].y)+polygon[i].x) inside=!inside;
        return inside;
    }
    static ArtSample[,] EmptyArt()
    {
        var a=new ArtSample[ArtGrid,ArtGrid];
        for(int y=0;y<ArtGrid;y++)for(int x=0;x<ArtGrid;x++)a[x,y].owner=-1;
        return a;
    }
    static bool Has(ArtSample[,] a,int x,int y) => x>=0&&y>=0&&x<ArtGrid&&y<ArtGrid&&a[x,y].owner>=0;
    static bool Inset(ArtSample[,] a,int x,int y,int radius)
    { for(int dy=-radius;dy<=radius;dy++)for(int dx=-radius;dx<=radius;dx++)if(!Has(a,x+dx,y+dy))return false; return true; }
    static Vector2Int RotateSample(int x,int y,int size,int rotation)
    {
        switch(rotation) { case 1:return new Vector2Int(size-1-y,x); case 2:return new Vector2Int(size-1-x,size-1-y); case 3:return new Vector2Int(y,size-1-x); default:return new Vector2Int(x,y); }
    }
    static bool Opaque(Texture2D t,int x,int y) => t.GetPixel(x,t.height-1-y).a>.5f;
    static void AssembleDeck(Transform geometry,Layout layout)
    {
        var a=EmptyArt(); string faction=layout.id=="station"?"civilian":"raider";
        for(int y=0;y<ArtGrid;y++)for(int x=0;x<ArtGrid;x++)
        {
            // Every pixel center must be inside the union: the 2px contour is inward only.
            bool all=true;int owner=-1;
            for(int py=0;py<2;py++)for(int px=0;px<2;px++)
            {
                var p=ArtPoint(x,y)+new Vector2((px+.5f)/32f,-(py+.5f)/32f);
                int hit=Array.FindIndex(layout.decks,d=>Inside(p,d.polygon));
                if(hit<0)all=false;else if(owner<0)owner=hit;
            }
            if(all)a[x,y]=new ArtSample{owner=owner,texture=0,x=x%32,y=y%32};
        }
        for(int y=0;y<ArtGrid;y++)for(int x=0;x<ArtGrid;x++)if(Has(a,x,y)&&!Inset(a,x,y,2))
        {
            bool side=!Has(a,x-2,y)||!Has(a,x+2,y);
            var s=a[x,y];s.texture=1;s.x=(side?y:x)%32;s.y=Inset(a,x,y,1)?1:0;a[x,y]=s;
        }
        var corner=ArtTexture(faction,"deck_corner");
        foreach(var deck in layout.decks)for(int i=0;i<deck.polygon.Length;i++)
        {
            var p=deck.polygon[i];var q=deck.polygon[(i+1)%deck.polygon.Length];
            int dx=Mathf.RoundToInt((q.x-p.x)*32),dy=Mathf.RoundToInt((q.y-p.y)*32),n=Math.Abs(dx);
            if(n!=Math.Abs(dy)||n==0||n>32)continue;
            int left=ArtOrigin+Mathf.RoundToInt(Mathf.Min(p.x,q.x)*16),top=ArtOrigin-Mathf.RoundToInt(Mathf.Max(p.y,q.y)*16),size=n/2;
            int best=0,score=int.MaxValue;
            for(int rot=0;rot<4;rot++)
            {
                int mismatch=0;
                for(int y=0;y<size;y++)for(int x=0;x<size;x++)
                {var uv=RotateSample(x,y,size,rot);if(Opaque(corner,32-n+uv.x*2,uv.y*2)!=Has(a,left+x,top+y))mismatch++;}
                if(mismatch<score){score=mismatch;best=rot;}
            }
            for(int y=0;y<size;y++)for(int x=0;x<size;x++)
            {
                var uv=RotateSample(x,y,size,best);int u=16-size+uv.x,v=uv.y;
                if(!Has(a,left+x,top+y)||!Opaque(corner,u*2,v*2))continue;
                var s=a[left+x,top+y];s.texture=2;s.x=u;s.y=v;s.rotation=best;a[left+x,top+y]=s;
            }
        }
        for(int i=0;i<layout.decks.Length;i++)WriteArtMesh(geometry.Find(layout.id+"_deck_"+layout.decks[i].id),a,i,faction,DeckKinds,-4);
    }
    static void AssembleWalls(Transform geometry,Layout layout)
    {
        var a=EmptyArt();string faction=layout.id=="station"?"civilian":"raider";
        int thickness=faction=="civilian"?6:8,stripY=faction=="civilian"?1:0,capY=faction=="civilian"?5:4;
        for(int i=0;i<layout.walls.Length;i++)
        {
            var b=layout.walls[i];int left=ArtOrigin+Mathf.RoundToInt(b.xMin*16),top=ArtOrigin-Mathf.RoundToInt(b.yMax*16);
            int w=Mathf.RoundToInt((b.xMax-b.xMin)*16),h=Mathf.RoundToInt((b.yMax-b.yMin)*16);bool horizontal=w>=h;int length=Math.Max(w,h);
            for(int y=0;y<h;y++)for(int x=0;x<w;x++)
            {
                int u=horizontal?x:length-1-y,v=horizontal?y:x;
                bool cap=u<4||u>=length-4;
                int sx=cap?(u<4?u:length-1-u):u%32;
                // Mirrored endcap uses an affine reflection, encoded separately from quarter turns.
                int rot=horizontal?(cap&&u>=length-4?4:0):(cap&&u>=length-4?5:1);
                a[left+x,top+y]=new ArtSample{owner=i,texture=cap?1:0,x=sx,y=v+(cap?capY:stripY),rotation=rot};
            }
        }
        if(faction=="raider")
        {
            var corner=ArtTexture(faction,"wall_corner");var candidates=new HashSet<Vector2Int>();var used=new List<Vector2Int>();
            foreach(var b in layout.walls)foreach(float wx in new[]{b.xMin,b.xMax})foreach(float wy in new[]{b.yMin,b.yMax})
                for(int ox=-16;ox<=0;ox+=8)for(int oy=-16;oy<=0;oy+=8)candidates.Add(new Vector2Int(ArtOrigin+Mathf.RoundToInt(wx*16)+ox,ArtOrigin-Mathf.RoundToInt(wy*16)+oy));
            foreach(var p in candidates.OrderBy(p=>p.x).ThenBy(p=>p.y))
            {
                if(used.Any(q=>Math.Abs(p.x-q.x)<16&&Math.Abs(p.y-q.y)<16))continue;
                for(int rot=0;rot<4;rot++)
                {
                    bool fits=true;
                    for(int y=0;y<16&&fits;y++)for(int x=0;x<16;x++)
                    {var uv=RotateSample(x,y,16,rot);if(Opaque(corner,uv.x*2,uv.y*2)!=Has(a,p.x+x,p.y+y)){fits=false;break;}}
                    if(!fits)continue;
                    for(int y=0;y<16;y++)for(int x=0;x<16;x++)if(Has(a,p.x+x,p.y+y))
                    {var uv=RotateSample(x,y,16,rot);var s=a[p.x+x,p.y+y];s.texture=2;s.x=uv.x;s.y=uv.y;s.rotation=rot;a[p.x+x,p.y+y]=s;}
                    used.Add(p);break;
                }
            }
            if(used.Count!=5)throw new Exception("Expected five exact Raider L unions, found "+used.Count);
        }
        for(int i=0;i<layout.walls.Length;i++)WriteArtMesh(geometry.Find(layout.id+"_wall_"+i.ToString("00")),a,i,faction,faction=="civilian"?WallKinds.Take(2).ToArray():WallKinds,2);
    }
    static Vector2Int SampleDelta(int dx,int dy,int rotation)
    {
        switch(rotation){case 1:return new Vector2Int(-dy,dx);case 2:return new Vector2Int(-dx,-dy);case 3:return new Vector2Int(dy,-dx);case 4:return new Vector2Int(-dx,dy);case 5:return new Vector2Int(dy,dx);default:return new Vector2Int(dx,dy);}
    }
    static void WriteArtMesh(Transform target,ArtSample[,] samples,int owner,string faction,string[] kinds,int order)
    {
        var vertices=new List<Vector3>();var uvs=new List<Vector2>();var triangles=kinds.Select(k=>new List<int>()).ToArray();var used=new bool[ArtGrid,ArtGrid];
        var textures=kinds.Select(k=>ArtTexture(faction,k)).ToArray();
        for(int y=0;y<ArtGrid;y++)for(int x=0;x<ArtGrid;x++)
        {
            var s=samples[x,y];if(s.owner!=owner||used[x,y])continue;
            bool Match(int dx,int dy)
            {
                if(x+dx>=ArtGrid||y+dy>=ArtGrid||used[x+dx,y+dy])return false;
                var b=samples[x+dx,y+dy];var delta=SampleDelta(dx,dy,s.rotation);
                return b.owner==owner&&b.texture==s.texture&&b.rotation==s.rotation&&b.x==s.x+delta.x&&b.y==s.y+delta.y;
            }
            int w=1,h=1;while(Match(w,0))w++;
            while(y+h<ArtGrid&&Enumerable.Range(0,w).All(dx=>Match(dx,h)))h++;
            for(int dy=0;dy<h;dy++)for(int dx=0;dx<w;dx++)used[x+dx,y+dy]=true;
            int first=vertices.Count;
            foreach(var corner in new[]{new Vector2Int(0,0),new Vector2Int(w,0),new Vector2Int(w,h),new Vector2Int(0,h)})
            {
                vertices.Add(ArtPoint(x+corner.x,y+corner.y));
                var delta=SampleDelta(corner.x,corner.y,s.rotation);
                var stepX=SampleDelta(1,0,s.rotation);var stepY=SampleDelta(0,1,s.rotation);
                float u=(s.x+delta.x+(stepX.x<0||stepY.x<0?1:0))*2f/textures[s.texture].width;
                float v=1-(s.y+delta.y+(stepX.y<0||stepY.y<0?1:0))*2f/textures[s.texture].height;
                uvs.Add(new Vector2(u,v));
            }
            triangles[s.texture].AddRange(new[]{first,first+1,first+2,first,first+2,first+3});
        }
        var mesh=new Mesh{name=target.name,indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};mesh.SetVertices(vertices);mesh.SetUVs(0,uvs);
        mesh.colors=Enumerable.Repeat(Color.white,vertices.Count).ToArray();mesh.subMeshCount=kinds.Length;
        for(int i=0;i<kinds.Length;i++)mesh.SetTriangles(triangles[i],i);mesh.RecalculateBounds();SaveMesh(mesh,target.name);
        // Keep the existing transform, renderer identity, wall boxes, layers and owners.
        target.GetComponent<MeshFilter>().sharedMesh=AssetDatabase.LoadAssetAtPath<Mesh>(MeshRoot+target.name+".asset");
        var renderer=target.GetComponent<MeshRenderer>();renderer.sharedMaterials=kinds.Select(k=>AssetDatabase.LoadAssetAtPath<Material>(ModularArtRoot+faction+"_"+k+".mat")).ToArray();
        renderer.sortingLayerName="Default";renderer.sortingOrder=order;
    }
}
